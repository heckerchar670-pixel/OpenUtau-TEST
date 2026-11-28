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
    private const int RevealTrailTicks = 960;   // 音高线拖尾长度（约 2 拍）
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
    /// 音符被播放头触碰时发光，结束后短暂余辉。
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

        Point leftTop = ViewModel.TickPitchToPoint(start, note.AdjustedTone) + new Vector(1, 0);
        Size size = ViewModel.TickToneToSize(note.duration, 1);
        Rect rect = new Rect(leftTop, new Point(leftTop.X + size.Width, leftTop.Y + size.Height)).Deflate(new Thickness(0, 4));
        RoundedRect rounded = new(rect, new CornerRadius(NoteBodyCornerRadius));
        BoxShadows glow = new(new BoxShadow
        {
            Blur = 18,
            Spread = 1,
            Color = Color.FromArgb((byte)(150 * intensity), FxGlow.R, FxGlow.G, FxGlow.B),
        });
        context.DrawRectangle(new SolidColorBrush(Color.FromArgb((byte)(170 * intensity), FxCore.R, FxCore.G, FxCore.B)), null, rounded, glow);
    }

    /// <summary>
    /// 播放头处的火花：位置由播放 tick 确定性地决定，随播放自然闪烁。
    /// </summary>
    private void RenderFxSparks(DrawingContext context, Point head)
    {
        if (ViewModel == null) return;
        int tick = ViewModel.PlayPosTick;
        for (int i = 0; i < 8; i++)
        {
            uint h = (uint)(tick / 6 * 2654435761u + i * 40503u);
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
            double angle = (h & 1023) / 1023.0 * Math.PI * 2;
            double radius = 2 + ((h >> 10) & 255) / 255.0 * 14;
            double dot = 0.8 + ((h >> 18) & 127) / 127.0 * 1.4;
            byte alpha = (byte)(70 + ((h >> 25) & 127));
            Point p = new(head.X + Math.Cos(angle) * radius, head.Y + Math.Sin(angle) * radius);
            context.DrawEllipse(new SolidColorBrush(Color.FromArgb(alpha, FxCore.R, FxCore.G, FxCore.B)), null, p, dot, dot);
        }
        // 播放头处的柔光
        context.DrawEllipse(new SolidColorBrush(Color.FromArgb(60, FxGlow.R, FxGlow.G, FxGlow.B)), null, head, 7, 7);
        context.DrawEllipse(new SolidColorBrush(Color.FromArgb(230, 255, 255, 255)), null, head, 2.2, 2.2);
    }
}
