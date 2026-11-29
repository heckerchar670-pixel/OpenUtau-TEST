using System.Collections.Generic;
using System.Linq;
using OpenUtau.Core.Scripting;
using OpenUtau.Core.Ustx;
using OpenUtauMobile.ViewModels;
using Serilog;

namespace OpenUtauMobile.Services.Scripts;

/// <summary>
/// 把钢琴卷帘的当前状态（正在编辑的分片、选中的音符）提供给 Lua 脚本运行时。
/// </summary>
public sealed class EditorSvHost(PianoRollViewModel pianoRoll) : ISvHost
{
    /// <summary>脚本通过 SV:showMessageBox 发出的消息，运行结束后统一展示。</summary>
    public List<string> Messages { get; } = [];

    public UVoicePart? EditingPart => pianoRoll.EditingVoicePart;

    public IReadOnlyList<UNote> SelectedNotes => pianoRoll.SelectedNotes.ToList();

    public double TimeLeftTick
    {
        get => pianoRoll.TickOffset;
        set => pianoRoll.TickOffset = value;
    }

    // KeyOffset 越大视图越靠下，脚本里“越大越靠上”，所以取反
    public double KeyScroll
    {
        get => -pianoRoll.KeyOffset;
        set => pianoRoll.KeyOffset = System.Math.Max(0, -value);
    }

    public void ShowMessage(string title, string message)
    {
        Log.Information("[SV script] {Title}: {Message}", title, message);
        Messages.Add(string.IsNullOrEmpty(title) ? message : $"{title}: {message}");
    }
}
