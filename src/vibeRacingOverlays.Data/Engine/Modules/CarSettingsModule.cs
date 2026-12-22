using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>Result of <see cref="CarSettingsModule"/>: the in-car adjustments and their last change.</summary>
    public sealed class CarSettingsInfo
    {
        public static readonly CarSettingsInfo Empty = new CarSettingsInfo();
    }

    public sealed class CarSettingsModule : EngineModule
    {
    }
}
