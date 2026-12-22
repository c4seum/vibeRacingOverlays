using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>Result of <see cref="RadarModule"/>: the cars alongside and close by.</summary>
    public sealed class RadarInfo
    {
        public static readonly RadarInfo Empty = new RadarInfo();
    }

    public sealed class RadarModule : EngineModule
    {
    }
}
