using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>Result of <see cref="FlagsModule"/>: the flag that matters most to the player now.</summary>
    public sealed class FlagsInfo
    {
        public static readonly FlagsInfo Empty = new FlagsInfo();
    }

    public sealed class FlagsModule : EngineModule
    {
    }
}
