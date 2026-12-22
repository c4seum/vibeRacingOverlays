using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>
    /// The flags a driver has to react to. The order is the priority when several count: first what only you can solve
    /// (penalties and damage: ignoring them ends your race), then danger on the track by how much you must slow down,
    /// then traffic, then how far the race is, and green last because it asks for nothing.
    /// </summary>
    public enum FlagKind
    {
        None = 0, Disqualified, Black, Repair, FurledBlack, Red, YellowWaving, Yellow, Debris, Blue, Checkered, White, Green,
    }

    /// <summary>Result of <see cref="FlagsModule"/>: the flags that count for the player now. Which one is shown depends on the widget's settings (<see cref="FlagPicker"/>).</summary>
    public sealed class FlagsInfo
    {
        public static readonly FlagsInfo Empty = new FlagsInfo(0, 0);

        readonly uint active;
        /// <summary>Changes with every session: a flag of the session before must not stay on screen.</summary>
        public readonly int Session;

        public FlagsInfo(uint active, int session) { this.active = active; Session = session; }

        /// <summary>One bit per <see cref="FlagKind"/>.</summary>
        public static uint Bit(FlagKind k) { return k == FlagKind.None ? 0 : 1u << (int)k; }
        public bool IsActive(FlagKind k) { return (active & Bit(k)) != 0; }
        internal bool Same(uint active, int session) { return this.active == active && Session == session; }

        /// <summary>The most important active flag among the wanted ones.</summary>
        public FlagKind Top(uint wanted)
        {
            uint both = active & wanted;
            return both == 0 ? FlagKind.None : (FlagKind)System.Numerics.BitOperations.TrailingZeroCount(both);
        }
    }

    public sealed class FlagsModule : EngineModule
    {
        /// <summary>Green is news for a moment only.</summary>
        public const double GreenTime = 4;
        /// <summary>The checkered flag goes away this long after you have finished: iRacing keeps it out until the session closes.</summary>
        public const double CheckeredAfterFinish = 10;

        const SessionFlags AnyYellow = SessionFlags.Yellow | SessionFlags.YellowWaving | SessionFlags.Caution | SessionFlags.CautionWaving;
        const SessionFlags AnyGreen = SessionFlags.Green | SessionFlags.GreenHeld;
        const SessionFlags DriverBits = SessionFlags.Disqualify | SessionFlags.Black | SessionFlags.Repair | SessionFlags.Furled;

        bool first = true, wasGreen, wasDanger;
        double greenUntil = double.MinValue, finishedAt = double.NaN, lastTime = double.MinValue;
        int session;
        FlagsInfo info = FlagsInfo.Empty;

        public override void Reset()
        {
            session++;
            first = true;
            wasGreen = wasDanger = false;
            greenUntil = lastTime = double.MinValue;
            finishedAt = double.NaN;
        }

        public override void Track(TelemetryState s, SessionInfo si)
        {
            double t = s.SessionTime;
            if (t < lastTime - 1) { greenUntil = double.MinValue; finishedAt = double.NaN; }   // the clock went back (replay)
            lastTime = t;

            var f = s.SessionFlags;
            bool green = (f & AnyGreen) != 0, danger = (f & (AnyYellow | SessionFlags.Red)) != 0;
            // iRacing can keep the green bit on: only new when it comes on, or when the yellow or red next to it goes away.
            // Joining halfway a session (first frame) isn't a start
            if (danger || !green) greenUntil = double.MinValue;
            else if (!first && (!wasGreen || wasDanger)) greenUntil = t + GreenTime;
            first = false;
            wasGreen = green;
            wasDanger = danger;
        }

        public override void Build(RaceSnapshot snap, TelemetryState s, SessionInfo si)
        {
            var f = s.SessionFlags;
            // your own flags are in both: the session flags are what iRacing shows you, the car's what everybody sees of you
            if (snap.Player != null) f |= snap.Player.DriverFlags & DriverBits;

            bool checkered = (f & SessionFlags.Checkered) != 0;
            if (!checkered || !snap.PlayerSessionDone) finishedAt = double.NaN;
            else if (double.IsNaN(finishedAt)) finishedAt = s.SessionTime;
            bool finished = s.SessionTime - finishedAt >= CheckeredAfterFinish;   // false while not finished (NaN)

            uint a = 0;
            void On(FlagKind k, bool on) { if (on) a |= FlagsInfo.Bit(k); }
            On(FlagKind.Disqualified, (f & SessionFlags.Disqualify) != 0);
            On(FlagKind.Black, (f & SessionFlags.Black) != 0);
            On(FlagKind.Repair, (f & SessionFlags.Repair) != 0);
            On(FlagKind.FurledBlack, (f & SessionFlags.Furled) != 0);
            On(FlagKind.Red, (f & SessionFlags.Red) != 0);
            On(FlagKind.YellowWaving, (f & (SessionFlags.YellowWaving | SessionFlags.CautionWaving)) != 0);
            // also while it is waved: who switched the waving one off still sees yellow
            On(FlagKind.Yellow, (f & AnyYellow) != 0);
            On(FlagKind.Debris, (f & SessionFlags.Debris) != 0);
            On(FlagKind.Blue, (f & SessionFlags.Blue) != 0);
            On(FlagKind.Checkered, checkered && !finished);
            On(FlagKind.White, (f & SessionFlags.White) != 0 && !checkered);
            On(FlagKind.Green, s.SessionTime < greenUntil && !checkered);
            if (!info.Same(a, session)) info = new FlagsInfo(a, session);
            snap.Flag = info;
        }
    }

    /// <summary>
    /// Chooses the flag on screen: the most important of the wanted ones. A flag stays at least a minimum time, so one that
    /// comes and goes doesn't flicker; only a more important flag takes its place earlier. One per widget: it remembers.
    /// </summary>
    public sealed class FlagPicker
    {
        FlagKind shown;
        double since;
        int session;

        /// <summary>Asking twice for the same moment gives the same answer (the window asks, then the drawing).</summary>
        public FlagKind Pick(FlagsInfo info, uint wanted, double minSeconds, double now)
        {
            var top = info.Top(wanted);
            // another session, a clock that went back, or a flag that was switched off in the settings
            if (info.Session != session || now < since || (FlagsInfo.Bit(shown) & wanted) == 0) shown = FlagKind.None;
            session = info.Session;
            if (top == shown) return shown;
            bool held = shown != FlagKind.None && now - since < minSeconds;
            if (held && (top == FlagKind.None || top > shown)) return shown;
            shown = top;
            since = now;
            return shown;
        }
    }
}
