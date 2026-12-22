using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>Result of <see cref="TrackMapModule"/>: the shape of the track, from an own lap.</summary>
    public sealed class TrackMapInfo
    {
        public static readonly TrackMapInfo Empty = new TrackMapInfo();
    }

    public sealed class TrackMapModule : EngineModule
    {
    }
}
