using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>Result of <see cref="PitRejoinModule"/>: where the player comes out after a stop now.</summary>
    public sealed class PitRejoinInfo
    {
        public static readonly PitRejoinInfo Empty = new PitRejoinInfo();
    }

    public sealed class PitRejoinModule : EngineModule
    {
    }
}
