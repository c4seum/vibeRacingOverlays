using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.Data.Engine.Modules
{
    /// <summary>How a value changed over the last minutes.</summary>
    public readonly struct WeatherTrend
    {
        /// <summary>False: not measured long enough yet; Change means nothing then.</summary>
        public readonly bool Known;
        /// <summary>Now minus a few minutes ago; exactly 0 = about the same (inside the dead zone).</summary>
        public readonly float Change;
        public WeatherTrend(float change) { Known = true; Change = change; }
    }

    /// <summary>Result of <see cref="WeatherModule"/>: trends of the weather and the wind on the car. Null = iRacing doesn't give it.</summary>
    public sealed class WeatherInfo
    {
        public static readonly WeatherInfo Empty = new WeatherInfo();

        /// <summary>°C.</summary>
        public float? TrackTemp, AirTemp;
        /// <summary>0..1.</summary>
        public float? Precipitation, Humidity;
        public TrackWetness Wetness;
        /// <summary>In the unit of the value; wetness in levels.</summary>
        public WeatherTrend TrackTempTrend, AirTempTrend, PrecipitationTrend, HumidityTrend, WetnessTrend;

        /// <summary>m/s.</summary>
        public float? WindSpeed;
        /// <summary>Too little wind to have a direction.</summary>
        public bool Calm;
        /// <summary>
        /// Where the wind comes from in steps of 45 degrees, clockwise; -1 = unknown. On the car: 0 = from the front, 2 = from
        /// the right, 4 = from behind (unknown while you aren't in the car). Compass: 0 = north, 2 = east.
        /// </summary>
        public int WindOnCar = -1, WindCompass = -1;
    }

    public sealed class WeatherModule : EngineModule
    {
        /// <summary>
        /// Temperatures and humidity change slowly. Rain and the water on the track don't: over ten minutes a shower that is
        /// already easing off would still count as getting worse.
        /// </summary>
        public const double SlowWindow = 600, FastWindow = 300;
        const double SampleEvery = 5;
        const int Capacity = 200;   // 1.5 x the longest window

        const float CalmBelow = 0.5f, WindStep = 0.3f;   // m/s
        const double Sector = Math.PI / 4, SectorHold = 7 * Math.PI / 180;

        /// <summary>One value over time, and its trend.</summary>
        sealed class History
        {
            public readonly float[] Values = new float[Capacity];   // NaN = unknown
            readonly double window;
            readonly float on, off;
            int sign;
            public WeatherTrend Trend;

            /// <param name="on">The dead zone: a smaller change is "about the same"; once shown it stays until <paramref name="off"/>.</param>
            public History(double window, float on, float off) { this.window = window; this.on = on; this.off = off; }

            public void Clear() { sign = 0; Trend = default; }

            public void Update(double[] times, int newest, int count)
            {
                double now = times[newest];
                // the sample closest to a window ago; after a hole in the data (or at the start) it may be off by half a window
                int best = -1;
                double off1 = window * 0.5;
                for (int k = 1; k < count; k++)
                {
                    int i = (newest - k + Capacity) % Capacity;
                    double miss = Math.Abs(now - times[i] - window);
                    if (miss > off1 || float.IsNaN(Values[i])) continue;
                    best = i; off1 = miss;
                }
                if (best < 0 || float.IsNaN(Values[newest])) { Clear(); return; }
                float d = Values[newest] - Values[best], size = Math.Abs(d);
                int s = Math.Sign(d);
                if (size < (s == sign ? off : on)) s = 0;
                sign = s;
                Trend = new WeatherTrend(s == 0 ? 0 : d);
            }
        }

        readonly double[] times = new double[Capacity];
        int newest = -1, count;
        readonly History track = new History(SlowWindow, 0.3f, 0.2f), air = new History(SlowWindow, 0.3f, 0.2f), humidity = new History(SlowWindow, 0.02f, 0.012f),
            rain = new History(FastWindow, 0.03f, 0.018f), wetness = new History(FastWindow, 0.9f, 0.9f);

        float windSpeed;
        int onCar = -1, compass = -1;

        public override void Reset()
        {
            newest = -1; count = 0;
            track.Clear(); air.Clear(); humidity.Clear(); rain.Clear(); wetness.Clear();
            windSpeed = 0; onCar = compass = -1;
        }

        // a value iRacing doesn't give is read as exactly 0: no real weather has that for temperatures and humidity
        static float? Real(float v) { return float.IsFinite(v) && v != 0 ? v : null; }
        // rain came to iRacing together with the wetness of the track: without that, 0 means "not known" instead of "no rain"
        static float? Rain(PlayerCarState c) { return float.IsFinite(c.Precipitation) && (c.Precipitation > 0 || c.Wetness != TrackWetness.Unknown) ? Math.Clamp(c.Precipitation, 0, 1) : null; }

        public override void Track(TelemetryState s, SessionInfo session)
        {
            double t = s.SessionTime;
            if (count > 0)
            {
                if (t < times[newest]) Reset();   // back in time (a replay)
                else if (t - times[newest] < SampleEvery) return;
            }
            newest = (newest + 1) % Capacity;
            if (count < Capacity) count++;
            times[newest] = t;
            track.Values[newest] = Real(s.TrackTemp) ?? float.NaN;
            air.Values[newest] = Real(s.AirTemp) ?? float.NaN;
            humidity.Values[newest] = Real(s.Humidity) ?? float.NaN;
            rain.Values[newest] = Rain(s.Car) ?? float.NaN;
            wetness.Values[newest] = s.Car.Wetness == TrackWetness.Unknown ? float.NaN : (int)s.Car.Wetness;
            track.Update(times, newest, count);
            air.Update(times, newest, count);
            humidity.Update(times, newest, count);
            rain.Update(times, newest, count);
            wetness.Update(times, newest, count);
        }

        public override void Build(RaceSnapshot snap, TelemetryState s, SessionInfo session)
        {
            var c = s.Car;
            var w = new WeatherInfo
            {
                TrackTemp = Real(s.TrackTemp), AirTemp = Real(s.AirTemp), Humidity = Real(s.Humidity), Precipitation = Rain(c), Wetness = c.Wetness,
                TrackTempTrend = track.Trend, AirTempTrend = air.Trend, HumidityTrend = humidity.Trend, PrecipitationTrend = rain.Trend, WetnessTrend = wetness.Trend,
            };
            // without an air temperature there is no weather at all, and 0 isn't "no wind" then
            if (w.AirTemp != null && float.IsFinite(c.WindSpeed) && float.IsFinite(c.WindDir))
            {
                if (Math.Abs(c.WindSpeed - windSpeed) >= WindStep) windSpeed = Math.Max(0, c.WindSpeed);
                w.WindSpeed = windSpeed;
                w.Calm = windSpeed < CalmBelow;
                compass = Nearest(c.WindDir, compass);
                onCar = s.IsOnTrack && float.IsFinite(c.YawNorth) ? Nearest(c.WindDir - (double)c.YawNorth, onCar) : -1;
                if (!w.Calm) { w.WindCompass = compass; w.WindOnCar = onCar; }
            }
            snap.Weather = w;
        }

        /// <summary>The nearest of 8 directions; the one of before stays until the angle is clearly past the edge, so the arrow doesn't flicker.</summary>
        static int Nearest(double angle, int before)
        {
            if (before >= 0 && Math.Abs(Math.IEEERemainder(angle - before * Sector, 2 * Math.PI)) < Sector / 2 + SectorHold) return before;
            return ((int)Math.Round(angle / Sector) % 8 + 8) % 8;
        }

        // with events: a shower from 7 to 25 minutes, the track gets wet a bit later and dries more slowly
        static readonly (double T, float V)[] DemoRain = { (420, 0), (780, 0.45f), (1200, 0.45f), (1500, 0) };
        static readonly (double T, float V)[] DemoCooling = { (420, 0), (900, 1), (1500, 1), (2600, 0.3f) };
        static readonly (double T, float V)[] DemoWetness = { (420, 1), (1100, 6), (1450, 6), (2350, 1) };

        static float At((double T, float V)[] line, double t)
        {
            if (t <= line[0].T) return line[0].V;
            for (int i = 1; i < line.Length; i++)
                if (t < line[i].T) return line[i - 1].V + (line[i].V - line[i - 1].V) * (float)((t - line[i - 1].T) / (line[i].T - line[i - 1].T));
            return line[line.Length - 1].V;
        }

        public override void Demo(TelemetryState s, SessionInfo session, bool events)
        {
            if (!events) return;
            double t = s.SessionTime;
            float cooler = At(DemoCooling, t);
            s.TrackTemp -= 7.5f * cooler;
            s.AirTemp -= 2.6f * cooler;
            s.Humidity += 0.33f * cooler;
            s.Car.Precipitation = At(DemoRain, t);
            s.Car.Wetness = (TrackWetness)(int)Math.Round(At(DemoWetness, t));
        }
    }
}
