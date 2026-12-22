using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Core
{
    // saved by name in the settings file
    public enum RuleSession { Any, Practice, Qualifying, Race }
    public enum RuleCar { Any, InCar, OutOfCar }

    /// <summary>"In this situation, use this layout" (Layout menu > Switch automatically).</summary>
    public sealed class LayoutRule
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N").Substring(0, 8);
        public RuleSession Session { get; set; } = RuleSession.Any;
        public RuleCar Car { get; set; } = RuleCar.Any;
        /// <summary>Number of screens connected to this PC; 0 = any.</summary>
        public int Screens { get; set; }
        public string LayoutId { get; set; }
    }

    /// <summary>What the rules look at. Without iRacing (also with the demo race) the session is Any and InCar null: not known.</summary>
    public sealed class LayoutSituation
    {
        public readonly RuleSession Session;
        public readonly bool? InCar;
        public readonly int Screens;

        public LayoutSituation(RuleSession session, bool? inCar, int screens)
        {
            Session = session;
            InCar = inCar;
            Screens = screens;
        }

        public bool Same(LayoutSituation o)
        {
            return o != null && o.Session == Session && o.InCar == InCar && o.Screens == Screens;
        }

        public override string ToString()
        {
            string screens = LayoutRules.ScreensText(Screens);
            return Session == RuleSession.Any ? "iRacing isn't running  ·  " + screens
                : Session + "  ·  " + (InCar == true ? "in the car" : "out of the car") + "  ·  " + screens;
        }
    }

    /// <summary>The rules themselves, without any state.</summary>
    public static class LayoutRules
    {
        public static string ScreensText(int n) { return n == 1 ? "1 screen" : n + " screens"; }

        /// <summary>iRacing's session types: Practice, Open / Lone Qualify, Race, and Warmup / Offline Testing (count as practice).</summary>
        public static RuleSession SessionOf(string type)
        {
            if (string.IsNullOrWhiteSpace(type)) return RuleSession.Any;
            if (type.IndexOf("Race", StringComparison.OrdinalIgnoreCase) >= 0) return RuleSession.Race;
            if (type.IndexOf("Qual", StringComparison.OrdinalIgnoreCase) >= 0) return RuleSession.Qualifying;
            return RuleSession.Practice;
        }

        public static bool Fits(LayoutRule r, LayoutSituation s)
        {
            return (r.Session == RuleSession.Any || r.Session == s.Session)
                && (r.Car == RuleCar.Any || s.InCar == (r.Car == RuleCar.InCar))
                && (r.Screens == 0 || r.Screens == s.Screens);
        }

        /// <summary>The first rule that fits, null = none. A rule whose layout was deleted doesn't count.</summary>
        public static LayoutRule Match(IEnumerable<LayoutRule> rules, LayoutSituation s, Func<string, bool> layoutExists)
        {
            if (rules == null || s == null) return null;
            return rules.FirstOrDefault(r => r.LayoutId != null && Fits(r, s) && layoutExists(r.LayoutId));
        }

        /// <summary>The conditions in words, e.g. "Race, in the car".</summary>
        public static string Describe(LayoutRule r)
        {
            var parts = new List<string>();
            if (r.Session != RuleSession.Any) parts.Add(r.Session.ToString());
            if (r.Car != RuleCar.Any) parts.Add(r.Car == RuleCar.InCar ? "in the car" : "out of the car");
            if (r.Screens > 0) parts.Add(ScreensText(r.Screens));
            return parts.Count == 0 ? "always" : string.Join(", ", parts);
        }
    }

    /// <summary>
    /// Decides when to switch. It only does so when another rule starts to fit, so a layout chosen by hand stays until
    /// then. A new situation has to last a moment first, and while iRacing is away (it closes and opens the sim between
    /// the sessions of an event) the last known one stays, so nothing switches back and forth.
    /// </summary>
    public sealed class LayoutSwitcher
    {
        public static readonly TimeSpan Settle = TimeSpan.FromSeconds(2);
        /// <summary>Screens that wake up report one by one.</summary>
        public static readonly TimeSpan SettleScreens = TimeSpan.FromSeconds(5);
        /// <summary>The first moments after iRacing connects, its session and car state aren't reliable yet.</summary>
        public static readonly TimeSpan AfterConnect = TimeSpan.FromSeconds(3);
        /// <summary>How long iRacing may be away before its last session no longer counts.</summary>
        public static readonly TimeSpan KeepAfterDisconnect = TimeSpan.FromMinutes(2);

        LayoutSituation candidate, lastLive;
        DateTime candidateSince, lastLiveAt;
        DateTime? connectedSince;
        string applied;   // the rule (and its layout) that was last switched to; null = none fitted

        /// <summary>The situation the rules go by; null in the first seconds.</summary>
        public LayoutSituation Situation { get; private set; }
        /// <summary>The rule that fits now; null = none.</summary>
        public LayoutRule Active { get; private set; }

        /// <summary>Another rule fits, but its layout has to wait for the end of Edit layout.</summary>
        public bool Waiting { get; private set; }

        /// <summary>Switched off: the next start judges the situation from scratch.</summary>
        public void Reset()
        {
            candidate = lastLive = Situation = null;
            connectedSince = null;
            applied = null;
            Active = null;
            Waiting = false;
        }

        /// <summary>Follows the situation (a few times a second).</summary>
        public void Observe(RaceSnapshot snap, int screens, DateTime now)
        {
            var session = snap != null && snap.Connected && snap.Source == "iRacing" ? LayoutRules.SessionOf(snap.SessionType) : RuleSession.Any;
            LayoutSituation seen;
            if (session != RuleSession.Any)
            {
                if (connectedSince == null) connectedSince = now;
                if (now - connectedSince.Value < AfterConnect) return;
                seen = lastLive = new LayoutSituation(session, snap.InCar && snap.Player != null, screens);
                lastLiveAt = now;
            }
            else
            {
                connectedSince = null;
                if (lastLive != null && now - lastLiveAt >= KeepAfterDisconnect) lastLive = null;
                seen = lastLive != null ? new LayoutSituation(lastLive.Session, lastLive.InCar, screens) : new LayoutSituation(RuleSession.Any, null, screens);
            }
            if (!seen.Same(candidate)) { candidate = seen; candidateSince = now; }
            var wait = Situation != null && Situation.Screens != seen.Screens ? SettleScreens : Settle;
            if (now - candidateSince >= wait) Situation = candidate;
        }

        /// <summary>The id of the layout to switch to now, null = leave it as it is.</summary>
        /// <param name="hold">Edit layout is on: the switch waits until it's off.</param>
        public string Decide(IEnumerable<LayoutRule> rules, Func<string, bool> layoutExists, bool hold)
        {
            if (Situation == null) return null;
            Active = LayoutRules.Match(rules, Situation, layoutExists);
            // the layout is part of it: another layout for the rule that fits counts right away
            string key = Active != null ? Active.Id + ">" + Active.LayoutId : null;
            Waiting = hold && key != applied;
            if (hold || key == applied) return null;
            applied = key;
            return Active != null ? Active.LayoutId : null;
        }
    }
}
