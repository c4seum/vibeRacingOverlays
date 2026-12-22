namespace vibeRacingOverlays.Data.Engine
{
    /// <summary>
    /// How far the race still goes, in laps (fractional). iRacing rules:
    /// - lap race: over when the overall leader completes the scheduled laps;
    /// - timed race: when the time runs out the overall leader finishes the lap he is on, then the checkered flag;
    /// - both limits set: whichever comes first;
    /// - every other car (any class, lapped or not) finishes the next time it crosses the line after that.
    /// Progress = laps completed + fraction of the current lap (negative before the start line: that part, the pace
    /// lap, is driven before the race clock runs, so it counts as distance but not as race time).
    /// </summary>
    public static class RaceDistance
    {
        /// <summary>Laps the overall leader still has to drive, -1 = unknown.</summary>
        /// <param name="totalLaps">scheduled laps, 0 or less = no lap limit</param>
        /// <param name="timed">the session has a time limit</param>
        /// <param name="timeRemain">session time left (s); 0 or less = the time has run out</param>
        public static double LeaderLapsToGo(int totalLaps, bool timed, double timeRemain, double leaderProgress, double leaderLap)
        {
            double best = double.MaxValue;
            if (totalLaps > 0) best = Math.Max(0, totalLaps - leaderProgress);
            if (timed && leaderLap > 0)
            {
                double remain = Math.Max(0, timeRemain);
                // the first line crossing after the time has run out
                double byTime = Math.Ceiling(Math.Max(0, leaderProgress) + remain / leaderLap) - leaderProgress;
                best = Math.Min(best, Math.Max(0, byTime));
            }
            return best == double.MaxValue ? -1 : best;
        }

        /// <summary>Laps a car still has to drive when the leader has leaderToGo laps left: until its first line crossing after the leader finishes.</summary>
        public static double CarLapsToGo(double leaderToGo, double leaderProgress, double leaderLap, double progress, double lap)
        {
            if (leaderToGo < 0 || lap <= 0) return -1;
            double timeLeft = (leaderToGo + Math.Min(0, leaderProgress)) * leaderLap;   // without the leader's pace lap
            return Math.Max(0, Math.Ceiling(Math.Max(0, progress) + timeLeft / lap - 1e-6) - progress);
        }

        /// <summary>
        /// Race time left (s). Before the clock starts iRacing's SessionTimeRemain isn't the race time: it counts down
        /// the time to get in the car, then is -1 on the grid, the pace lap and the first second of green. Then the
        /// whole race is still to come. Once the time has run out it is 0 (never -1) until the checkered flag.
        /// </summary>
        public static double RaceTimeRemain(bool started, double timeRemain, double timeLimit)
        {
            return started && timeRemain >= 0 ? timeRemain : timeLimit;
        }
    }
}
