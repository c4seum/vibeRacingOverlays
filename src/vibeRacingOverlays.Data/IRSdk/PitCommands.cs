using System.Runtime.InteropServices;

namespace vibeRacingOverlays.Data.IRSdk
{
    /// <summary>
    /// The only thing this app can change in iRacing: the fuel amount of the pit menu. An interface so tests use a fake;
    /// keep it this small on purpose (no tires, no chat, no camera).
    /// </summary>
    public interface IPitFuelSender
    {
        /// <summary>Asks iRacing to add this many whole litres at the next stop (also ticks its fuel box). False = the message couldn't be sent.</summary>
        bool SetFuel(int litres);
    }

    /// <summary>
    /// The SDK's remote control message (irsdk_defines.h: irsdk_BroadcastPitCommand = 9, irsdk_PitCommand_Fuel = 2, litres
    /// as a 16 bit number). iRacing only listens while the player is in the car and never answers: PitFuelRequest checks
    /// the telemetry afterwards.
    /// </summary>
    public sealed class IRacingPitFuelSender : IPitFuelSender
    {
        const string MessageName = "IRSDK_BROADCASTMSG";
        const int BroadcastPitCommand = 9, PitCommandFuel = 2;
        static readonly IntPtr Broadcast = new IntPtr(0xFFFF);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "RegisterWindowMessageW")] static extern uint RegisterWindowMessage(string name);
        [DllImport("user32.dll", EntryPoint = "SendNotifyMessageW")] static extern bool SendNotifyMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

        uint message;

        /// <summary>The two message parameters: low word = pit command, high word = fuel; and the litres.</summary>
        public static void Pack(int litres, out int wParam, out int lParam)
        {
            wParam = BroadcastPitCommand | PitCommandFuel << 16;
            lParam = litres & 0xFFFF;
        }

        public bool SetFuel(int litres)
        {
            // 0 isn't "no fuel": iRacing then refuels with the amount that was already in the menu
            if (litres <= 0 || litres > short.MaxValue) return false;
            if (message == 0) message = RegisterWindowMessage(MessageName);
            if (message == 0) return false;
            int w, l;
            Pack(litres, out w, out l);
            return SendNotifyMessage(Broadcast, message, new IntPtr(w), new IntPtr(l));
        }
    }
}
