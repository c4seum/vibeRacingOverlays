using vibeRacingOverlays.Data.IRSdk;

namespace vibeRacingOverlays.Data.Telemetry
{
    /// <summary>iRacing's spotter: cars alongside the player (it gives no sideways distance).</summary>
    public enum CarLeftRight { Off = 0, Clear = 1, Left = 2, Right = 3, Both = 4, TwoLeft = 5, TwoRight = 6 }

    public enum TrackWetness { Unknown = 0, Dry = 1, MostlyDry = 2, VeryLightlyWet = 3, LightlyWet = 4, ModeratelyWet = 5, VeryWet = 6, ExtremelyWet = 7 }

    [Flags]
    public enum EngineWarnings
    {
        WaterTemp = 0x1, FuelPressure = 0x2, OilPressure = 0x4, Stalled = 0x8, PitSpeedLimiter = 0x10, RevLimiter = 0x20, OilTemp = 0x40,
        MandatoryRepair = 0x80, OptionalRepair = 0x100,
    }

    /// <summary>One tire as iRacing reports it: temperatures (°C) and tread left (0..1), each left / middle / right. In a race only updated at a stop.</summary>
    public sealed class TireState
    {
        public float[] Temp = new float[3];
        public float[] Wear = new float[3];
        public float ColdPressure;   // kPa
    }

    /// <summary>
    /// What only exists for the player's own car, plus the weather: one 60 Hz frame, never changed after it is made.
    /// Null = this car (or iRacing version) doesn't have the value.
    /// </summary>
    public sealed class PlayerCarState
    {
        public double SessionTime;
        /// <summary>Pedals 0..1. Clutch: 1 = pedal pressed (iRacing itself has 1 = engaged).</summary>
        public float Throttle, Brake, Clutch;
        /// <summary>Radians, + = left; Max is the wheel's lock.</summary>
        public float Steering, SteeringMax;
        /// <summary>-1 = reverse, 0 = neutral.</summary>
        public int Gear;
        public float Rpm;
        public float Speed;          // m/s
        public bool AbsActive;
        public EngineWarnings Warnings;
        public CarLeftRight Spotter;
        public TrackSurface Surface;
        public bool OnPitRoad, InPitStall;
        /// <summary>Heading in radians clockwise from north, and the speed along (X) and across (Y, + = left) the car in m/s.</summary>
        public float YawNorth, VelocityX, VelocityY;

        public TrackWetness Wetness;
        /// <summary>Precipitation 0..1.</summary>
        public float Precipitation;
        public bool DeclaredWet;
        /// <summary>Wind in m/s; the direction it comes from, radians clockwise from north.</summary>
        public float WindSpeed, WindDir;

        // in-car adjustments (dc...)
        public float? BrakeBias, TractionControl, TractionControl2, Abs, AntiRollFront, AntiRollRear, EngineMap, FuelMixture, ThrottleShape;

        /// <summary>Left front, right front, left rear, right rear.</summary>
        public TireState[] Tires = { new TireState(), new TireState(), new TireState(), new TireState() };

        /// <summary>The pit menu: fuel to add (l) and iRacing's PitSvFlags (0x1..0x8 = tires LF RF LR RR, 0x10 = fuel).</summary>
        public float PitServiceFuel;
        public int PitServiceFlags;
        /// <summary>The crew is working on the car: a PitServiceFlags box that goes off now is done, one that goes off as this ends isn't.</summary>
        public bool PitstopActive;

        public static PlayerCarState FromFrame(RawFrame f)
        {
            Func<string, float?> maybe = n => f.Has(n) ? f.Float(n) : (float?)null;
            var c = new PlayerCarState
            {
                SessionTime = f.Double("SessionTime"),
                Throttle = f.Float("Throttle"), Brake = f.Float("Brake"), Clutch = f.Has("Clutch") ? 1 - f.Float("Clutch") : 0,
                Steering = f.Float("SteeringWheelAngle"), SteeringMax = f.Float("SteeringWheelAngleMax"),
                Gear = f.Int("Gear"), Rpm = f.Float("RPM"), Speed = f.Float("Speed"), AbsActive = f.Bool("BrakeABSactive"),
                Warnings = (EngineWarnings)f.Int("EngineWarnings"),
                Spotter = (CarLeftRight)f.Int("CarLeftRight"),
                Surface = (TrackSurface)f.Int("PlayerTrackSurface", (int)TrackSurface.NotInWorld),
                OnPitRoad = f.Bool("OnPitRoad"), InPitStall = f.Bool("PlayerCarInPitStall"),
                YawNorth = f.Float("YawNorth"), VelocityX = f.Float("VelocityX"), VelocityY = f.Float("VelocityY"),
                Wetness = (TrackWetness)f.Int("TrackWetness"), Precipitation = f.Float("Precipitation"), DeclaredWet = f.Bool("WeatherDeclaredWet"),
                WindSpeed = f.Float("WindVel"), WindDir = f.Float("WindDir"),
                BrakeBias = maybe("dcBrakeBias"), TractionControl = maybe("dcTractionControl"), TractionControl2 = maybe("dcTractionControl2"),
                Abs = maybe("dcABS"), AntiRollFront = maybe("dcAntiRollFront"), AntiRollRear = maybe("dcAntiRollRear"),
                EngineMap = maybe("dcEnginePower"), FuelMixture = maybe("dcFuelMixture"), ThrottleShape = maybe("dcThrottleShape"),
                PitServiceFuel = f.Float("PitSvFuel"), PitServiceFlags = f.Int("PitSvFlags"), PitstopActive = f.Bool("PitstopActive"),
            };
            string[] corner = { "LF", "RF", "LR", "RR" };
            for (int i = 0; i < 4; i++)
            {
                string n = corner[i];
                c.Tires[i] = new TireState
                {
                    Temp = new[] { f.Float(n + "tempCL"), f.Float(n + "tempCM"), f.Float(n + "tempCR") },
                    Wear = new[] { f.Float(n + "wearL"), f.Float(n + "wearM"), f.Float(n + "wearR") },
                    ColdPressure = f.Float(n + "coldPressure"),
                };
            }
            return c;
        }
    }
}
