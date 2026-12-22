using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>Result of <see cref="TrackRejoinModule"/>: getting back on track after a spin.</summary>
    public sealed class TrackRejoinInfo
    {
        public static readonly TrackRejoinInfo Empty = new TrackRejoinInfo();
    }

    public sealed class TrackRejoinModule : EngineModule
    {
    }
}
