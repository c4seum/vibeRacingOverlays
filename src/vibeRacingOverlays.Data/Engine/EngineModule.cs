using System.IO;
using System.Text.Json;
using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine
{
    /// <summary>
    /// A calculation of its own next to the RaceEngine, usually for one widget (Engine\Modules). Runs on the telemetry
    /// thread. It hands its result to the snapshot as a new object: widgets read it on another thread.
    /// </summary>
    public abstract class EngineModule
    {
        /// <summary>Files to keep between runs (per track...); null = keep nothing (demo, tests).</summary>
        public EngineStore Store;

        /// <summary>Another event, or the next session of the same one: what was measured before doesn't count.</summary>
        public virtual void Reset() { }

        /// <summary>Every telemetry frame (60 Hz): keep it cheap and don't allocate.</summary>
        public virtual void Track(TelemetryState s, SessionInfo session) { }

        /// <summary>20 times a second, after the cars, classes, relative and fuel of the snapshot are filled in.</summary>
        public virtual void Build(RaceSnapshot snap, TelemetryState s, SessionInfo session) { }

        /// <summary>
        /// Changes the demo's telemetry so this module has something to show. Without <paramref name="events"/> only values
        /// nobody else shows; what other widgets react to (flags, pits, a spin) only with it.
        /// </summary>
        public virtual void Demo(TelemetryState s, SessionInfo session, bool events) { }

        /// <summary>One of every module. The order only matters when one uses another's result in Build.</summary>
        public static EngineModule[] All()
        {
            return new EngineModule[]
            {
                new Modules.InputTraceModule(),
                new Modules.RadarModule(),
                new Modules.FasterClassModule(),
                new Modules.FlagsModule(),
                new Modules.PitRejoinModule(),
                new Modules.PitAssistModule(),
                new Modules.TrackRejoinModule(),
                new Modules.WeatherModule(),
                new Modules.FuelDeltaModule(),
                new Modules.TrackMapModule(),
                new Modules.SectorsModule(),
                new Modules.DuelModule(),
                new Modules.CornerSpeedModule(),
                new Modules.CarSettingsModule(),
                new Modules.TiresModule(),
            };
        }
    }

    /// <summary>Small JSON files next to the settings, for what is measured once and used in later sessions.</summary>
    public sealed class EngineStore
    {
        static readonly JsonSerializerOptions Options = new JsonSerializerOptions { IncludeFields = true };
        readonly string folder;

        public EngineStore(string folder) { this.folder = folder; }

        string PathOf(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            return Path.Combine(folder, name + ".json");
        }

        /// <summary>Null when there is none or it can't be read.</summary>
        public T Load<T>(string name) where T : class
        {
            try { string p = PathOf(name); return File.Exists(p) ? JsonSerializer.Deserialize<T>(File.ReadAllText(p), Options) : null; }
            catch (Exception) { return null; }
        }

        /// <summary>Via a second file, so a crash halfway never leaves half a file.</summary>
        public void Save<T>(string name, T value)
        {
            try
            {
                Directory.CreateDirectory(folder);
                string p = PathOf(name);
                File.WriteAllText(p + ".tmp", JsonSerializer.Serialize(value, Options));
                File.Move(p + ".tmp", p, true);
            }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine("Store: " + ex); }
        }
    }
}
