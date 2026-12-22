using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>Result of <see cref="FasterClassModule"/>: a faster class (or a lapping car) coming up behind.</summary>
    public sealed class FasterClassInfo
    {
        public static readonly FasterClassInfo Empty = new FasterClassInfo();
    }

    public sealed class FasterClassModule : EngineModule
    {
    }
}
