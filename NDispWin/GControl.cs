using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections;
using System.Reflection;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Threading;

namespace NDispWin
{
    #region IniFile
    public class IIniFile
    {
        [DllImport("kernel32")]
        private static extern long WritePrivateProfileString(string section, string key, string variable, string filepath);
        [DllImport("kernel32")]
        private static extern int GetPrivateProfileString(string section, string key, string def, StringBuilder retVal, int size, string filepath);

        private string Filepath;
        private char ArraySeperator = ',';
        private char StringArraySeperator = '@';

        public IIniFile(string filepath)
        {
            try
            {
                Filepath = filepath;
                string folderpath = Path.GetDirectoryName(Filepath);
                if (!Directory.Exists(folderpath)) Directory.CreateDirectory(folderpath);
            }
            catch
            {
            }
        }

        public void Write(string section, string key, string variable)
        {
            WritePrivateProfileString(section, key, variable, Filepath);
        }
        public void Write(string section, string key, string[] variable)
        {
            string value = string.Join(StringArraySeperator.ToString(), variable);
            Write(section, key, value);
        }
        public void Write(string section, string key, bool variable)
        {
            Write(section, key, variable ? "1" : "0");
        }
        public void Write(string section, string key, bool[] variable)
        {
            string value = string.Join(ArraySeperator.ToString(), variable.Select(x => x ? "1" : "0").ToArray());
            Write(section, key, value);
        }
        public void Write(string section, string key, int variable)
        {
            Write(section, key, variable.ToString());
        }
        public void Write(string section, string key, int[] variable)
        {
            string value = string.Join(ArraySeperator.ToString(), variable.Select(p => p.ToString()).ToArray());
            Write(section, key, value);
        }
        public void Write(string section, string key, double variable)
        {
            Write(section, key, variable.ToString());
        }
        public void Write(string section, string key, double[] variable)
        {
            string value = string.Join(ArraySeperator.ToString(), variable.Select(p => p.ToString()).ToArray());
            Write(section, key, value);
        }


        public bool ReadString(string section, string key, ref string value)
        {
            StringBuilder sb = new StringBuilder(255);
            int i = GetPrivateProfileString(section, key, "", sb, 255, Filepath);

            if (i == 0) return false;
            value = sb.ToString();

            return true;
        }
        public bool ReadStringArray(string section, string key, ref string[] value)
        {
            StringBuilder sb = new StringBuilder(255);
            int i = GetPrivateProfileString(section, key, "", sb, 255, Filepath);
            if (i == 0) return false;
            try
            {
                value = sb.ToString().Split(StringArraySeperator);
            }
            catch { return false; }

            return true;
        }
        public bool ReadBool(string section, string key, ref bool value)
        {
            StringBuilder sb = new StringBuilder(255);
            int i = GetPrivateProfileString(section, key, "", sb, 255, Filepath);

            if (i == 0) return false;
            uint v;
            if (!uint.TryParse(sb.ToString(), out v)) return false;
            value = v > 0;
            return true;
        }
        public bool ReadBoolArray(string section, string key, ref bool[] value)
        {
            StringBuilder sb = new StringBuilder(255);
            int i = GetPrivateProfileString(section, key, "", sb, 255, Filepath);
            if (i == 0) return false;
            try
            {
                value = sb.ToString().Split(ArraySeperator).Select(x => x != "0").ToArray();
            }
            catch { return false; }

            return true;
        }
        public bool ReadInt(string section, string key, ref int value)
        {
            StringBuilder sb = new StringBuilder(255);
            int i = GetPrivateProfileString(section, key, "", sb, 255, Filepath);

            if (i == 0) return false;
            if (!int.TryParse(sb.ToString(), out value)) return false;

            return true;
        }
        public bool ReadIntArray(string section, string key, ref int[] value)
        {
            StringBuilder sb = new StringBuilder(255);
            int i = GetPrivateProfileString(section, key, "", sb, 255, Filepath);
            if (i == 0) return false;
            try
            {
                value = Array.ConvertAll(sb.ToString().Split(ArraySeperator), int.Parse);
            }
            catch { return false; }

            return true;
        }
        public bool ReadDouble(string section, string key, ref double value)
        {
            StringBuilder sb = new StringBuilder(255);
            int i = GetPrivateProfileString(section, key, "", sb, 255, Filepath);

            if (i == 0) return false;
            if (!double.TryParse(sb.ToString(), out value)) return false;

            return true;
        }
        public bool ReadDoubleArray(string section, string key, ref double[] value)
        {
            StringBuilder sb = new StringBuilder(255);
            int i = GetPrivateProfileString(section, key, "", sb, 255, Filepath);
            if (i == 0) return false;
            try
            {
                value = Array.ConvertAll(sb.ToString().Split(ArraySeperator), double.Parse);
            }
            catch { return false; }

            return true;
        }
    }
    #endregion

    class GLog
    {
        //SupportsRecursion: a thread that is already inside WriteLog (e.g. an exception handler
        //that logs) must not throw LockRecursionException.
        static ReaderWriterLockSlim Slim = new ReaderWriterLockSlim(LockRecursionPolicy.SupportsRecursion);
        //Never block a caller - especially the UI thread - longer than this for a log line.
        const int LockTimeoutMs = 2000;
        public static bool WriteLog(string fileName, string content)
        {
            content = content.Replace("\r", "").Replace("\n", "");

            bool entered = false;
            try
            {
                entered = Slim.TryEnterWriteLock(LockTimeoutMs);
                if (!entered) return false;//Drop the line rather than stall the caller.

                var f = new FileStream(fileName, FileMode.Append, FileAccess.Write, FileShare.Write);
                using (StreamWriter w = new StreamWriter(f)) w.WriteLine($"{DateTime.Now:O}\t{content}");
            }
            catch
            {
                return false;
            }
            finally
            {
                //Only exit the lock we actually took, otherwise ExitWriteLock throws out of the
                //finally block and escapes this method.
                if (entered)
                {
                    try { Slim.ExitWriteLock(); } catch { }
                }//
            }
            return true;
        }
        public static bool WriteProcessLog(string content)
        {
            string lot = LotInfo2.LotNumber;
            string id = DispProg.rt_Read_IDs[0, 0] is null ? "null" : DispProg.rt_Read_IDs[0, 0];

            string fName = lot.Length > 0 ? lot + "_" : "";
            fName += id.Length > 0 ? $"{id}" : $"{DateTime.Now:yyyyMMdd}_{DispProg.Stats.BoardCount}";

            string folder = Log.ProcessLogDir.FullName;
            if (lot.Length > 0)
            {
                folder = Log.ProcessLogDir.FullName + $"{lot}\\";
                Directory.CreateDirectory(folder);
            }
            GLog.WriteLog(folder + fName + ".log", $"{DispProg.RunMode}\t" + content);

            return true;
        }

        public static bool WriteDebugLog(string content)
        {
            string fName = $"{DateTime.Now:yyyyMMdd}_{DispProg.Stats.BoardCount}";

            string folder = Log.DebugLogDir.FullName;

            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }

            GLog.WriteLog(folder + fName + ".log", $"{DispProg.RunMode}\t" + content);

            return true;
        }
    }

    /// <summary>
    /// Detects when the UI (message-pump) thread stops responding and records it via
    /// GLog.WriteDebugLog, so a hard freeze leaves a timestamped trail instead of going silent.
    ///
    /// How it works: a background thread asks the UI thread to stamp a "pong" time roughly once a
    /// second (BeginInvoke). If the UI thread is blocked - a synchronous socket send, a stuck lock,
    /// an un-closable modal - it never runs the pong, the gap grows, and the watchdog logs it.
    /// The watchdog never blocks the UI thread and never throws into it.
    /// </summary>
    /// <summary>
    /// Breadcrumb naming whatever the UI thread is currently inside, so <see cref="UiWatchdog"/>
    /// can attribute a stall to a specific call.
    ///
    /// Twelve crash dumps from this machine have every thread healthy, because all of them were
    /// captured after the freeze had cleared - so a dump cannot answer "what was the UI thread
    /// stuck in?". This can, for the cost of one string assignment per marked region, with no
    /// thread suspension and nothing to switch on.
    ///
    /// Only the UI thread writes; the watchdog thread reads. A call from any other thread is
    /// ignored, so a helper that is sometimes invoked off the UI thread cannot corrupt the mark.
    /// Nesting works by save/restore in the returned scope.
    /// </summary>
    public static class UiMark
    {
        static volatile string _what = "";
        static long _enteredTicks;
        static int _uiThreadId = -1;

        internal static void BindUiThread(int managedThreadId)
        {
            _uiThreadId = managedThreadId;
        }

        static bool OnUiThread
        {
            get { return _uiThreadId >= 0 && Thread.CurrentThread.ManagedThreadId == _uiThreadId; }
        }

        /// <summary>using (UiMark.Mark("tmr_1s_Tick")) { ... }</summary>
        public static Scope Mark(string what)
        {
            return new Scope(what, OnUiThread);
        }

        /// <summary>What the UI thread is inside and for how long, or null if nothing is marked.</summary>
        internal static string Describe()
        {
            string what = _what;
            if (string.IsNullOrEmpty(what)) return null;
            long t = Interlocked.Read(ref _enteredTicks);
            if (t == 0) return what;
            double s = (DateTime.UtcNow - new DateTime(t, DateTimeKind.Utc)).TotalSeconds;
            return $"{what} entered {s:f1} s ago";
        }

        public struct Scope : IDisposable
        {
            readonly string _prev;
            readonly long _prevTicks;
            readonly bool _active;

            internal Scope(string what, bool active)
            {
                _active = active;
                if (!active) { _prev = null; _prevTicks = 0; return; }

                _prev = _what;
                _prevTicks = Interlocked.Read(ref _enteredTicks);
                _what = what;
                Interlocked.Exchange(ref _enteredTicks, DateTime.UtcNow.Ticks);
            }

            public void Dispose()
            {
                if (!_active) return;
                _what = _prev ?? "";
                Interlocked.Exchange(ref _enteredTicks, _prevTicks);
            }
        }
    }

    static class UiWatchdog
    {
        static Control _ui;
        static Thread _monitor;
        static volatile bool _run;
        static long _lastPongTicks;
        static int _pingPending;

        //Latest UI snapshot. Composed on the UI thread (see Pong), consumed by the monitor thread.
        //_uiKey is the change-trigger; _uiLine is what gets logged (adds the active form for context).
        static volatile string _uiKey = "";
        static volatile string _uiLine = "";

        //How often we ping, how long a gap counts as "stalled", and how often we re-log while it
        //stays stalled. Threshold is deliberately generous so a merely busy UI is not flagged.
        const int PingIntervalMs = 1000;
        const int StallThresholdMs = 5000;
        const int RepeatLogMs = 10000;
        //Snapshot logging: only on change, coalesced, plus a heartbeat so the log has a baseline.
        const int SnapshotMinIntervalMs = 2000;
        const int SnapshotHeartbeatMs = 3600000;//1 h
        //Self-capture a dump once a stall passes this. Well above the transient 6-12 s stalls so a
        //busy shift does not fill the disk, well below the multi-minute ones worth investigating.
        const int DumpThresholdMs = 30000;
        //Keep the newest few only. These are large, and the machine's data drive is not.
        const int MaxStallDumps = 5;
        //24, not 12: at 12 the 29-Jul-2026 snapshots truncated with "..." and hid the camera and
        //monitor forms - exactly the ones needed to explain the freeze.
        const int MaxFormsLogged = 24;

        public static void Start(Control ui)
        {
            if (_monitor != null) return;      //already running
            _ui = ui;
            //Start runs on the UI thread (frm_Main2_Load), so this is the thread to attribute.
            UiMark.BindUiThread(Thread.CurrentThread.ManagedThreadId);
            SysEventsGuard.Init(Thread.CurrentThread);
            _lastPongTicks = DateTime.UtcNow.Ticks;
            _run = true;
            _monitor = new Thread(Loop) { IsBackground = true, Name = "UiWatchdog" };
            _monitor.Start();
        }

        public static void Stop()
        {
            _run = false;
        }

        [DllImport("dbghelp.dll", SetLastError = true)]
        static extern bool MiniDumpWriteDump(IntPtr hProcess, uint processId, SafeHandle hFile,
            uint dumpType, IntPtr exceptionParam, IntPtr userStreamParam, IntPtr callbackParam);

        //MiniDumpWithPrivateReadWriteMemory(0x0400) | MiniDumpWithDataSegs(0x0001) |
        //MiniDumpWithHandleData(0x0004). Enough for ClrMD to walk managed stacks, and a small
        //fraction of the 2.2 GB a full-memory dump produced on this process.
        const uint MiniDumpType = 0x0400 | 0x0001 | 0x0004;

        /// <summary>
        /// Writes a dump of this process from the watchdog thread while the UI thread is stuck.
        /// Runs on the monitor thread - the whole point is that the UI thread cannot help here.
        /// </summary>
        static void WriteStallDump(double gapMs)
        {
            try
            {
                //OFF unless the marker file exists. MiniDumpWriteDump suspends every other thread
                //while it writes, and during these stalls the gantry is still moving - so this must
                //never fire unattended on a running machine. Drop an empty EnableStallDump.txt next
                //to the exe when someone is actually hunting a freeze, and delete it afterwards.
                if (!File.Exists(Path.Combine(GDefine.AppPath, "EnableStallDump.txt"))) return;

                DirectoryInfo dir = Log.DebugLogDir;
                if (dir == null) return;

                string folder = Path.Combine(dir.FullName, "StallDumps");
                Directory.CreateDirectory(folder);

                //Prune before writing, so the cap holds even if a previous run left files behind.
                try
                {
                    FileInfo[] old = new DirectoryInfo(folder).GetFiles("*.dmp");
                    if (old.Length >= MaxStallDumps)
                    {
                        Array.Sort(old, (a, b) => a.LastWriteTimeUtc.CompareTo(b.LastWriteTimeUtc));
                        for (int i = 0; i <= old.Length - MaxStallDumps; i++)
                        {
                            try { old[i].Delete(); } catch { }
                        }
                    }
                }
                catch { }

                string file = Path.Combine(folder, $"UIStall_{DateTime.Now:yyyyMMdd_HHmmss}.dmp");

                using (System.Diagnostics.Process p = System.Diagnostics.Process.GetCurrentProcess())
                using (FileStream fs = new FileStream(file, FileMode.Create, FileAccess.Write))
                {
                    bool ok = MiniDumpWriteDump(p.Handle, (uint)p.Id, fs.SafeFileHandle,
                        MiniDumpType, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);

                    GLog.WriteDebugLog(ok
                        ? $"UI WATCHDOG: stall dump written at ~{gapMs / 1000.0:f1} s -> {file}"
                        : $"UI WATCHDOG: stall dump FAILED (win32 {Marshal.GetLastWin32Error()}) -> {file}");
                }
            }
            catch (Exception ex)
            {
                //Diagnostics must never take the process down.
                GLog.WriteDebugLog($"UI WATCHDOG: stall dump exception: {ex.Message}");
            }
        }

        //Runs on the UI thread; records that the pump is alive and captures the UI state.
        static void Pong()
        {
            Interlocked.Exchange(ref _lastPongTicks, DateTime.UtcNow.Ticks);
            Interlocked.Exchange(ref _pingPending, 0);

            try { ComposeSnapshot(); }
            catch { }//Diagnostics must never disturb the UI thread.
        }

        /// <summary>
        /// Builds the UI state line. MUST run on the UI thread: Application.OpenForms is not safe
        /// to enumerate from another thread, and Enabled/Visible/Modal are control state.
        ///
        /// Catches the failure mode where the message pump is alive (no "Not Responding") but input
        /// is ignored, because a form is stuck Enabled=false or an unseen modal owns input.
        /// </summary>
        static void ComposeSnapshot()
        {
            StringBuilder sb = new StringBuilder("UI STATE: ");
            int n = 0;
            bool any = false;
            foreach (Form f in Application.OpenForms)
            {
                if (n >= MaxFormsLogged) { sb.Append(", ..."); break; }
                if (any) sb.Append(", ");
                any = true;
                n++;

                sb.Append(f.Name)
                  .Append("(E=").Append(f.Enabled ? "1" : "0")
                  .Append(",V=").Append(f.Visible ? "1" : "0");
                if (f.Modal) sb.Append(",MODAL");
                sb.Append(")");
            }
            if (!any) sb.Append("<none>");

            //MsgInQue belongs to the key: a live modal with MsgInQue=0 means UpdateMsg() threw.
            sb.Append(" MsgInQue=").Append(Msg.MsgInQue);

            string key = sb.ToString();

            //ActiveForm changes on every focus shift, so it is context only - never a trigger,
            //otherwise normal operation would flood the log.
            Form active = Form.ActiveForm;
            _uiKey = key;
            _uiLine = key + " | active=" + (active == null ? "<none>" : active.Name);
        }

        static void Loop()
        {
            bool stalled = false;
            DateTime stallSince = DateTime.MinValue;
            DateTime lastLog = DateTime.MinValue;

            string lastKey = null;
            DateTime lastSnapLog = DateTime.MinValue;
            bool dumpedThisStall = false;
            string blamedMark = null;   //the mark seen at the first log of this stall

            while (_run)
            {
                try
                {
                    //Fix A-2: reroute settings-broadcast subscriptions away from worker threads.
                    SysEventsGuard.Sweep();

                    //Queue at most one outstanding ping so a long freeze cannot pile up work.
                    if (_ui != null && _ui.IsHandleCreated && !_ui.IsDisposed)
                    {
                        if (Interlocked.Exchange(ref _pingPending, 1) == 0)
                        {
                            try { _ui.BeginInvoke((Action)Pong); }
                            catch { Interlocked.Exchange(ref _pingPending, 0); }
                        }
                    }

                    long last = Interlocked.Read(ref _lastPongTicks);
                    double gapMs = (DateTime.UtcNow - new DateTime(last, DateTimeKind.Utc)).TotalMilliseconds;

                    if (gapMs >= StallThresholdMs)
                    {
                        if (!stalled)
                        {
                            stalled = true;
                            stallSince = DateTime.UtcNow.AddMilliseconds(-gapMs);
                            lastLog = DateTime.MinValue;
                            dumpedThisStall = false;
                            blamedMark = null;
                        }
                        if ((DateTime.UtcNow - lastLog).TotalMilliseconds >= RepeatLogMs)
                        {
                            lastLog = DateTime.UtcNow;
                            //Names the blocking call instead of leaving it to be inferred later.
                            string mark = UiMark.Describe();
                            if (blamedMark == null) blamedMark = mark ?? "(nothing marked)";
                            GLog.WriteDebugLog($"UI WATCHDOG: UI thread unresponsive for ~{gapMs / 1000.0:f1} s (no message pump)."
                                + (mark != null ? $" last UI mark: {mark}" : " last UI mark: (nothing marked)"));
                        }

                        //Capture the process *while* it is still stuck. Operator-triggered dumps
                        //have consistently arrived after the stall cleared - the 2026-08-14 one was
                        //written 26 min late - so they never contained the blocking stack.
                        if (!dumpedThisStall && gapMs >= DumpThresholdMs)
                        {
                            dumpedThisStall = true;
                            WriteStallDump(gapMs);
                        }
                    }
                    else if (stalled)
                    {
                        stalled = false;
                        dumpedThisStall = false;
                        double totalS = (DateTime.UtcNow - stallSince).TotalSeconds;
                        GLog.WriteDebugLog($"UI WATCHDOG: UI thread responsive again after ~{totalS:f1} s."
                            + (blamedMark != null ? $" blocked in: {blamedMark}" : ""));
                        blamedMark = null;
                    }

                    #region UI state snapshot
                    //Logged only when the state actually changes (coalesced), plus an hourly
                    //heartbeat - so a healthy machine writes a handful of lines per shift.
                    string key = _uiKey;
                    if (key.Length > 0)
                    {
                        bool changed = key != lastKey;
                        bool heartbeat = (DateTime.UtcNow - lastSnapLog).TotalMilliseconds >= SnapshotHeartbeatMs;
                        bool settled = (DateTime.UtcNow - lastSnapLog).TotalMilliseconds >= SnapshotMinIntervalMs;

                        if ((changed && settled) || heartbeat)
                        {
                            lastKey = key;
                            lastSnapLog = DateTime.UtcNow;
                            GLog.WriteDebugLog(_uiLine);
                        }
                    }
                    #endregion
                }
                catch
                {
                    //Watchdog must never take the app down.
                }

                Thread.Sleep(PingIntervalMs);
            }
        }
    }

    /// <summary>
    /// Stops Windows "settings changed" broadcasts from freezing the UI thread (fix A-2).
    ///
    /// Microsoft.Win32.SystemEvents hands WM_SETTINGCHANGE / WM_SYSCOLORCHANGE / WM_THEMECHANGED /
    /// WM_DISPLAYCHANGE to every subscriber on the thread that subscribed, by a synchronous
    /// Control.Invoke made from the UI thread. Dialogs built on worker threads (Msg.Show, the
    /// vision-fail forms) leave subscriptions bound to those workers for the life of the process.
    /// When such a worker is busy or parked and not pumping messages, the next broadcast makes the
    /// UI thread wait for it forever. That is the field freeze: reproduced offline 2026-09-03 and
    /// timed on the machine against a Group Policy refresh at 2026-10-16 01:38:16.
    ///
    /// Sweep() switches every subscription bound to a live thread other than the UI thread to
    /// PostOnlyContext: SystemEvents then queues the handler on its own thread instead of waiting
    /// for that thread, so the UI thread never waits on a thread that may never answer, and the
    /// handler still never runs on the wrong thread. Subscriptions bound to the UI thread are left
    /// exactly as they were. Sweep runs immediately before SystemEvents handles each message
    /// (BroadcastWindowHook), inside each settings event (SubscribeInEventSweeps) and, as a
    /// backup, once a second from the watchdog thread.
    ///
    /// Relies on private fields of .NET Framework 4.x. If any is missing it logs once and does
    /// nothing, so it can never leave the program worse off than having no guard.
    /// </summary>
    static class SysEventsGuard
    {
        static Thread _uiThread;
        static FieldInfo _handlersField, _lockField, _syncContextField, _destThreadField;
        static readonly Dictionary<object, string> _eventNames = new Dictionary<object, string>();
        static bool _ready;
        static bool _failureLogged;
        static int _rerouted;

        //What a worker-bound subscription is switched to. SystemEvents calls Send() and waits on it;
        //this queues the handler on its own thread instead (Post), so the caller - the UI thread -
        //never waits, and the handler runs on the thread that owns its controls, as it would have.
        //An earlier version called these handlers directly on the UI thread; SoakTest showed that
        //touches a worker's controls cross-thread ("Dispose() cannot be called while doing
        //CreateHandle()"). At most MaxPending are queued per subscription, so a thread that never
        //pumps again cannot pile up work. If the thread's window is gone, Post throws and
        //SystemEvents drops the subscription, as it would have anyway.
        sealed class PostOnlyContext : SynchronizationContext
        {
            const int MaxPending = 4;
            readonly SynchronizationContext _target;
            int _pending;

            internal PostOnlyContext(SynchronizationContext target)
            {
                _target = target;
            }

            public override void Send(SendOrPostCallback d, object state)
            {
                Post(d, state);
            }

            public override void Post(SendOrPostCallback d, object state)
            {
                if (Interlocked.Increment(ref _pending) > MaxPending)
                {
                    Interlocked.Decrement(ref _pending);
                    return;
                }
                try
                {
                    _target.Post(s =>
                    {
                        Interlocked.Decrement(ref _pending);
                        try { d(s); } catch { }
                    }, state);
                }
                catch
                {
                    Interlocked.Decrement(ref _pending);
                    throw;
                }
            }

            public override SynchronizationContext CreateCopy()
            {
                return this;
            }
        }

        //GLog.WriteDebugLog can throw (Log.DebugLogDir creates the month folder outside any try,
        //e.g. UnauthorizedAccessException when not elevated). Init runs inside frm_Main2_Load, so a
        //log line must never be able to break startup.
        static void LogLine(string s)
        {
            try { GLog.WriteDebugLog(s); } catch { }
        }

        /// <summary>Call once, on the UI thread, before the first Sweep.</summary>
        public static void Init(Thread uiThread)
        {
            _uiThread = uiThread;
            try
            {
                const BindingFlags bf = BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
                Type se = typeof(Microsoft.Win32.SystemEvents);
                _handlersField = se.GetField("_handlers", bf);
                _lockField = se.GetField("eventLockObject", bf);
                Type info = se.Assembly.GetType("Microsoft.Win32.SystemEvents+SystemEventInvokeInfo");
                _syncContextField = info?.GetField("_syncContext", bf);
                _destThreadField = typeof(WindowsFormsSynchronizationContext).GetField("destinationThreadRef", bf);

                //The event keys are private static objects named On<Event>Event. Names are for the log only.
                foreach (FieldInfo f in se.GetFields(BindingFlags.NonPublic | BindingFlags.Static))
                {
                    if (f.FieldType != typeof(object) || !f.Name.StartsWith("On") || !f.Name.EndsWith("Event")) continue;
                    object key = f.GetValue(null);
                    if (key != null) _eventNames[key] = f.Name.Substring(2, f.Name.Length - 7);
                }

                _ready = _handlersField != null && _lockField != null && _syncContextField != null && _destThreadField != null;
            }
            catch
            {
                _ready = false;
            }
            if (!_ready)
            {
                LogLine("SYSEVENTS GUARD: NOT active - .NET internals not found, settings broadcasts are not guarded.");
                return;
            }
            Sweep();
            bool hooked = HookSystemEventsWindow();
            SubscribeInEventSweeps();
            LogLine(hooked
                ? "SYSEVENTS GUARD: active - checked before every broadcast is delivered, inside each settings event, and once a second."
                : "SYSEVENTS GUARD: active - checked inside each settings event and once a second (SystemEvents window not hooked).");
        }

        //One broadcast can raise two events (WM_THEMECHANGED: UserPreferenceChanging, then
        //UserPreferenceChanged), and SystemEvents copies the subscriber list separately for each.
        //A worker that subscribes while the first is being delivered (a dialog being built) lands
        //in the second copy unswept - GuardTest/SoakTest caught the UI thread waiting on exactly
        //that for ~2 s. These handlers are subscribed here, on the UI thread and before any worker
        //can subscribe, so they sit early in each list and are called directly: each event sweeps
        //itself before it reaches any later (worker) subscriber.
        static void SubscribeInEventSweeps()
        {
            try
            {
                Microsoft.Win32.SystemEvents.UserPreferenceChanging += (s, e) => Sweep();
                Microsoft.Win32.SystemEvents.UserPreferenceChanged += (s, e) => Sweep();
                Microsoft.Win32.SystemEvents.DisplaySettingsChanging += (s, e) => Sweep();
                Microsoft.Win32.SystemEvents.DisplaySettingsChanged += (s, e) => Sweep();
            }
            catch (Exception ex)
            {
                LogLine($"SYSEVENTS GUARD: could not subscribe the in-event sweeps: {ex.Message}");
            }
        }

        //The once-a-second sweep alone leaves a gap: a worker can subscribe, stop pumping and meet a
        //broadcast inside the same second (GuardTest churn mode deadlocked that way). SystemEvents
        //delivers every event from its own hidden window, so sweeping there, immediately before it
        //acts on a message, closes the gap.
        sealed class BroadcastWindowHook : NativeWindow
        {
            protected override void WndProc(ref Message m)
            {
                try { Sweep(); } catch { }
                base.WndProc(ref m);
            }
        }
        static BroadcastWindowHook _hook;   //held for the life of the process

        static bool HookSystemEventsWindow()
        {
            try
            {
                const BindingFlags bf = BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
                Type se = typeof(Microsoft.Win32.SystemEvents);
                object instance = se.GetField("systemEvents", bf)?.GetValue(null);
                if (instance == null) return false;     //no subscriber yet, so no window
                object handle = se.GetField("windowHandle", bf)?.GetValue(instance);
                if (!(handle is IntPtr) || (IntPtr)handle == IntPtr.Zero) return false;

                BroadcastWindowHook hook = new BroadcastWindowHook();
                hook.AssignHandle((IntPtr)handle);
                _hook = hook;
                return true;
            }
            catch (Exception ex)
            {
                LogLine($"SYSEVENTS GUARD: could not hook the SystemEvents window: {ex.Message}");
                return false;
            }
        }

        /// <summary>Safe on any thread. Walks at most a few hundred entries.</summary>
        public static void Sweep()
        {
            if (!_ready || _uiThread == null) return;
            try
            {
                object lockObj = _lockField.GetValue(null);
                if (lockObj == null) return;
                //Workers add subscriptions under this lock and only hold it briefly. Never wait
                //long on it: if it is busy, the next sweep is at most a second away.
                if (!Monitor.TryEnter(lockObj, 50)) return;

                int n = 0;
                Dictionary<string, int> perEvent = null;
                try
                {
                    IDictionary handlers = _handlersField.GetValue(null) as IDictionary;
                    if (handlers == null) return;
                    foreach (DictionaryEntry de in handlers)
                    {
                        IEnumerable list = de.Value as IEnumerable;
                        if (list == null) continue;
                        foreach (object info in list)
                        {
                            //Anything else (null, or a PostOnlyContext from an earlier sweep) is
                            //already safe.
                            WindowsFormsSynchronizationContext ctx = _syncContextField.GetValue(info) as WindowsFormsSynchronizationContext;
                            if (ctx == null) continue;
                            Thread target = (_destThreadField.GetValue(ctx) as WeakReference)?.Target as Thread;
                            if (ReferenceEquals(target, _uiThread)) continue;
                            //A thread that has exited: leave it. Control.Invoke checks whether the
                            //target thread is still alive and returns or throws at once - no wait.
                            if (target == null || !target.IsAlive) continue;

                            _syncContextField.SetValue(info, new PostOnlyContext(ctx));
                            n++;
                            string name;
                            if (!_eventNames.TryGetValue(de.Key, out name)) name = "?";
                            if (perEvent == null) perEvent = new Dictionary<string, int>();
                            int count;
                            perEvent.TryGetValue(name, out count);
                            perEvent[name] = count + 1;
                        }
                    }
                }
                finally
                {
                    Monitor.Exit(lockObj);
                }

                if (n > 0)
                {
                    //Two callers (watchdog thread, SystemEvents window thread), so add atomically.
                    int total = Interlocked.Add(ref _rerouted, n);
                    LogLine($"SYSEVENTS GUARD: rerouted {n} subscription(s) bound to other threads ["
                        + string.Join(", ", perEvent.Select(kv => $"{kv.Key} x{kv.Value}"))
                        + $"], {total} since start.");
                }
            }
            catch (Exception ex)
            {
                if (_failureLogged) return;
                _failureLogged = true;
                LogLine($"SYSEVENTS GUARD: sweep failed, will keep trying: {ex.Message}");
            }
        }
    }

    class GControl
    {
        public static IEnumerable<Control> GetChildItems(Control control, params Type[] ctrls)
        {
            var controls = control.Controls.Cast<Control>();

            return controls.SkipWhile(x => x is Form)
                .SelectMany(c => GetChildItems(c, ctrls))
                .Concat(controls)
                .Where(c => ctrls.Length is 0 || ctrls.Contains(c.GetType()));
        }
        public static IEnumerable<ToolStripItem> GetToolStripItems(ToolStrip ts)
        {
            var tsitems = ts.Items.Cast<ToolStripItem>();

            return tsitems.SelectMany(x => GetToolStripItems(x)).Concat(tsitems);

            IEnumerable<ToolStripItem> GetToolStripItems(ToolStripItem tsi)
            {
                IEnumerable<ToolStripItem> tsicollection = null;
                switch (tsi)
                {
                    case ToolStripDropDownButton tsddbtn:
                        tsicollection = tsddbtn.DropDownItems.Cast<ToolStripItem>();
                        return tsicollection.SelectMany(t => GetToolStripItems(t)).Concat(tsicollection);

                    case ToolStripMenuItem tsmi:
                        tsicollection = tsmi.DropDownItems.Cast<ToolStripItem>();
                        return tsicollection.SelectMany(t => GetToolStripItems(t)).Concat(tsicollection);

                    default: return new List<ToolStripItem>();
                }
            }
        }

        static Type[] UpdateCtrlTypes = new Type[]
        {
            typeof(Form),
            typeof(UserControl),
            typeof(Label),
            typeof(Button),
            typeof(CheckBox),
            typeof(Panel),
            typeof(ComboBox),
            typeof(GroupBox),
            typeof(ToolStrip),
            typeof(StatusStrip),
            typeof(ListView),
            typeof(TabPage),
            typeof(SplitterPanel),
            typeof(ToolStripButton)
        };
        static void Save(TEDisplay configUI)
        {
            IIniFile iniFile = new IIniFile(GDefine.DataDir.FullName + "Display\\" + configUI.FrmName + ".ini");
            iniFile.Write(configUI.CtrlName, nameof(TEDisplay), new bool[] {
                configUI.NoneDisable,
                configUI.OperDisable,
                configUI.TechDisable,
                configUI.EngrDisable});
        }
        static void Load(TEDisplay configUI)
        {
            IIniFile iniFile = new IIniFile(GDefine.DataDir.FullName + "Display\\" + configUI.FrmName + ".ini");
            bool[] a = new bool[] {
                configUI.NoneDisable,
                configUI.OperDisable,
                configUI.TechDisable,
                configUI.EngrDisable }; 
            var dd = iniFile.ReadBoolArray(configUI.CtrlName, nameof(TEDisplay), ref a);

            configUI.NoneDisable = a[0];
            configUI.OperDisable = a[1];
            configUI.TechDisable = a[2];
            configUI.EngrDisable = a[3];
        }
        public static void UpdateFormControl(Form frm)
        {
            if (!frm.Created) return;

            GetChildItems(frm, UpdateCtrlTypes).ToList().ForEach(ctrl =>
            {
                if (ctrl is ToolStrip)
                {
                    GetToolStripItems(ctrl as ToolStrip).ToList().ForEach(tsitem =>
                    {
                    #region

                    var configUIts = new TEDisplay(frm.Name, tsitem.Name);
                        Load(configUIts);

                        switch ((ELevel)NUtils.UserAcc.Active.GroupID)
                        {
                            case ELevel.None:
                                tsitem.Enabled = !configUIts.NoneDisable;
                                break;
                            case ELevel.Operator:
                                tsitem.Enabled = !configUIts.OperDisable;
                                break;
                            case ELevel.Technician:
                                tsitem.Enabled = !configUIts.TechDisable;
                                break;
                            case ELevel.Engineer:
                                tsitem.Enabled = !configUIts.EngrDisable;
                                break;
                            default:
                            case ELevel.Admin:
                                tsitem.Enabled = true;
                                break;
                        }

                        tsitem.MouseDown -= Target_MouseDown;
                        tsitem.MouseDown += Target_MouseDown;
                    #endregion
                });

                    return; //return to block toolstrip as UI
                }

                #region

                var configUI = new TEDisplay(frm.Name, ctrl.Name);
                Load(configUI);

                frm.Invoke(new Action(() =>
                {
                    switch ((ELevel)NUtils.UserAcc.Active.GroupID)
                    {
                        case ELevel.None:
                            ctrl.Enabled = !configUI.NoneDisable;
                            break;
                        case ELevel.Operator:
                            ctrl.Enabled = !configUI.OperDisable;
                            break;
                        case ELevel.Technician:
                            ctrl.Enabled = !configUI.TechDisable;
                            break;
                        case ELevel.Engineer:
                            ctrl.Enabled = !configUI.EngrDisable;
                            break;
                        default:
                        case ELevel.Admin:
                            ctrl.Enabled = true;
                            break;
                    }
                }));

                ctrl.MouseDown -= Target_MouseDown;
                ctrl.MouseDown += Target_MouseDown;
                #endregion
            });
        }
        static void Target_MouseDown(object sender, MouseEventArgs e)
        {
            if (NUtils.UserAcc.Active.GroupID < (int)ELevel.Admin) return;

            if (e.Button == MouseButtons.Left) return;

            switch (sender)
            {
                case Control ctrl:
                    {
                        if (ctrl.Name.Contains("Login")) return;

                        TEDisplay configUI = new TEDisplay(ctrl.FindForm().Name, ctrl.Name);
                        Load(configUI);

                        ctrl.Enabled = false;

                        ShowCMS(configUI, ctrl.GetType().Name, $"Text: {ctrl.Text}", (a, b) =>
                        {
                            ctrl.Enabled = true;
                            Save(configUI);
                        });
                    }
                    break;
                case ToolStripItem tsitem:
                    {
                        if (tsitem.Name.Contains("Login")) return;

                        TEDisplay configUI = new TEDisplay(tsitem.Owner.FindForm().Name, tsitem.Name);
                        Load(configUI);

                        tsitem.Enabled = false;

                        ShowCMS(configUI, tsitem.GetType().Name, $"Text: {tsitem.Text}", (a, b) =>
                        {
                            tsitem.Enabled = true;
                            Save(configUI);
                        });
                    }
                    break;
            }
            #region cms
            void ShowCMS(TEDisplay configUI, string type, string text, ToolStripDropDownClosingEventHandler closing_event)
            {
                Size size = new Size(160, 23);
                ContextMenuStrip cms = new ContextMenuStrip();

                ToolStripItem[] tslist = new ToolStripItem[]
                {
                    new ToolStripLabel("Control Access") { ForeColor = Color.Navy, Font = new Font("Tahoma", 9, FontStyle.Bold) },
                    new ToolStripLabel(type) { ForeColor = Color.Navy },
                    new ToolStripLabel(text) { ForeColor = Color.Navy },
                    new ToolStripSeparator(),
                    new ToolStripLabel("Disable Access for") { ForeColor = Color.Navy, Font = new Font("Tahoma", 9, FontStyle.Bold) },
                    new ToolStripButton("None", null, (a, b) => configUI.NoneDisable = (a as ToolStripButton).Checked) { CheckOnClick = true, Checked = configUI.NoneDisable, Size = size },
                    new ToolStripButton("Operator", null, (a, b) => configUI.OperDisable = (a as ToolStripButton).Checked) { CheckOnClick = true, Checked = configUI.OperDisable, Size = size },
                    new ToolStripButton("Technician", null, (a, b) => configUI.TechDisable = (a as ToolStripButton).Checked) { CheckOnClick = true, Checked = configUI.TechDisable, Size = size },
                    new ToolStripButton("Engineer", null, (a, b) => configUI.EngrDisable = (a as ToolStripButton).Checked) { CheckOnClick = true, Checked = configUI.EngrDisable, Size = size },
                    new ToolStripSeparator(),
                    new ToolStripLabel("Preview UI Mode"){ ForeColor = Color.Navy, Font = new Font("Tahoma", 9, FontStyle.Bold) },
                    new ToolStripButton(nameof(ELevel.None), null, (a, b) => PreviewMode(ELevel.None)),
                    new ToolStripButton(nameof(ELevel.Operator), null, (a, b) => PreviewMode(ELevel.Operator)),
                    new ToolStripButton(nameof(ELevel.Technician), null, (a, b) => PreviewMode(ELevel.Technician)),
                    new ToolStripButton(nameof(ELevel.Engineer), null, (a, b) => PreviewMode(ELevel.Engineer)),
                };

                cms.Font = new Font("Tahoma", 9);
                cms.Items.AddRange(tslist);
                cms.Click += (a, b) => cms.AutoClose = false;
                cms.MouseLeave += (a, b) => cms.AutoClose = true;
                cms.Closing += closing_event;
                cms.Show(Cursor.Position);

                void PreviewMode(ELevel elevel)
                {
                    cms.Close();
                    var currentuser = (ELevel)NUtils.UserAcc.Active.GroupID;
                    NUtils.UserAcc.Users.User[NUtils.UserAcc.Active.UserIndex].GroupID = (int)elevel;
                    Application.OpenForms.Cast<Form>().ToList().ForEach(x => UpdateFormControl(x));
                    MessageBox.Show($"Exit {elevel} preview mode");
                    NUtils.UserAcc.Users.User[NUtils.UserAcc.Active.UserIndex].GroupID = (int)currentuser;
                    Application.OpenForms.Cast<Form>().ToList().ForEach(x => UpdateFormControl(x));
                }
            }
            #endregion
        }

        public static void LogForm(Form frm)
        {
            GetChildItems(frm).ToList().ForEach(ctrl =>
            {
                switch (ctrl)
                {
                    case Button btn:
                        {
                            btn.MouseDown += (a, b) => Event.CTRL.Set($"{frm.Name},{btn.Name}", "");
                        }
                        break;
                    case ComboBox combo:
                        {
                            combo.MouseDown += (a, b) => combo.Tag = combo.Text;
                            combo.SelectionChangeCommitted += (a, b) =>
                            {
                                Event.CTRL.Set($"{frm.Name},{combo.Name}_{combo.Tag.ToString()}_>_{combo.SelectedItem.ToString()}", "");
                            };
                        }
                        break;
                    case Label lbl:
                        {
                            lbl.MouseDown += (a, b) => Event.CTRL.Set($"{frm.Name},{lbl.Name}","");
                        }
                        break;
                    case CheckBox checkBox:
                        {
                            checkBox.Click += (a, b) => Event.CTRL.Set($"{frm.Name},{checkBox.Name}_{checkBox.Checked}", "");
                        }
                        break;
                    case ToolStrip toolStrip:
                        {
                            GetToolStripItems(toolStrip).ToList().ForEach(y =>
                            {
                                y.MouseDown += (a, b) => Event.CTRL.Set($"{frm.Name},{y.Name}", "");
                            });
                        }
                        break;
                    case PropertyGrid propertyGrid:
                        {
                            propertyGrid.PropertyValueChanged += (a, b) => Event.CTRL.Set($"{b.ChangedItem.PropertyDescriptor.Name}: {b.OldValue} => {b.ChangedItem.Value}", "");
                        }
                        break;
                }
            });
        }

        public static void UI_Disable(params dynamic[] except_ctrl)
        {
            Application.OpenForms.OfType<Form>()/*.Where(x => !(x is frmPrompt))*/.Where(f => !except_ctrl.Contains(f)).ToList().ForEach(f =>
            {
                GetChildItems(f).ToList().ForEach(c =>
                {
                    f.Invoke(new Action(() =>
                    {
                        if (c is ToolStrip)
                        {
                            GetToolStripItems(c as ToolStrip).ToList().ForEach(t => t.Enabled = except_ctrl.Contains(t));
                            return;
                        }
                        if (!c.HasChildren) c.Enabled = except_ctrl.Contains(c);
                    }));
                });
            });
        }
        public static void UI_Enable()
        {
            Application.OpenForms.OfType<Form>().ToList().ForEach(f =>
            {
                GetChildItems(f).ToList().ForEach(c =>
                {
                    try
                    {
                        f.Invoke(new Action(() =>
                        {
                            if (c is ToolStrip) GetToolStripItems(c as ToolStrip).ToList().ForEach(t => t.Enabled = true);
                            c.Enabled = true;
                            //UpdateDisplay(f);

                        }));
                    }
                    catch { }
                });
            });
        }
    }

    public class TEDisplay
    {
        public string FrmName;
        public string CtrlName;

        public bool NoneDisable = false;
        public bool OperDisable = false;
        public bool TechDisable = false;
        public bool EngrDisable = false;

        public TEDisplay(string frmName, string ctrlName)
        {
            FrmName = frmName;
            CtrlName = ctrlName;
        }
    }

    public class MsgBox
    {
        public static void Processing(string msg, Action action, Action cancelaction)
        {
            if (Application.OpenForms.Count is 0)
            {
                new frmProcessing(action, cancelaction, msg).ShowDialog();
            }
            else
            {
                Application.OpenForms[0].Invoke(new Action(() => new frmProcessing(action, cancelaction, msg).ShowDialog()));
            }
        }
        public static void Processing(string msg, Action action)
        {
            Processing(msg, action, null);
        }
    }
}
