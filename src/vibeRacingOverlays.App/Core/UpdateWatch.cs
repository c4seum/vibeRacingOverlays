using System.Diagnostics;
using System.Windows.Threading;
using vibeRacingOverlays.Data.Engine;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Core
{
    /// <summary>
    /// Looks for a newer release of a program around the widgets (vibeRacingDashboards, vibeRacingHub): shortly after the start
    /// and then twice a day, like the overlays themselves. Never during a race, and never in a DEV build. It only tells;
    /// nothing is downloaded. Make it on the UI thread.
    /// </summary>
    public sealed class UpdateWatch : IDisposable
    {
        /// <summary>Until the first look, between two looks, and until it tries again when there was a race.</summary>
        public static readonly TimeSpan First = TimeSpan.FromSeconds(5), Next = TimeSpan.FromHours(12), AfterRace = TimeSpan.FromMinutes(5);

        readonly string repository, version;
        readonly Func<bool> racing;
        readonly Action<UpdateInfo> found;
        readonly DispatcherTimer timer = new DispatcherTimer { Interval = First };
        string told;
        bool disposed;

        /// <param name="version">The version that runs now.</param>
        /// <param name="racing">Asked right before looking: true = not now.</param>
        /// <param name="found">Called on the UI thread, once for each new version.</param>
        public UpdateWatch(string repository, string version, Func<bool> racing, Action<UpdateInfo> found)
        {
            this.repository = repository;
            this.version = version;
            this.racing = racing;
            this.found = found;
            timer.Tick += async (s, e) =>
            {
                timer.Stop();   // a slow answer takes longer than the first interval
                timer.Interval = await Look();
                if (!disposed) timer.Start();
            };
            // a test feed also turns it on in a DEV build, like UpdateCheck.Enabled
            Active = UpdateCheck.FeedOverride != null || !BuildInfo.IsDev;
            if (Active) timer.Start();
        }

        /// <summary>False in a DEV build: it never looks.</summary>
        public bool Active { get; }

        /// <summary>Looks once, unless there is a race. Returns how long to wait until the next time.</summary>
        public async Task<TimeSpan> Look()
        {
            if (racing()) return AfterRace;
            var info = await UpdateCheck.FindAsync(repository, version);
            if (info != null && !disposed && told != info.Version)
            {
                told = info.Version;
                found(info);
            }
            return Next;
        }

        /// <summary>There is a race, or it can't be ruled out.</summary>
        /// <param name="telemetry">Null = iRacing isn't read: then a running sim counts as a race.</param>
        public static bool Racing(TelemetryService telemetry)
        {
            return telemetry != null ? Racing(telemetry.IRacingConnected, telemetry.Latest) : SimRuns();
        }

        /// <summary>While the session still loads, its type isn't known yet.</summary>
        public static bool Racing(bool connected, RaceSnapshot latest) { return connected && (!latest.Connected || latest.IsRace); }

        static bool SimRuns()
        {
            foreach (string name in new[] { "iRacingSim64DX11", "iRacingSim64" })
            {
                var all = Process.GetProcessesByName(name);
                foreach (var p in all) p.Dispose();
                if (all.Length > 0) return true;
            }
            return false;
        }

        public void Dispose()
        {
            disposed = true;
            timer.Stop();
        }
    }
}
