using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>
    /// The shape of a track, driven by the player: points in metres (X = east, Y = north) at even distances around the lap,
    /// the first at the start/finish line. Never changed after it is made. Also the file format of the store.
    /// </summary>
    public sealed class TrackShape
    {
        public const int CurrentVersion = 1;
        public int Version;
        public string Track;
        public double LengthKm;
        /// <summary>How far the driven lap was from closing before it was corrected, as a part of the lap: small = a good lap.</summary>
        public double Error;
        public float[] X, Y;

        public (float X, float Y) At(double pct)
        {
            pct -= Math.Floor(pct);
            double at = pct * X.Length;
            int i = Math.Min(X.Length - 1, (int)at), j = (i + 1) % X.Length;
            float part = (float)(at - i);
            return (X[i] + (X[j] - X[i]) * part, Y[i] + (Y[j] - Y[i]) * part);
        }

        /// <summary>A file can be damaged, or of a track that got another layout since.</summary>
        internal bool Fits(string track, double lengthKm)
        {
            return Version == CurrentVersion && Track == track && X != null && Y != null && X.Length == Y.Length && X.Length >= 100
                && (lengthKm <= 0 || LengthKm <= 0 || Math.Abs(LengthKm - lengthKm) <= 0.01 * lengthKm)
                && X.All(float.IsFinite) && Y.All(float.IsFinite) && X.Max() - X.Min() + Y.Max() - Y.Min() > 1;
        }
    }

    /// <summary>Result of <see cref="TrackMapModule"/>: the shape of the track, from an own lap.</summary>
    public sealed class TrackMapInfo
    {
        public static readonly TrackMapInfo Empty = new TrackMapInfo();
        /// <summary>Null until the player has driven one clean lap on this track (in any session).</summary>
        public TrackShape Shape;
    }

    /// <summary>
    /// iRacing gives no map and no position in the world, but it does give the heading and the distance along the lap:
    /// every bit of distance is a small step in the direction the car moves. After a lap the end lies a little next to the
    /// start (another line through the corners, height differences); that difference is spread over the whole lap.
    /// Only a clean lap counts: from line to line on the track, without the pits, an off, a spin, a stop or a reset.
    /// </summary>
    public sealed class TrackMapModule : EngineModule
    {
        /// <summary>A lap that closes this well is kept for good; a worse one is replaced when a better one comes.</summary>
        const double GoodError = 0.01;
        /// <summary>A lap that is further off than this says nothing about the shape.</summary>
        const double MaxError = 0.06;
        const double MaxPause = 0.5, MaxStep = 0.02, MinSpeed = 5, MaxDrift = 0.35;
        /// <summary>The car points the same way each time it crosses the line; more than this apart = a frame of heading was wrong somewhere.</summary>
        const double MaxTurnLeft = 0.35;

        string track;
        double lengthKm;
        TrackMapInfo info = TrackMapInfo.Empty;

        // the frame before this one
        bool have;
        double lastPct, lastTime, lastWay, lastYaw;

        // the lap being driven
        bool recording;
        bool recordedLeft;
        double x, y, startWay;
        double[] px = new double[0], py = new double[0];

        /// <summary>
        /// Steering to the left (which is certainly +) while the heading grows: then the heading counts to the left. A heading
        /// counted the wrong way would give a mirrored map, so this is measured instead of trusted.
        /// </summary>
        double leftGrows;
        bool HeadingLeft { get { return leftGrows > 0.5; } }   // about one slow corner

        /// <summary>Another session: the lap being driven is broken off, the shape of the track stays.</summary>
        public override void Reset() { Stop(); }

        void Stop() { have = recording = false; }

        public override void Track(TelemetryState s, SessionInfo session)
        {
            SetTrack(session);
            // a good map doesn't get better: nothing to do any more on this track
            if (info.Shape != null && info.Shape.Error <= GoodError) return;
            var c = s.Car;
            double pct = s.LapDistPct, time = s.SessionTime;
            if (c == null || !s.IsOnTrack || s.IsReplayPlaying || !(pct >= 0 && pct <= 1)) { Stop(); return; }
            if (have && time == lastTime) return;   // the sim is paused

            double drift = Math.Atan2(c.VelocityY, Math.Max(0.1, c.VelocityX));
            bool clean = c.Surface == TrackSurface.OnTrack && !c.OnPitRoad && !s.OnPitRoad && c.VelocityX > MinSpeed && Math.Abs(drift) < MaxDrift;
            double step = pct - lastPct;
            bool line = step < -0.5;
            if (line) step += 1;
            bool follows = have && time > lastTime && time - lastTime < MaxPause && step < MaxStep;
            // the place on the lap can shake a little: wait until it goes on (really driving backwards ends up below this)
            if (follows && step <= 0 && step > -1e-4) { lastTime = time; return; }
            follows &= step > 0;

            if (follows && clean)
            {
                double turned = Turn(lastYaw, c.YawNorth);
                if (Math.Abs(turned) < 0.2) leftGrows += turned * c.Steering;
            }
            // the direction the car moves in, clockwise from north: the drift angle is to the left
            double way = (HeadingLeft ? -c.YawNorth : c.YawNorth) - drift;
            if (!follows || !clean || recording && recordedLeft != HeadingLeft) recording = false;
            double from = lastPct;
            if (follows && line)
            {
                double part = (1 - lastPct) / step, middle = lastWay + Turn(lastWay, way) * part;
                if (recording)
                {
                    Advance(from, 1, lastWay + Turn(lastWay, middle) / 2);
                    Finish(middle);
                }
                recording = clean;
                if (recording) Begin(middle);
                from = 0;
                lastWay = middle;
            }
            if (recording) Advance(from, pct, lastWay + Turn(lastWay, way) / 2);

            have = true;
            lastPct = pct; lastTime = time; lastWay = way; lastYaw = c.YawNorth;
        }

        public override void Build(RaceSnapshot snap, TelemetryState s, SessionInfo session) { snap.TrackMap = info; }

        void SetTrack(SessionInfo session)
        {
            if (session.TrackName == track && session.TrackLengthKm == lengthKm) return;
            track = session.TrackName;
            lengthKm = session.TrackLengthKm;
            Stop();
            leftGrows = 0;
            // a point every 10 m, enough for a hairpin
            int n = Math.Max(300, Math.Min(2500, (int)(lengthKm * 100)));
            px = new double[n]; py = new double[n];
            var shape = Store != null && !string.IsNullOrEmpty(track) ? Store.Load<TrackShape>(FileName) : null;
            info = shape != null && shape.Fits(track, lengthKm) ? new TrackMapInfo { Shape = shape } : TrackMapInfo.Empty;
        }

        string FileName { get { return "trackmap " + track; } }

        /// <summary>The shortest turn from one direction to another, in radians.</summary>
        static double Turn(double from, double to) { double d = to - from; return d - 2 * Math.PI * Math.Round(d / (2 * Math.PI)); }

        /// <summary>The lap in metres; without a known length only the shape counts.</summary>
        double Metres { get { return lengthKm > 0 ? lengthKm * 1000 : 5000; } }

        void Begin(double way)
        {
            x = y = 0;
            startWay = way;
            recordedLeft = HeadingLeft;
            px[0] = py[0] = 0;
        }

        /// <summary>A straight step from one place on the lap to the next; the points in between are filled in.</summary>
        void Advance(double from, double to, double way)
        {
            double dx = Math.Sin(way) * Metres, dy = Math.Cos(way) * Metres;
            int n = px.Length;
            for (int i = (int)(from * n) + 1; i < n && i <= to * n; i++)
            {
                double d = (double)i / n - from;
                px[i] = x + dx * d; py[i] = y + dy * d;
            }
            x += dx * (to - from); y += dy * (to - from);
        }

        void Finish(double way)
        {
            double error = Math.Sqrt(x * x + y * y) / Metres;
            if (error > MaxError || Math.Abs(Turn(startWay, way)) > MaxTurnLeft) return;
            if (info.Shape != null && info.Shape.Error <= error) return;
            int n = px.Length;
            var shape = new TrackShape { Version = TrackShape.CurrentVersion, Track = track, LengthKm = lengthKm, Error = error, X = new float[n], Y = new float[n] };
            for (int i = 0; i < n; i++)
            {
                double part = (double)i / n;
                shape.X[i] = (float)Math.Round(px[i] - x * part, 1);
                shape.Y[i] = (float)Math.Round(py[i] - y * part, 1);
            }
            info = new TrackMapInfo { Shape = shape };
            if (Store != null && !string.IsNullOrEmpty(track)) Store.Save(FileName, shape);
        }
    }
}
