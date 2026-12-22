using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>Result of <see cref="InputTraceModule"/>: the pedals and steering of the last seconds.</summary>
    public sealed class InputTraceInfo
    {
        public static readonly InputTraceInfo Empty = new InputTraceInfo();
    }

    public sealed class InputTraceModule : EngineModule
    {
    }
}
