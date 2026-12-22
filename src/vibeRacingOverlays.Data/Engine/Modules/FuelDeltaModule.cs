using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>Result of <see cref="FuelDeltaModule"/>: the fuel of this lap against the target.</summary>
    public sealed class FuelDeltaInfo
    {
        public static readonly FuelDeltaInfo Empty = new FuelDeltaInfo();
    }

    public sealed class FuelDeltaModule : EngineModule
    {
    }
}
