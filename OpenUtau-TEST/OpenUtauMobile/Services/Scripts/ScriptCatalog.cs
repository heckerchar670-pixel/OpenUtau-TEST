using System.Collections.Generic;
using System.Linq;

namespace OpenUtauMobile.Services.Scripts;

/// <summary>
/// 脚本目录里的一项。Compatible 为 false 时在列表中标注（NO COMPATIBLE）。
/// 目录只描述脚本，还不会运行它们。
/// </summary>
public sealed record ScriptEntry(string Title, string File, string Category, bool Compatible, string Note)
{
    public const string NoCompatibleSuffix = " (NO COMPATIBLE)";

    /// <summary>列表中显示的名称，不兼容的在末尾加标注。</summary>
    public string DisplayTitle => Compatible ? Title : Title + NoCompatibleSuffix;
}

/// <summary>
/// 来自 Synthesizer V Studio 2 Pro 的 Lua 脚本（作者 JF AVILES）的静态目录。
/// 分类：Quick edit、Side panels、Groups、Info &amp; playback、Author tools。
/// </summary>
public static class ScriptCatalog
{
    public const string QuickEdit = "Quick edit";
    public const string SidePanels = "Side panels";
    public const string Groups = "Groups";
    public const string InfoPlayback = "Info & playback";
    public const string AuthorTools = "Author tools";

    public static readonly IReadOnlyList<string> Categories = [QuickEdit, SidePanels, Groups, InfoPlayback, AuthorTools];

    public static readonly IReadOnlyList<ScriptEntry> All =
    [
        // Quick edit
        new("Shift notes down", "ShiftNotesDown.lua", QuickEdit, true, "RUNS NOW: editor menu > Run script (.lua)"),
        new("Shift notes right", "ShiftNotesRight.lua", QuickEdit, true, "RUNS NOW: editor menu > Run script (.lua)"),
        new("Shift notes forward 2 bars", "ShiftNotesForward2Bar.lua", QuickEdit, true, "Needs measure marks in the time axis (next step)"),
        new("Shift notes backward 2 bars", "ShiftNotesBackward2Bar.lua", QuickEdit, true, "Needs measure marks in the time axis (next step)"),
        new("Shift parameters up", "ShiftParametersUp.lua", QuickEdit, false, "Loads a separate module with require that was not provided"),
        new("Shift parameters down", "ShiftParametersDown.lua", QuickEdit, false, "Loads a separate module with require that was not provided"),
        new("Shift parameters left", "ShiftParametersLeft.lua", QuickEdit, false, "Loads a separate module with require that was not provided"),
        new("Shift parameters right", "ShiftParametersRight.lua", QuickEdit, false, "Loads a separate module with require that was not provided"),
        new("Clear clipboard", "ClearClipboard.lua", QuickEdit, true, ""),
        new("Clear harmony tracks", "ClearHarmonyTracks.lua", QuickEdit, true, ""),
        new("Duplicate selected notes", "DuplicateSelectedNotes.lua", QuickEdit, true, ""),
        new("Move time", "MoveTime.lua", QuickEdit, true, ""),
        new("Drop to position", "DropToPos.lua", QuickEdit, true, ""),
        new("Tuner", "TunerNew.lua", QuickEdit, true, ""),

        // Side panels
        new("Transpose notes", "TransposeNotesPanel.lua", SidePanels, true, "Needs widget panel"),
        new("Sizing notes length", "SizingNotesPanel.lua", SidePanels, true, "Needs widget panel"),
        new("Lyrics to notes", "Lyrics2NotesPanel.lua", SidePanels, true, "Needs widget panel"),
        new("Lyrics to simple notes", "Lyrics2SimpleNotesPanel.lua", SidePanels, true, "Needs widget panel"),
        new("Latin2SV", "Latin2svPanel.lua", SidePanels, true, "Needs widget panel"),
        new("Vowels adjustment FR", "FrenchVowelsAdjustmentPanel.lua", SidePanels, true, "Needs widget panel"),
        new("Manual pitch mode 2", "ManualMode2.lua", SidePanels, true, "Needs widget panel"),
        new("Parameters notes", "ParametersNotesPanel.lua", SidePanels, true, "Needs widget panel"),
        new("Control points", "ControlPointsInfosPanel.lua", SidePanels, true, "Needs widget panel"),
        new("Lyrics", "LyricsPanel.lua", SidePanels, true, "Needs widget panel"),
        new("Notes project", "NotesPanel.lua", SidePanels, true, "Needs widget panel"),
        new("Melodies", "MelodyPanel.lua", SidePanels, true, "Large script, needs widget panel"),
        new("Harmonies", "HarmonyPanel.lua", SidePanels, true, "Very large script (3100 lines), needs widget panel"),
        new("Backup project", "BackupPanel.lua", SidePanels, false, "Uses OS commands and the DAW arrangement"),

        // Groups
        new("Group create from starting bar", "GroupCreateFromStartingBar.lua", Groups, true, ""),
        new("Group name update", "GroupNameUpdate.lua", Groups, true, ""),
        new("Group create from DAW", "GroupCreateFromDAW.lua", Groups, false, "Waits for a drag and drop from a DAW"),
        new("Group create direct from DAW", "GroupCreateFromDAWDirect.lua", Groups, false, "Waits for a drag and drop from a DAW"),

        // Info & playback
        new("Playing", "PlayingPanel.lua", InfoPlayback, true, "Needs widget panel"),
        new("Project infos", "ProjectInfosPanel.lua", InfoPlayback, true, "Needs widget panel"),
        new("Playing infos", "PlayingInfos.lua", InfoPlayback, true, ""),
        new("Notes", "Notes.lua", InfoPlayback, true, "Writes a notes file"),
        new("Notes for track", "Notes4Track.lua", InfoPlayback, true, "Writes a notes file"),

        // Author tools
        new("Loudness from audio", "LoudnessFromAudio.lua", AuthorTools, true, "May need audio file access"),
        new("Shortcuts list", "ShortcutsList.lua", AuthorTools, false, "Lists folders with ls/popen (Windows and Mac)"),
        new("Translate scripts", "TranslateScripts.lua", AuthorTools, false, "Lists folders with ls/popen (Windows and Mac)"),
    ];

    public static IEnumerable<ScriptEntry> InCategory(string category) => All.Where(s => s.Category == category);
}
