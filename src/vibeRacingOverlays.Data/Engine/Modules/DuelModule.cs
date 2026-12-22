using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>Result of <see cref="DuelModule"/>: the fight with the car ahead or behind.</summary>
    public sealed class DuelInfo
    {
        public static readonly DuelInfo Empty = new DuelInfo();
    }

    public sealed class DuelModule : EngineModule
    {
    }
}
