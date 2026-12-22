namespace vibeRacingOverlays.Data.IRSdk
{
    public sealed class DriverEntry
    {
        public int CarIdx;
        public int UserId;
        public string UserName = "";
        public string AbbrevName = "";
        public string Initials = "";
        public string TeamName = "";
        public string CarNumber = "";
        /// <summary>iRacing's numeric car number; leading zeros are encoded (e.g. "012" sorts after "811"), used to order cars without a lap time.</summary>
        public int CarNumberRaw;
        public string CarScreenName = "";
        public string CarScreenNameShort = "";
        public string CarPath = "";
        public int CarClassId;
        public string CarClassShortName = "";
        public uint CarClassColor;       // 0xRRGGBB
        public double CarClassEstLapTime;
        public int IRating;
        public string LicString = "";    // "A 4.99"
        public uint LicColor;            // 0xRRGGBB
        public bool IsSpectator;
        public bool IsPaceCar;
        public string ClubName = "";
    }

    public sealed class ResultPosition
    {
        public int Position;       // 1-based
        public int ClassPosition;  // 1-based
        public int CarIdx;
        public int Lap;
        public double FastestTime;
        public double LastTime;
        public int LapsComplete;
        public int Incidents;
        public string ReasonOut = "";
    }

    public sealed class SessionEntry
    {
        public int Num;
        public string Type = "";     // Practice, Qualify, Race, ...
        public string Name = "";
        public int LapsLimit = -1;   // -1 = unlimited
        public double TimeLimit = -1; // seconds, -1 = unlimited
        public List<ResultPosition> Results = new List<ResultPosition>();

        public bool IsRace { get { return Type.IndexOf("Race", StringComparison.OrdinalIgnoreCase) >= 0; } }
    }

    public sealed class SessionInfo
    {
        public string TrackName = "";
        public string TrackDisplayName = "";
        public string TrackConfig = "";
        public double TrackLengthKm;
        public string TrackSurfaceTemp = "";
        public int SeriesId;
        public int SubSessionId;
        /// <summary>Incident limits of the event: DQ, first penalty (drive-through), then a penalty every N more; -1 = unlimited.</summary>
        public int IncidentLimit = -1, IncidentWarningInitial = -1, IncidentWarningSubsequent = -1;
        public bool TeamRacing;
        public int NumCarClasses = 1;
        public int DriverCarIdx = -1;
        public int PaceCarIdx = -1;
        public double FuelMaxLtr;
        public double MaxFuelPct = 1;
        public double DriverCarEstLapTime;
        /// <summary>Pit lane speed limit in m/s (0 = unknown) and the player's pit box as part of the lap (-1 = unknown).</summary>
        public double PitSpeedLimit, PitBoxPct = -1;
        /// <summary>Where each sector starts (0..1), the first at 0.</summary>
        public double[] SectorStarts = new double[0];
        public Dictionary<int, DriverEntry> Drivers = new Dictionary<int, DriverEntry>();
        public List<SessionEntry> Sessions = new List<SessionEntry>();
        public List<ResultPosition> QualifyResults = new List<ResultPosition>();
        /// <summary>Tire compound names of the player's car by CarIdxTireCompound index ("Hard", "Wet"...).</summary>
        public Dictionary<int, string> TireNames = new Dictionary<int, string>();

        public DriverEntry Player
        {
            get { DriverEntry d; return Drivers.TryGetValue(DriverCarIdx, out d) ? d : null; }
        }

        public SessionEntry Session(int num)
        {
            foreach (var s in Sessions) if (s.Num == num) return s;
            return null;
        }

        public double MaxFuel { get { return FuelMaxLtr * (MaxFuelPct > 0 ? MaxFuelPct : 1); } }

        public static SessionInfo Parse(string yaml)
        {
            var root = YamlLite.Parse(yaml);
            var s = new SessionInfo();

            s.TrackName = YamlLite.Str(root, "WeekendInfo.TrackName");
            s.TrackDisplayName = YamlLite.Str(root, "WeekendInfo.TrackDisplayName");
            s.TrackConfig = YamlLite.Str(root, "WeekendInfo.TrackConfigName");
            s.TrackLengthKm = YamlLite.Num(root, "WeekendInfo.TrackLength");
            s.TrackSurfaceTemp = YamlLite.Str(root, "WeekendInfo.TrackSurfaceTemp");
            s.SeriesId = YamlLite.Int(root, "WeekendInfo.SeriesID");
            s.SubSessionId = YamlLite.Int(root, "WeekendInfo.SubSessionID");
            // "unlimited" (practice, many hosted sessions) parses as -1
            s.IncidentLimit = YamlLite.Int(root, "WeekendInfo.WeekendOptions.IncidentLimit", -1);
            s.IncidentWarningInitial = YamlLite.Int(root, "WeekendInfo.WeekendOptions.IncidentWarningInitialLimit", -1);
            s.IncidentWarningSubsequent = YamlLite.Int(root, "WeekendInfo.WeekendOptions.IncidentWarningSubsequentLimit", -1);
            s.TeamRacing = YamlLite.Int(root, "WeekendInfo.TeamRacing") != 0;
            s.NumCarClasses = Math.Max(1, YamlLite.Int(root, "WeekendInfo.NumCarClasses", 1));

            s.DriverCarIdx = YamlLite.Int(root, "DriverInfo.DriverCarIdx", -1);
            s.PaceCarIdx = YamlLite.Int(root, "DriverInfo.PaceCarIdx", -1);
            s.FuelMaxLtr = YamlLite.Num(root, "DriverInfo.DriverCarFuelMaxLtr");
            s.MaxFuelPct = YamlLite.Num(root, "DriverInfo.DriverCarMaxFuelPct", 1);
            s.DriverCarEstLapTime = YamlLite.Num(root, "DriverInfo.DriverCarEstLapTime");
            string limit = YamlLite.Str(root, "WeekendInfo.TrackPitSpeedLimit");   // "72.00 kph"
            s.PitSpeedLimit = YamlLite.ParseNumber(limit) / (limit.IndexOf("mph", StringComparison.OrdinalIgnoreCase) >= 0 ? 2.236936 : 3.6);
            s.PitBoxPct = YamlLite.Num(root, "DriverInfo.DriverPitTrkPct", -1);
            s.SectorStarts = YamlLite.List(root, "SplitTimeInfo.Sectors").Select(o => YamlLite.Num(o, "SectorStartPct")).OrderBy(p => p).ToArray();

            foreach (var o in YamlLite.List(root, "DriverInfo.DriverTires"))
            {
                int idx = YamlLite.Int(o, "TireIndex", -1);
                if (idx >= 0) s.TireNames[idx] = YamlLite.Str(o, "TireCompoundType");
            }

            foreach (var o in YamlLite.List(root, "DriverInfo.Drivers"))
            {
                var d = new DriverEntry
                {
                    CarIdx = YamlLite.Int(o, "CarIdx", -1),
                    UserId = YamlLite.Int(o, "UserID"),
                    UserName = YamlLite.Str(o, "UserName"),
                    AbbrevName = YamlLite.Str(o, "AbbrevName"),
                    Initials = YamlLite.Str(o, "Initials"),
                    TeamName = YamlLite.Str(o, "TeamName"),
                    CarNumber = YamlLite.Str(o, "CarNumber"),
                    CarNumberRaw = YamlLite.Int(o, "CarNumberRaw"),
                    CarScreenName = YamlLite.Str(o, "CarScreenName"),
                    CarScreenNameShort = YamlLite.Str(o, "CarScreenNameShort"),
                    CarPath = YamlLite.Str(o, "CarPath"),
                    CarClassId = YamlLite.Int(o, "CarClassID"),
                    CarClassShortName = YamlLite.Str(o, "CarClassShortName"),
                    CarClassColor = (uint)YamlLite.Num(o, "CarClassColor"),
                    CarClassEstLapTime = YamlLite.Num(o, "CarClassEstLapTime"),
                    IRating = YamlLite.Int(o, "IRating"),
                    LicString = YamlLite.Str(o, "LicString"),
                    LicColor = (uint)YamlLite.Num(o, "LicColor"),
                    IsSpectator = YamlLite.Int(o, "IsSpectator") != 0,
                    IsPaceCar = YamlLite.Int(o, "CarIsPaceCar") != 0,
                    ClubName = YamlLite.Str(o, "ClubName"),
                };
                if (d.CarIdx >= 0) s.Drivers[d.CarIdx] = d;
            }

            foreach (var o in YamlLite.List(root, "SessionInfo.Sessions"))
            {
                var e = new SessionEntry
                {
                    Num = YamlLite.Int(o, "SessionNum"),
                    Type = YamlLite.Str(o, "SessionType"),
                    Name = YamlLite.Str(o, "SessionName"),
                };
                string laps = YamlLite.Str(o, "SessionLaps");
                e.LapsLimit = laps.StartsWith("unlimited", StringComparison.OrdinalIgnoreCase) ? -1 : (int)YamlLite.ParseNumber(laps, -1);
                string time = YamlLite.Str(o, "SessionTime");
                e.TimeLimit = time.StartsWith("unlimited", StringComparison.OrdinalIgnoreCase) ? -1 : YamlLite.ParseNumber(time, -1);
                e.Results = ParseResults(YamlLite.List(o, "ResultsPositions"));
                s.Sessions.Add(e);
            }

            s.QualifyResults = ParseResults(YamlLite.List(root, "QualifyResultsInfo.Results"));
            return s;
        }

        static List<ResultPosition> ParseResults(List<object> list)
        {
            var res = new List<ResultPosition>();
            foreach (var o in list)
            {
                res.Add(new ResultPosition
                {
                    Position = YamlLite.Int(o, "Position"),
                    ClassPosition = YamlLite.Int(o, "ClassPosition"),
                    CarIdx = YamlLite.Int(o, "CarIdx", -1),
                    Lap = YamlLite.Int(o, "Lap"),
                    FastestTime = YamlLite.Num(o, "FastestTime"),
                    LastTime = YamlLite.Num(o, "LastTime"),
                    LapsComplete = YamlLite.Int(o, "LapsComplete"),
                    Incidents = YamlLite.Int(o, "Incidents"),
                    ReasonOut = YamlLite.Str(o, "ReasonOutStr"),
                });
            }
            // iRacing uses 0-based positions in some lists (qualify results, ClassPosition)
            if (res.Count > 0 && res.Min(r => r.Position) == 0) foreach (var r in res) r.Position++;
            if (res.Count > 0 && res.Min(r => r.ClassPosition) == 0) foreach (var r in res) r.ClassPosition++;
            return res;
        }
    }
}
