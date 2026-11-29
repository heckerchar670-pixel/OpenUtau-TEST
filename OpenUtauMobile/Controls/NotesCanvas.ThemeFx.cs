using System;
using Avalonia;
using Avalonia.Media;
using OpenUtau.Core.Ustx;
using OpenUtauMobile.Themes.OpenUtauMobile.Runtime;
using OpenUtauMobile.Themes.OpenUtauMobile.Runtime.Resources;

namespace OpenUtauMobile.Controls;

/// <summary>
/// OpenUtau 主题的播放特效：播放时音高线只在播放头后方显现并渐隐，
/// 音符被播放头触碰时发光，播放头处带有火花。仅在 OpenUtau 主题且正在播放时生效，颜色取自主题强调色。
/// </summary>
public partial class NotesCanvas
{
    private const int RevealTrailTicks = 1920;  // 音高线拖尾长度（约 4 拍）
    private const int AfterglowTicks = 240;     // 音符播放结束后的余辉
    // 颜色跟随当前主题的强调色：光晕用强调色，线芯用强调色与白色的混合
    private static Color FxGlow => ThemeResources.GetColor("Sem.Color.Primary");
    private static Color FxCore
    {
        get
        {
            Color c = FxGlow;
            return Color.FromRgb((byte)(c.R + (255 - c.R) * 0.65), (byte)(c.G + (255 - c.G) * 0.65), (byte)(c.B + (255 - c.B) * 0.65));
        }
    }

    private bool ThemeFxEnabled => LunaiThemes.Current == LunaiThemes.OpenUtau;

    private bool ThemeFxActive => LunaiThemes.Current == LunaiThemes.OpenUtau && ViewModel is { IsPlaying: true };

    /// <summary>
    /// 水平渐变的画笔：左端透明，右端（播放头）最亮。
    /// </summary>
    private static Pen CreateRevealPen(Color color, double alpha, double thickness, double xFrom, double xTo)
    {
        LinearGradientBrush brush = new()
        {
            StartPoint = new RelativePoint(xFrom, 0, RelativeUnit.Absolute),
            EndPoint = new RelativePoint(Math.Max(xTo, xFrom + 1), 0, RelativeUnit.Absolute),
            GradientStops =
            {
                new GradientStop(Color.FromArgb(0, color.R, color.G, color.B), 0),
                new GradientStop(Color.FromArgb((byte)(alpha * 255), color.R, color.G, color.B), 1),
            },
        };
        return new Pen(brush, thickness, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
    }

    /// <summary>
    /// 所有音符都有一圈柔和的强调色光晕（对应参考视频里未播放的音符）。
    /// </summary>
    private void RenderFxNoteBaseGlow(UNote note, DrawingContext context)
    {
        if (ViewModel == null || Part == null) return;
        Rect rect = NoteRect(note);
        RoundedRect rounded = new(rect, new CornerRadius(NoteBodyCornerRadius));
        BoxShadows glow = new(new BoxShadow
        {
            Blur = 10,
            Spread = 0,
            Color = Color.FromArgb(110, FxGlow.R, FxGlow.G, FxGlow.B),
        });
        context.DrawRectangle(Brushes.Transparent, null, rounded, glow);
    }

    private Rect NoteRect(UNote note)
    {
        Point leftTop = ViewModel!.TickPitchToPoint(note.position + Part!.position, note.AdjustedTone) + new Vector(1, 0);
        Size size = ViewModel.TickToneToSize(note.duration, 1);
        return new Rect(leftTop, new Point(leftTop.X + size.Width, leftTop.Y + size.Height)).Deflate(new Thickness(0, 4));
    }

    /// <summary>
    /// 音符被播放头触碰时：变成浅粉色、白色描边、强光晕；结束后短暂余辉。
    /// </summary>
    private void RenderFxNoteGlow(UNote note, DrawingContext context)
    {
        if (ViewModel == null || Part == null) return;
        int play = ViewModel.PlayPosTick;
        int start = note.position + Part.position;
        int end = note.End + Part.position;
        double intensity;
        if (play < start) return;
        if (play <= end) intensity = 1;
        else if (play - end < AfterglowTicks) intensity = 1 - (play - end) / (double)AfterglowTicks;
        else return;

        RoundedRect rounded = new(NoteRect(note), new CornerRadius(NoteBodyCornerRadius));
        BoxShadows glow = new(new BoxShadow
        {
            Blur = 24,
            Spread = 2,
            Color = Color.FromArgb((byte)(190 * intensity), FxGlow.R, FxGlow.G, FxGlow.B),
        });
        Pen border = new(new SolidColorBrush(Color.FromArgb((byte)(255 * intensity), 255, 255, 255)), 2);
        context.DrawRectangle(new SolidColorBrush(Color.FromArgb((byte)(215 * intensity), FxCore.R, FxCore.G, FxCore.B)), border, rounded, glow);
    }

    /// <summary>
    /// 播放头处的粒子：向左后方扩散并下沉、逐渐变小变淡。位置由播放 tick 确定性地决定，随播放自然闪烁。
    /// </summary>
    private void RenderFxSparks(DrawingContext context, Point head)
    {
        if (ViewModel == null) return;
        int tick = ViewModel.PlayPosTick;
        for (int i = 0; i < 28; i++)
        {
            uint h = (uint)(tick / 8 * 2654435761u + i * 40503u);
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
            double age = ((h >> 4) & 1023) / 1023.0;               // 0 = 刚产生，1 = 快消失
            double jitterY = (((h >> 14) & 1023) / 1023.0 - 0.5);
            double jitterX = (((h >> 22) & 255) / 255.0 - 0.5) * 12;
            double x = head.X - age * 70 + jitterX;
            double y = head.Y + jitterY * (20 + age * 70) + age * 18;
            double radius = 0.8 + (1 - age) * 2.6 + ((h >> 2) & 3) * 0.3;
            byte alpha = (byte)(230 * (1 - age));
            context.DrawEllipse(new SolidColorBrush(Color.FromArgb(alpha, FxCore.R, FxCore.G, FxCore.B)), null, new Point(x, y), radius, radius);
        }
        // 接触点的柔光与亮点
        context.DrawEllipse(new SolidColorBrush(Color.FromArgb(70, FxGlow.R, FxGlow.G, FxGlow.B)), null, head, 11, 11);
        context.DrawEllipse(new SolidColorBrush(Color.FromArgb(240, 255, 255, 255)), null, head, 2.6, 2.6);
    }
}
