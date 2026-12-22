using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>Result of <see cref="WeatherModule"/>: trends of the weather and the wind on the car.</summary>
    public sealed class WeatherInfo
    {
        public static readonly WeatherInfo Empty = new WeatherInfo();
    }

    public sealed class WeatherModule : EngineModule
    {
    }
}
