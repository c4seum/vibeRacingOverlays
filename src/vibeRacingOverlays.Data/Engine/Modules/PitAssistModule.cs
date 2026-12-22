using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>Result of <see cref="PitAssistModule"/>: the pit lane: distance to the box, speed against the limit.</summary>
    public sealed class PitAssistInfo
    {
        public static readonly PitAssistInfo Empty = new PitAssistInfo();
    }

    public sealed class PitAssistModule : EngineModule
    {
    }
}
