using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>A car behind the player that is of a faster class, or of the player's own class and a lap ahead.</summary>
    public sealed class FasterCar
    {
        public int CarIdx;
        public int ClassId;
        public string ClassName = "";
        public uint ClassColor;
        /// <summary>Place of its class in the field: 1 = the fastest.</summary>
        public int ClassRank;
        /// <summary>The player's own class: it is lapping the player.</summary>
        public bool OwnClass;
        /// <summary>Seconds behind the player, steady to a tenth (0 while it passes).</summary>
        public double Gap;
        /// <summary>The smallest gap of this approach. Compare the warning time with this one: it doesn't go up and down around the limit.</summary>
        public double Nearest;
        /// <summary>It is getting closer (or was until a moment ago), or it is passing.</summary>
        public bool Coming;
        public bool Passing;
        /// <summary>Seconds until it reaches the player at the present closing speed: whole seconds, above 20 in steps of 5, at most <see cref="FasterClassModule.LongestHereIn"/>; -1 = unknown or not closing now.</summary>
        public int HereIn = -1;
        /// <summary>Right behind the car before it in the list: of the faster classes only, and with the own class too.</summary>
        internal bool FollowsFaster, FollowsAny;
    }

    /// <summary>Result of <see cref="FasterClassModule"/>: the faster (and lapping) cars behind the player, the nearest first.</summary>
    public sealed class FasterClassInfo
    {
        public static readonly FasterClassInfo Empty = new FasterClassInfo();
        public IReadOnlyList<FasterCar> Cars = new FasterCar[0];

        /// <summary>The car to warn for, or null.</summary>
        /// <param name="seconds">Warn from this gap on.</param>
        /// <param name="ownClass">Also cars of the player's own class that lap the player.</param>
        /// <param name="more">Cars right behind it.</param>
        public FasterCar Warning(double seconds, bool ownClass, out int more)
        {
            more = 0;
            FasterCar first = null;
            foreach (var c in Cars)
            {
                if (c.OwnClass && !ownClass) continue;
                if (first == null) { if (c.Coming && c.Nearest <= seconds) first = c; continue; }
                if (!(ownClass ? c.FollowsAny : c.FollowsFaster)) break;
                more++;
            }
            return first;
        }
    }

    /// <summary>
    /// Follows the gap of every car behind the player and works out whether it is closing and when it arrives. The
    /// closing speed is the slope of the gap over the last seconds; steps in the gap that no car can drive (the line,
    /// another reference lap time) are taken out, a jump (tow, reset) starts over.
    /// </summary>
    public sealed class FasterClassModule : EngineModule
    {
        public const int LongestHereIn = 65;

        const double Interval = 0.095;       // seconds between two measurements
        const double Range = 25;             // gaps up to here are followed, so the closing speed is known when the warning starts
        const double Window = 8;             // seconds of gaps in the closing speed: long enough to level out corners and straights
        const double MinWindow = 2;
        const double Step = 0.15;            // this much nearer = still closing
        const double Away = 1;               // this much further than the nearest = the approach is over
        const double Near = 2;               // right behind: wait longer before it counts as "not closing" (a slow corner), and what counts as "right behind it"
        const double PatienceNear = 30, Patience = 15;
        const double PassTime = 2, PassLongest = 10, Past = -0.3;   // stay this long, and until it is this far ahead
        const double Jump = 2;
        const double FasterBy = 0.99;        // lap time compared with the player's class: classes that are as fast aren't "faster"

        sealed class Tracker
        {
            const int Size = 48;
            readonly double[] time = new double[Size], gap = new double[Size];
            int count, next;
            public double At = double.MinValue;     // time of the last measurement that counted
            public double Gap, Nearest, NearerAt, PassedAt = double.NaN;
            public bool Ahead;
            double rate = double.NaN, lastSample;

            public int ClassId;
            public bool Lapping;
            public double LapSince = double.NaN;
            public bool FollowsFaster, FollowsAny;
            public double Shown = double.NaN;
            public int HereIn = -1;

            void Start(double t, double g)
            {
                count = next = 0;
                At = t; Gap = Nearest = g;
                NearerAt = double.MinValue;
                PassedAt = rate = double.NaN;
                Ahead = g <= 0;
                HereIn = -1;
                Shown = double.NaN;
                Sample(t, g);
            }

            void Sample(double t, double g)
            {
                time[next] = t; gap[next] = g;
                next = (next + 1) % Size;
                if (count < Size) count++;
                lastSample = t;
            }

            public void Update(double t, double g)
            {
                double dt = t - At;
                if (dt < 0 || dt > 1) { Start(t, g); return; }
                double off = g - (Gap - (double.IsNaN(rate) ? 0 : rate) * dt);
                // a jump: wait half a second, a single wrong frame at the line isn't one
                if (Math.Abs(off) > Jump) { if (dt >= 0.5) Start(t, g); return; }
                if (Math.Abs(off) > 0.05 + 1.3 * dt)
                {
                    // more than cars can gain or lose (a standing car: 1 s per second): the measuring stepped, not the cars
                    for (int i = 0; i < count; i++) gap[i] += off;
                    Nearest += off;
                }
                double before = Gap;
                At = t; Gap = g;
                if (t - lastSample >= Window / (Size - 8)) { Sample(t, g); rate = Slope(t); }

                if (Ahead)
                {
                    // in front of the player: nothing to warn for until it is behind again
                    if (g >= -Past) { Ahead = false; Nearest = g; NearerAt = double.MinValue; }
                    return;
                }
                if (g <= 0 && before > 0 && double.IsNaN(PassedAt)) PassedAt = Coming ? t : double.MinValue;
                if (g >= -Past) PassedAt = double.NaN;
                if (!double.IsNaN(PassedAt) && !Passing) { PassedAt = double.NaN; Ahead = true; return; }
                if (g < Nearest - Step) { Nearest = g; NearerAt = t; }
                else if (g > Nearest + Away) { Nearest = g; NearerAt = double.MinValue; }
            }

            public bool Passing { get { double since = At - PassedAt; return since < PassLongest && (since < PassTime || Gap > Past); } }
            public bool Coming { get { return Passing || !Ahead && At - NearerAt < (Gap <= Near ? PatienceNear : Patience); } }

            /// <summary>Seconds the car gains per second: least squares over the window. NaN = not measured long enough.</summary>
            double Slope(double t)
            {
                double st = 0, sg = 0, stt = 0, stg = 0, oldest = t;
                int n = 0;
                for (int i = 0; i < count; i++)
                {
                    double x = time[i] - t;
                    if (x < -Window) continue;
                    st += x; sg += gap[i]; stt += x * x; stg += x * gap[i];
                    if (time[i] < oldest) oldest = time[i];
                    n++;
                }
                double d = n * stt - st * st;
                return t - oldest < MinWindow || d <= 0 ? double.NaN : -(n * stg - st * sg) / d;
            }

            /// <summary>The values to show: they only change when the real one is clearly another, so they don't flicker between two.</summary>
            public void Round()
            {
                double g = Math.Max(0, Gap);
                if (double.IsNaN(Shown) || Math.Abs(g - Shown) > 0.07) Shown = Math.Round(g, 1);
                if (double.IsNaN(rate) || rate < 0.005) { HereIn = -1; return; }
                double eta = Math.Min(LongestHereIn, g / rate);
                int step = eta > 20 ? 5 : 1;
                if (HereIn < 0 || Math.Abs(eta - HereIn) > 0.7 * step) HereIn = (int)Math.Round(eta / step) * step;
            }
        }

        readonly Tracker[] trackers = new Tracker[TelemetryState.MaxCars];
        double lastTime = double.MinValue, playerLap;

        public override void Reset() { Forget(); playerLap = 0; }

        void Forget() { Array.Clear(trackers, 0, trackers.Length); }

        static double IRacingLap(DriverEntry d) { return d != null && d.CarClassEstLapTime > 10 ? d.CarClassEstLapTime : 0; }

        /// <summary>
        /// Measures the gaps, the same way as CarInfo.RelativeTime. Here and not in Build: this also runs for every frame
        /// of the demo's fast-forward.
        /// </summary>
        public override void Track(TelemetryState s, SessionInfo session)
        {
            double t = s.SessionTime, dt = t - lastTime;
            if (dt >= 0 && dt < Interval) return;
            if (dt < 0) Forget();   // a replay that went back
            lastTime = t;
            int me = s.PlayerCarIdx >= 0 ? s.PlayerCarIdx : session.DriverCarIdx;
            DriverEntry player;
            if (me < 0 || me >= trackers.Length || !session.Drivers.TryGetValue(me, out player)) { Forget(); return; }
            // in the pits the player isn't in anyone's way, and the closing speed there says nothing about the one on track
            if (!OnTrack(s, me)) { Forget(); return; }
            double myLap = IRacingLap(player), lap = playerLap > 0 ? playerLap : myLap;
            if (lap <= 0) return;

            bool est = false;
            for (int i = 0; i < trackers.Length && !est; i++) est = i != me && s.CarIdxEstTime[i] > 0 && s.CarIdxTrackSurface[i] != (int)TrackSurface.NotInWorld;
            for (int i = 0; i < trackers.Length; i++)
            {
                DriverEntry d;
                if (i == me || !session.Drivers.TryGetValue(i, out d)) continue;
                if (!OnTrack(s, i)) { trackers[i] = null; continue; }   // starts over after the pits
                double itsLap = IRacingLap(d), ahead;
                if (est && itsLap > 0 && myLap > 0) ahead = s.CarIdxEstTime[i] * (lap / itsLap) - s.CarIdxEstTime[me] * (lap / myLap);
                else ahead = (s.CarIdxLapDistPct[i] - s.CarIdxLapDistPct[me]) * lap;
                ahead -= Math.Round(ahead / lap) * lap;
                var tr = trackers[i];
                if (-ahead > Range || -ahead < -3) { trackers[i] = null; continue; }
                if (tr == null || tr.ClassId != d.CarClassId) tr = trackers[i] = new Tracker { ClassId = d.CarClassId };
                tr.Update(t, -ahead);
            }
        }

        static bool OnTrack(TelemetryState s, int i)
        {
            int surface = s.CarIdxTrackSurface[i];
            return surface != (int)TrackSurface.NotInWorld && surface != (int)TrackSurface.InPitStall && !s.CarIdxOnPitRoad[i] && s.CarIdxLapDistPct[i] >= 0;
        }

        public override void Build(RaceSnapshot snap, TelemetryState s, SessionInfo session)
        {
            var p = snap.Player;
            if (p == null || snap.PlayerClass == null) return;
            playerLap = snap.PlayerClass.EstLapTime;
            // the grid and the pace lap: everybody is close together and nobody is racing yet
            if (snap.IsRace && snap.State < SessionState.Racing) return;

            List<FasterCar> list = null;
            foreach (var c in snap.Relative)
            {
                var tr = trackers[c.CarIdx];
                if (tr == null || c.IsPlayer) continue;
                bool own = c.ClassId == p.ClassId;
                if (own)
                {
                    // the lap counters of two cars at the line don't change in the same frame: only when it lasts
                    if (c.RelativeLap >= 1 == tr.Lapping) tr.LapSince = double.NaN;
                    else if (double.IsNaN(tr.LapSince)) tr.LapSince = snap.SessionTime;
                    else if (snap.SessionTime - tr.LapSince >= 1) { tr.Lapping = !tr.Lapping; tr.LapSince = double.NaN; }
                    if (!tr.Lapping) continue;
                }
                else if (!Faster(c, p, snap)) continue;
                if (tr.Gap <= 0 && !tr.Passing) continue;
                tr.Round();
                if (list == null) list = new List<FasterCar>();
                list.Add(new FasterCar
                {
                    CarIdx = c.CarIdx, ClassId = c.ClassId, ClassName = c.ClassName, ClassColor = c.ClassColor, OwnClass = own,
                    ClassRank = snap.Classes.FindIndex(k => k.ClassId == c.ClassId) + 1,
                    Gap = tr.Shown, Nearest = tr.Nearest, Coming = tr.Coming, Passing = tr.Passing, HereIn = tr.HereIn,
                });
            }
            if (list == null) return;
            list.Sort((a, b) => trackers[a.CarIdx].Gap.CompareTo(trackers[b.CarIdx].Gap));
            double lastAny = double.MinValue, lastFaster = double.MinValue;
            foreach (var c in list)
            {
                var tr = trackers[c.CarIdx];
                c.FollowsAny = tr.FollowsAny = tr.Gap - lastAny < (tr.FollowsAny ? Near + 0.5 : Near);
                lastAny = tr.Gap;
                if (c.OwnClass) continue;
                c.FollowsFaster = tr.FollowsFaster = tr.Gap - lastFaster < (tr.FollowsFaster ? Near + 0.5 : Near);
                lastFaster = tr.Gap;
            }
            snap.FasterClass = new FasterClassInfo { Cars = list };
        }

        /// <summary>
        /// By iRacing's lap time of the class: the median of the last laps (ClassStandings) goes up in a small class when a
        /// car stops. Replays don't have it (1.0), then by the laps.
        /// </summary>
        static bool Faster(CarInfo c, CarInfo player, RaceSnapshot snap)
        {
            double its = IRacingLap(c.Driver), mine = IRacingLap(player.Driver);
            if (its <= 0 || mine <= 0)
            {
                var k = snap.Classes.Find(x => x.ClassId == c.ClassId);
                its = k != null ? k.EstLapTime : 0;
                mine = snap.PlayerClass.EstLapTime;
            }
            return its > 0 && its < mine * FasterBy;
        }

        /// <summary>One class has no faster class: there a car that is a lap ahead comes from behind, passes and starts over.</summary>
        public override void Demo(TelemetryState s, SessionInfo session, bool events)
        {
            const int Leader = 2;   // the car the demo keeps a lap ahead, just in front of the player
            const double From = 9, Closing = 0.15, Period = 70;   // + 63 below: 4 s behind when the fast-forward ends (600 s)
            var current = session.Session(s.SessionNum);
            if (!events || session.NumCarClasses != 1 || current == null || !current.IsRace || s.LapCompleted < 1) return;
            double lap = session.Drivers[Leader].CarClassEstLapTime, gap = From - Closing * ((s.SessionTime + 63) % Period);
            double at = s.LapCompleted + s.LapDistPct + 1 - gap / lap;
            s.CarIdxLapCompleted[Leader] = (int)Math.Floor(at);
            s.CarIdxLap[Leader] = s.CarIdxLapCompleted[Leader] + 1;
            s.CarIdxLapDistPct[Leader] = (float)(at - Math.Floor(at));
            s.CarIdxEstTime[Leader] = (float)(s.CarIdxLapDistPct[Leader] * lap);
        }
    }
}
