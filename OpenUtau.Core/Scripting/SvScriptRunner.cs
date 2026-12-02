using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using MoonSharp.Interpreter;
using MoonSharp.Interpreter.Interop;
using OpenUtau.Core.Ustx;

namespace OpenUtau.Core.Scripting {
    /// <summary>
    /// 脚本运行时需要的编辑器上下文，由界面层实现。
    /// </summary>
    public interface ISvHost {
        /// <summary>当前正在编辑的人声分片，没有则为 null。</summary>
        UVoicePart? EditingPart { get; }
        /// <summary>当前选中的音符。</summary>
        IReadOnlyList<UNote> SelectedNotes { get; }
        /// <summary>脚本调用 SV:showMessageBox 时的回调。</summary>
        void ShowMessage(string title, string message);
        /// <summary>钢琴卷帘左边缘的位置（项目 tick），可读写，用于 getTimeViewRange / setTimeLeft。</summary>
        double TimeLeftTick { get; set; }
        /// <summary>钢琴卷帘的垂直滚动位置（半音数，越大越靠上），用于 getValueViewRange / setValueCenter。</summary>
        double KeyScroll { get; set; }
    }

    /// <summary>
    /// 运行 Synthesizer V Studio 2 Pro 的 Lua 脚本：用 NeoLua 解释，并提供一小部分 SV API，
    /// 修改音符一律通过 OpenUtau 的命令完成（可撤销），不直接改 Ustx。
    /// 已实现：getProject、getMainEditor、选区、音符的音高与起点读写、showMessageBox、T、finish。
    /// 未实现的接口会抛出 NotSupportedException，并带上接口名。
    /// </summary>
    public static class SvScriptRunner {
        /// <summary>SV 中一个四分音符的 blick 数。</summary>
        public const long Quarter = 705600000;

        public static void Run(string code, string chunkName, ISvHost host) {
            // 允许 MoonSharp 在用到时自动注册 C# 类型（SV API 的各个对象）
            UserData.RegistrationPolicy = InteropRegistrationPolicy.Automatic;
            Script script = new Script(CoreModules.Preset_SoftSandbox);
            script.Globals["SV"] = new SvApi(script, host);
            DocManager.Inst.StartUndoGroup();
            try {
                script.DoString(code, null, chunkName);
                DynValue main = script.Globals.Get("main");
                if (main.Type != DataType.Function) {
                    throw new InvalidOperationException("The script does not define main()");
                }
                script.Call(main);
            } finally {
                DocManager.Inst.EndUndoGroup();
            }
        }
    }

    /// <summary>Lua 中的全局对象 SV。方法名与 SV 官方 API 保持一致（小写开头）。</summary>
    // 保留所有成员：发布时的裁剪会删掉只被 Lua 反射访问的成员（例如 osName）
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
    public class SvApi {
        readonly Script script;
        readonly ISvHost host;
        public SvApi(Script script, ISvHost host) { this.script = script; this.host = host; }

        public long QUARTER => SvScriptRunner.Quarter;

        public SvProject getProject() => new SvProject(host);
        public SvEditor getMainEditor() => new SvEditor(script, host);
        /// <summary>设置系统剪贴板文本。当前不改系统剪贴板，直接忽略。</summary>
        public void setHostClipboard(string text) { }
        public SvHostInfo getHostInfo() => new SvHostInfo();
        public string T(string text) => text;
        public void finish() { }
        public void showMessageBox(string title, string message) => host.ShowMessage(title, message);
        public string showInputBox(string title, string message, string defaultText) =>
            throw new NotSupportedException("SV:showInputBox");
    }

    // 保留所有成员：发布时的裁剪会删掉只被 Lua 反射访问的成员（例如 osName）
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
    public class SvHostInfo {
        // 脚本读取的字段：osType 不是 "Windows" 时部分脚本会走非 Windows 分支
        public string osType => "Android";
        public string osName => "Android";
        public string hostName => "OpenUtau";
        public string hostVersion => "1.0";
        public int hostVersionNumber => 0;
        public string languageCode => "en-us";
    }

    // 保留所有成员：发布时的裁剪会删掉只被 Lua 反射访问的成员（例如 osName）
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
    public class SvProject {
        readonly ISvHost host;
        public SvProject(ISvHost host) { this.host = host; }
        public SvTimeAxis getTimeAxis() => new SvTimeAxis();
    }

    /// <summary>脚本里的小节标记（拍号变化点）。</summary>
    // 保留所有成员：发布时的裁剪会删掉只被 Lua 反射访问的成员（例如 osName）
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
    public class SvMeasureMark {
        public int position { get; set; }
        public long positionBlick { get; set; }
        public int numerator { get; set; }
        public int denominator { get; set; }
    }

    /// <summary>
    /// 时间轴：blick 与 tick 的换算、小节查询，以及脚本临时添加的小节标记。
    /// 临时标记只存在于脚本运行期间，不写入项目。
    /// </summary>
    // 保留所有成员：发布时的裁剪会删掉只被 Lua 反射访问的成员（例如 osName）
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
    public class SvTimeAxis {
        readonly Dictionary<int, SvMeasureMark> tempMarks = new Dictionary<int, SvMeasureMark>();

        static long BlickPerTick => SvScriptRunner.Quarter / DocManager.Inst.Project.resolution;

        public long getBlickFromTick(int tick) => (long)tick * BlickPerTick;

        /// <summary>blick 所在的小节序号（从 0 开始）。</summary>
        public int getMeasureAt(double blick) {
            int tick = (int)Math.Round(blick / BlickPerTick);
            DocManager.Inst.Project.timeAxis.TickPosToBarBeat(Math.Max(0, tick), out int bar, out int _, out int _);
            return bar;
        }

        /// <summary>指定小节处如果有拍号标记（项目里的或脚本临时加的）就返回它，否则返回 nil。</summary>
        public SvMeasureMark? getMeasureMarkAt(int measure) {
            if (tempMarks.TryGetValue(measure, out SvMeasureMark? temp)) return temp;
            foreach (UTimeSignature sig in DocManager.Inst.Project.timeSignatures) {
                if (sig.barPosition == measure) return Make(measure, sig.beatPerBar, sig.beatUnit);
            }
            return null;
        }

        public void addMeasureMark(int measure, object? numerator, object? denominator) {
            int num = numerator == null ? 4 : Convert.ToInt32(numerator);
            int den = denominator == null ? 4 : Convert.ToInt32(denominator);
            tempMarks[measure] = Make(measure, num, den);
        }

        public void removeMeasureMark(int measure) => tempMarks.Remove(measure);

        static SvMeasureMark Make(int measure, int numerator, int denominator) {
            int tick = DocManager.Inst.Project.timeAxis.BarBeatToTickPos(measure, 0);
            return new SvMeasureMark {
                position = measure,
                positionBlick = (long)tick * BlickPerTick,
                numerator = numerator,
                denominator = denominator,
            };
        }
    }

    // 保留所有成员：发布时的裁剪会删掉只被 Lua 反射访问的成员（例如 osName）
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
    public class SvEditor {
        readonly Script script;
        readonly ISvHost host;
        public SvEditor(Script script, ISvHost host) { this.script = script; this.host = host; }
        public SvSelection getSelection() => new SvSelection(script, host);
        public SvNavigation getNavigation() => new SvNavigation(script, host);
    }

    // 保留所有成员：发布时的裁剪会删掉只被 Lua 反射访问的成员（例如 osName）
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
    public class SvSelection {
        readonly Script script;
        readonly ISvHost host;
        public SvSelection(Script script, ISvHost host) { this.script = script; this.host = host; }

        /// <summary>返回 Lua 数组（下标从 1 开始），元素为 SvNote。</summary>
        public Table getSelectedNotes() {
            Table table = new Table(script);
            UVoicePart? part = host.EditingPart;
            if (part == null) return table;
            int i = 1;
            foreach (UNote note in host.SelectedNotes.ToList()) {
                table[i++] = UserData.Create(new SvNote(part, note));
            }
            return table;
        }
    }

    /// <summary>钢琴卷帘的滚动，通过界面层的 ISvHost 实际移动视图。</summary>
    // 保留所有成员：发布时的裁剪会删掉只被 Lua 反射访问的成员（例如 osName）
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
    public class SvNavigation {
        readonly Script script;
        readonly ISvHost host;
        public SvNavigation(Script script, ISvHost host) { this.script = script; this.host = host; }

        // 垂直范围只用来取中心点，上下各取 6 个半音
        public Table getValueViewRange() { Table t = new Table(script); t[1] = host.KeyScroll - 6.0; t[2] = host.KeyScroll + 6.0; return t; }
        public void setValueCenter(double value) { host.KeyScroll = value; }

        public Table getTimeViewRange() {
            long blickPerTick = SvScriptRunner.Quarter / DocManager.Inst.Project.resolution;
            long left = (long)Math.Round(host.TimeLeftTick) * blickPerTick;
            Table t = new Table(script); t[1] = left; t[2] = left + SvScriptRunner.Quarter * 4; return t;
        }
        public void setTimeLeft(double blick) {
            long blickPerTick = SvScriptRunner.Quarter / DocManager.Inst.Project.resolution;
            host.TimeLeftTick = Math.Max(0, blick / blickPerTick);
        }
    }

    // 保留所有成员：发布时的裁剪会删掉只被 Lua 反射访问的成员（例如 osName）
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
    public class SvNote {
        readonly UVoicePart part;
        readonly UNote note;
        public SvNote(UVoicePart part, UNote note) { this.part = part; this.note = note; }

        static long BlickPerTick => SvScriptRunner.Quarter / DocManager.Inst.Project.resolution;

        public int getPitch() => note.tone;
        public long getOnset() => (long)note.position * BlickPerTick;
        public long getDuration() => (long)note.duration * BlickPerTick;
        public long getEnd() => (long)note.End * BlickPerTick;
        public string getLyrics() => note.lyric;

        /// <summary>改音高：换算成相对当前音高的偏移，用 MoveNoteCommand 执行。</summary>
        public void setPitch(double pitch) {
            int delta = (int)Math.Round(pitch) - note.tone;
            if (delta == 0) return;
            DocManager.Inst.ExecuteCmd(new MoveNoteCommand(part, note, 0, delta));
        }

        /// <summary>改起点：blick 换成 tick 后用 MoveNoteCommand 执行。</summary>
        public void setOnset(double blick) {
            int newTick = (int)Math.Round(blick / BlickPerTick);
            int delta = newTick - note.position;
            if (delta == 0) return;
            DocManager.Inst.ExecuteCmd(new MoveNoteCommand(part, note, delta, 0));
        }
    }
}
