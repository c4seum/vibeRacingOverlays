using System.IO;
using System.Security.Cryptography;
using System.Windows.Interop;
using System.Windows.Threading;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Overlay;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Engine;

namespace vibeRacingOverlays.App
{
    /// <summary>
    /// The widgets with their settings, hotkeys and preset library, without a window or tray icon. The app puts its window
    /// around it; another program can run the same widgets on its own telemetry and show the editor on a page.
    /// Make and use it on the UI thread.
    /// </summary>
    public sealed class OverlayModule : IDisposable
    {
        readonly Instance instance;
        readonly PresetLibrary library;
        readonly bool shared;
        HwndSource hotkeys;

        public readonly AppSettings Settings;
        public readonly TelemetryService Telemetry;
        public readonly OverlayManager Overlays;

        /// <summary>Where the engine keeps what it measures (track shapes, pit loss...). For the program whose telemetry is used here.</summary>
        public static string MeasuredFolder { get { return Path.Combine(AppSettings.Folder, "measured"); } }

        /// <summary>
        /// Null when the widgets already run with this settings folder, here or in another program: two would write the same
        /// settings. The running one is then asked to show itself.
        /// </summary>
        /// <param name="telemetry">Null = its own, with the source from the settings.</param>
        /// <param name="show">Another start asks to come to the front.</param>
        /// <param name="exit">The installer or another program asks to stop.</param>
        public static OverlayModule Open(TelemetryService telemetry, Action show, Action exit)
        {
            var instance = Instance.Take(show, exit);
            return instance == null ? null : new OverlayModule(instance, telemetry);
        }

        OverlayModule(Instance instance, TelemetryService telemetry)
        {
            this.instance = instance;
            Settings = AppSettings.Load();
            Settings.StartupBackup();   // before anything can be saved
            var saved = File.Exists(AppSettings.SettingsFile) ? File.GetLastWriteTimeUtc(AppSettings.SettingsFile) : DateTime.MinValue;
            library = new PresetLibrary(Settings, Dispatcher.CurrentDispatcher);
            library.Start(saved);   // takes in preset files that were added or changed while the app was closed
            UI.ThemeManager.Apply(Settings.Theme);
            TextMeasure.SetFont(Settings.Font);
            shared = telemetry != null;
            Telemetry = telemetry ?? new TelemetryService { Mode = Settings.Source, LivePositions = Settings.LivePositions, StoreFolder = MeasuredFolder };
            if (!shared) Telemetry.Start();
            Overlays = new OverlayManager(Settings, Telemetry);
        }

        /// <summary>The editor for these widgets; whoever makes it disposes it.</summary>
        public Editor CreateEditor() { return new Editor(Settings, Telemetry, Overlays, shared); }

        /// <summary>Puts the widgets on screen and listens to the hotkeys.</summary>
        public void Start()
        {
            // a window of its own that nobody sees, so the hotkeys don't depend on the editor being made
            hotkeys = new HwndSource(new HwndSourceParameters("vibeRacingOverlays hotkeys") { ParentWindow = new IntPtr(-3), WindowStyle = 0 });   // HWND_MESSAGE
            Overlays.RegisterHotkeys(hotkeys.Handle);
            Overlays.Start();
        }

        public void Dispose()
        {
            library.Dispose();
            Overlays.Dispose();
            if (hotkeys != null) hotkeys.Dispose();
            if (!shared) Telemetry.Dispose();
            instance.Dispose();
        }

        /// <summary>The widgets run with this settings folder, here or in another program.</summary>
        public static bool Running { get { return Instance.Exists(); } }

        /// <summary>Asks the program that runs the widgets to stop. False when it is too old to understand that.</summary>
        public static bool AskToStop() { return Instance.AskToStop(); }

        /// <summary>
        /// One app per settings folder: with the app running in the tray, starting it again (Start menu) would
        /// otherwise give two apps writing the same settings. The second start asks the first to show its window.
        /// DEV, release and --settings-dir test folders each count separately.
        /// </summary>
        sealed class Instance : IDisposable
        {
            readonly Mutex mutex;
            readonly List<(EventWaitHandle Event, RegisteredWaitHandle Wait)> requests = new List<(EventWaitHandle, RegisteredWaitHandle)>();

            Instance(Mutex mutex) { this.mutex = mutex; }

            static string Name
            {
                get
                {
                    byte[] hash = SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(AppSettings.Folder.TrimEnd('\\').ToLowerInvariant()));
                    return @"Local\vibeRacingOverlays-" + Convert.ToHexString(hash, 0, 8);
                }
            }

            [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int processId);

            public static Instance Take(Action show, Action exit)
            {
                bool first;
                var mutex = new Mutex(true, Name, out first);
                if (!first)
                {
                    mutex.Dispose();
                    AllowSetForegroundWindow(-1);   // ASFW_ANY: the running app may bring its window to the front
                    Set(Name + "-show");
                    return null;
                }
                var i = new Instance(mutex);
                i.On(Name + "-show", show);
                i.On(Name + "-exit", exit);
                // the installer and the DEV build script know the process only: closing the window just hides it to the tray
                i.On(App.ExitEventName(Environment.ProcessId), exit);
                return i;
            }

            void On(string name, Action what)
            {
                var ui = Dispatcher.CurrentDispatcher;
                var e = new EventWaitHandle(false, EventResetMode.AutoReset, name);
                requests.Add((e, ThreadPool.RegisterWaitForSingleObject(e, (s, timedOut) => ui.BeginInvoke(what), null, -1, false)));
            }

            static bool Set(string name)
            {
                EventWaitHandle e;
                if (!EventWaitHandle.TryOpenExisting(name, out e)) return false;
                using (e) return e.Set();
            }

            public static bool Exists()
            {
                Mutex m;
                if (!Mutex.TryOpenExisting(Name, out m)) return false;
                m.Dispose();
                return true;
            }

            public static bool AskToStop() { return Set(Name + "-exit"); }

            public void Dispose()
            {
                foreach (var r in requests) { r.Wait.Unregister(null); r.Event.Dispose(); }
                mutex.ReleaseMutex();
                mutex.Dispose();
            }
        }
    }
}
