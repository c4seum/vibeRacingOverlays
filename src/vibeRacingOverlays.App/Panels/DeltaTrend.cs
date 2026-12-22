using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.App.Panels
{
    /// <summary>
    /// Winning or losing time right now, from iRacing's rate of change of the delta. The rate is evened out and has a dead
    /// zone that is wider going in than coming out, so the arrow doesn't flicker on a straight or around zero.
    /// </summary>
    public sealed class DeltaTrend
    {
        /// <summary>Seconds per second: the arrow comes on above On and goes off below Off (0.02 = a tenth in 5 seconds).</summary>
        public const double On = 0.02, Off = 0.01;
        /// <summary>Seconds the rate is evened out over.</summary>
        const double Smooth = 0.4;

        object source;
        double time, rate;
        bool started;
        int trend;

        /// <summary>+1 = losing time, -1 = winning time, 0 = about the same (or no valid delta).</summary>
        /// <param name="of">What the delta is measured against: another reference starts over.</param>
        public int Next(object of, LapDelta d, double sessionTime)
        {
            if (!d.Valid || !float.IsFinite(d.Rate)) { started = false; return trend = 0; }
            double dt = sessionTime - time;
            // the first value, another reference or session, or a pause (widget hidden): what was before says nothing about now
            if (!started || !Equals(of, source) || dt < 0 || dt > 2) { rate = d.Rate; trend = 0; }
            else rate += (d.Rate - rate) * (1 - Math.Exp(-dt / Smooth));
            started = true;
            source = of;
            time = sessionTime;

            int side = Math.Sign(rate);
            double size = Math.Abs(rate);
            if (size >= On) trend = side;
            else if (size < Off || side != trend) trend = 0;
            return trend;
        }
    }
}
