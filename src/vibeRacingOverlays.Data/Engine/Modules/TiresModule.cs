using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>Result of <see cref="TiresModule"/>: the tires and when they were last measured.</summary>
    public sealed class TiresInfo
    {
        public static readonly TiresInfo Empty = new TiresInfo();
    }

    public sealed class TiresModule : EngineModule
    {
    }
}
