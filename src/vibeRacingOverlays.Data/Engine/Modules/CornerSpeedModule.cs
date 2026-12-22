using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>Result of <see cref="CornerSpeedModule"/>: braking and minimum speeds per corner.</summary>
    public sealed class CornerSpeedInfo
    {
        public static readonly CornerSpeedInfo Empty = new CornerSpeedInfo();
    }

    public sealed class CornerSpeedModule : EngineModule
    {
    }
}
