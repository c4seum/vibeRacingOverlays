using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>Result of <see cref="SectorsModule"/>: sector times.</summary>
    public sealed class SectorsInfo
    {
        public static readonly SectorsInfo Empty = new SectorsInfo();
    }

    public sealed class SectorsModule : EngineModule
    {
    }
}
