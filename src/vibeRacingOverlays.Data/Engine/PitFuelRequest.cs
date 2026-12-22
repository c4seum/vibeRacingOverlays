using vibeRacingOverlays.Data.IRSdk;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.Data.Engine
{
    /// <summary>
    /// Sends the calculated refuel amount to iRacing's pit menu and checks in the telemetry that it really got there.
    /// Everything that must hold before something is sent is in Send; both methods return the text for the driver.
    /// Used on one thread (the UI's).
    /// </summary>
    public sealed class PitFuelRequest
    {
        const int FuelFill = 0x10;       // irsdk_FuelFill in PitSvFlags: the fuel box is ticked
        const double Same = 0.5;         // iRacing may keep the amount in gallons: not exactly the whole litres sent
        const double WaitSeconds = 2;

        readonly IPitFuelSender sender;
        int asked;                       // litres; 0 = nothing to check
        DateTime until;
        bool wasTicked;
        float before;

        public PitFuelRequest(IPitFuelSender sender) { this.sender = sender; }

        /// <summary>A sent amount is waiting to be seen in the pit menu.</summary>
        public bool Waiting { get { return asked > 0; } }

        /// <summary>
        /// Whole litres for a refuel amount: rounded up, at most a full tank. 0 = nothing to add; -1 = unknown (no
        /// average, no race distance or no tank size yet).
        /// </summary>
        public static int Litres(double refuel, double tank)
        {
            if (double.IsNaN(refuel) || double.IsInfinity(refuel) || !(tank >= 1)) return -1;
            if (refuel <= 0) return 0;
            // the small rounding first: 47.0000001 is 47, not 48
            return (int)Math.Min(Math.Ceiling(Math.Round(refuel, 3)), Math.Floor(tank));
        }

        /// <param name="refuel">Litres to add; NaN = not known yet.</param>
        /// <param name="live">The snapshot is from a connected iRacing (not the demo): only then something is sent.</param>
        public string Send(RaceSnapshot snap, bool live, double refuel, DateTime now)
        {
            if (Waiting) return null;   // the previous press is still being checked
            if (snap == null || !snap.Connected || snap.Fuel == null) return "No data from iRacing";
            if (!snap.InCar || snap.Car == null) return "Not in the car";
            int litres = Litres(refuel, snap.Fuel.MaxFuel);
            if (litres < 0) return "No refuel amount";
            // iRacing has no "set to 0 L" (see IRacingPitFuelSender): the menu stays as it is
            if (litres == 0) return "No refuel needed";
            if (!live) return "Would send " + litres + " L";
            if (Shows(snap, litres)) return "Pit fuel already " + litres + " L";
            before = snap.Car.PitServiceFuel;
            wasTicked = Ticked(snap);
            if (!sender.SetFuel(litres)) return "Pit fuel NOT set";
            asked = litres;
            until = now.AddSeconds(WaitSeconds);
            return "Sending " + litres + " L...";
        }

        /// <summary>Call often while <see cref="Waiting"/>: the outcome, once (null = not known yet).</summary>
        public string Check(RaceSnapshot snap, bool live, DateTime now)
        {
            if (!Waiting) return null;
            // the demo took over or the driver got out: what the menu says now is not an answer to this request
            if (!live || snap == null || !snap.Connected || !snap.InCar || snap.Car == null) return Done("NOT confirmed");
            if (Shows(snap, asked)) return Done("Pit fuel set: " + asked + " L");
            if (now < until) return null;
            // changed, but to something else (a limit of iRacing, or the driver used the menu): say what is in it now
            float menu = snap.Car.PitServiceFuel;
            bool other = Ticked(snap) && (!wasTicked || Math.Abs(menu - before) > 0.05);
            return Done(other ? "Set " + Math.Round(menu) + " L, not " + asked : "Pit fuel NOT set");
        }

        string Done(string text) { asked = 0; return text; }

        static bool Ticked(RaceSnapshot snap) { return (snap.Car.PitServiceFlags & FuelFill) != 0; }

        static bool Shows(RaceSnapshot snap, int litres)
        {
            return Ticked(snap) && Math.Abs(snap.Car.PitServiceFuel - litres) <= Same;
        }
    }
}
