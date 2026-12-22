using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.App.Widgets;
using vibeRacingOverlays.Data.Model;
using vibeRacingOverlays.Data.Telemetry;

namespace vibeRacingOverlays.App.Panels
{
    /// <summary>
    /// The columns about a car, the same in every widget: how wide they are and how one is drawn. A new widget with a
    /// list of cars uses these; a new column goes here, once, with its widest content.
    /// </summary>
    public sealed class CarCells
    {
        readonly RaceSnapshot snap;
        readonly WidthMemory memory;
        readonly bool compoundsDiffer;

        /// <summary>Compared with the player on track (Relative): cars a lap ahead or behind get a colour, cars in the pits are quiet.</summary>
        public bool Relative;
        /// <summary>Relative: also the colours of a car in the pits fade.</summary>
        public bool FadePits;
        /// <summary>The leader has no gap: his row shows what the column is.</summary>
        public Func<CarInfo, bool> IsLeader = c => false;
        /// <summary>Columns that stay empty (Hide others while I qualify).</summary>
        public Func<string, bool> Hidden = k => false;

        public CarCells(RaceSnapshot snap, WidthMemory memory)
        {
            this.snap = snap;
            this.memory = memory;
            compoundsDiffer = snap.Cars.Where(c => c.InWorld).Select(c => c.TireCompound).Distinct().Count() > 1;
        }

        // ---------------------------------------------------------------- widths

        const float ClassWidth = 0.28f, SymbolWidth = 0.9f, SymbolHeight = 1.1f, ClassNameMax = 6, ClassGap = 0.35f, Arrow = 0.55f, ArrowGap = 0.2f, License = 1.15f, LicenseGap = 0.25f, NameMin = 6, NameMax = 14, NumberSize = 0.9f, LicenseSize = 0.88f, LeaderSize = 0.82f;
        const float RatingPad = 0.25f, RatingGap = 0.35f;

        static string Digits(string format) { int d; return new string('8', int.TryParse(format, out d) ? d : 1); }

        static int Decimals(string format, int fallback) { int d; return int.TryParse(format, out d) ? d : fallback; }

        /// <summary>The table column for a column of the settings; null = this column isn't about a car.</summary>
        public Column Make(ColumnConfig c, ColumnDef def)
        {
            string f = c.Format ?? def.DefaultFormat;
            var col = new Column { Key = c.Key, Format = f };
            void Numbers(string title, string sample, bool key = false)
            {
                col.Title = title; col.IsKey = key;
                col.Width = m => Metrics.EmOf(sample) * m.Size(key ? m.S.KeySize : 1) + 1;
            }
            switch (c.Key)
            {
                case "classbar":
                    col.Align = Align.Left;
                    if (f == "symbol") col.Width = m => m.Of(SymbolWidth);
                    else if (f == "name")
                    {
                        // the longest class of the field; a class named after its car can be long
                        float widest = 0;
                        foreach (var k in snap.Classes) widest = Math.Max(widest, Metrics.Em(k.Name));
                        float cls = memory.Keep("class", Math.Min(ClassNameMax, widest));
                        col.Width = m => cls * m.Size(m.S.SmallSize) + 1 + (m.S.ClassChip ? 2 * m.Of(ClassGap) : Bar(m) + m.Of(ClassGap));
                    }
                    else col.Width = Bar;
                    break;
                case "pos":
                    col.Title = "P";
                    col.Width = m => m.Width("88") + (m.S.PositionBlock ? m.Of(0.5f) : 0);
                    break;
                case "gain": col.Title = "+/-"; col.Align = Align.Left; col.Width = m => m.Of(Arrow) + m.Of(ArrowGap) + m.Width("88", NumberSize); break;
                case "irdelta": col.Title = "iR +/-"; col.Align = Align.Left; col.Width = m => m.Of(Arrow) + m.Of(ArrowGap) + m.Width("888", NumberSize); break;
                case "num": col.Title = "#"; col.Align = Align.Left; col.Width = m => m.Width("#888", NumberSize); break;
                case "name":
                    col.Title = "Driver"; col.Align = Align.Left; col.IsName = true;
                    // the longest name of the whole field, so the column doesn't change with who is shown
                    float longest = NameMin;
                    foreach (var car in snap.Cars) longest = Math.Max(longest, Metrics.Em(StandingsDefs.DriverName(car, f)));
                    float em = memory.Keep("name " + f, Math.Min(NameMax, (float)Math.Ceiling(longest * 2) / 2));
                    col.Width = m => em * m.T + 1;
                    break;
                case "brand":
                    col.Title = "Car"; col.Align = Align.Left;
                    float brand = Metrics.Em("LAM", false);
                    foreach (var car in snap.Cars) if (!string.IsNullOrEmpty(car.Brand)) brand = Math.Max(brand, Metrics.Em(car.Brand, false));
                    brand = memory.Keep("brand", brand);
                    col.Width = m => brand * m.Size(m.S.SmallSize) + 1;
                    break;
                case "lic":
                    col.Title = "Lic"; col.Align = Align.Left;
                    string sr = f == "L" ? "" : f.EndsWith("2") ? "8.88" : f.EndsWith("1") ? "8.8" : "8";
                    bool letter = f.StartsWith("L");
                    // rating only, as a block: the block keeps the license colour
                    col.Width = m => !letter ? m.Width(sr, LicenseSize) + (m.S.LicenseBlock ? m.Of(0.5f) : 0)
                        : LetterWidth(m) + (sr.Length > 0 ? m.Of(LicenseGap) + m.Width(sr, LicenseSize) : 0);
                    break;
                case "ir": Numbers("iR", f == "full" ? "8888" : f == "k0" ? "88k" : "8.8k|888"); break;
                case "rating": col.Title = "Rating"; col.Align = Align.Left; col.Width = m => { var r = Rating(m, f); return r.License + r.IRating + r.Gain + (m.S.LicenseBlock ? m.Of(RatingPad) : 0); }; break;
                case "gap": Numbers("Gap", GapSample(f), true); break;
                case "int": Numbers("Int", GapSample(f)); break;
                case "laps": Numbers("Laps", "888"); break;
                case "stint": Numbers("Stint", "88"); break;
                case "rel": Numbers("Rel", "+88.8|-88.8", true); break;
                case "best": Numbers("Best", "8:88." + Digits(f)); break;
                case "last": col.Title = "Last"; col.Width = m => m.Width("8:88." + Digits(f)) + 2 * m.Of(0.2f); break;
                case "tire": col.Title = "Tire"; col.Align = Align.Center; col.Width = m => m.Of(1.3f); break;
                case "lap": col.Align = Align.Center; col.Width = m => Math.Max(m.Width("+88L", m.S.SmallSize), m.Width("-88L", m.S.SmallSize)); break;
                case "pit": col.Title = "Pit"; col.Align = Align.Center; col.Width = m => m.Width("TOW", m.S.SmallSize) + m.Of(0.7f); break;
                default: return null;
            }
            return col;
        }

        string GapSample(string f) { return snap.IsRace ? "88." + Digits(f) + "|8:88." + Digits(f) + "|+88L" : "+88." + Digits(f); }
        static float Bar(Metrics m) { return Math.Max(3, m.Of(ClassWidth)); }
        /// <summary>
        /// The parts of the combined column with the space before them: license, iRating and (only a race has one) the
        /// estimated gain. Formats: L1 = license with safety rating, L = letter only; k1 = 4.5k, full = 4567.
        /// </summary>
        (float License, float IRating, float Gain) Rating(Metrics m, string f)
        {
            bool sr = f.StartsWith("L1");
            float lic = m.S.LicenseBlock ? m.Width(sr ? "D8.8" : "D", LicenseSize) + 2 * m.Of(RatingPad)
                : m.Width("D", LicenseSize) + (sr ? m.Of(LicenseGap) + m.Width("8.8", LicenseSize) : 0);
            float ir = m.Of(RatingGap) + (f.EndsWith("full") ? m.Width("8888") : Math.Max(m.Width("8.8k"), m.Width("888")));
            return (lic, ir, snap.IsRace ? m.Of(RatingGap) + m.Of(Arrow) + m.Of(ArrowGap) + m.Width("888", NumberSize) : 0);
        }

        static float LetterWidth(Metrics m) { return m.S.LicenseBlock ? m.Of(License) : m.Width("D", LicenseSize); }

        // ---------------------------------------------------------------- cells

        public void Draw(Pen p, Column col, object item, float x, float y, float w, float h, bool me)
        {
            var c = (CarInfo)item;
            if (Hidden(col.Key)) return;
            var s = p.S;
            var m = p.M;
            bool pits = Relative && c.OnPitRoad && !me, away = !c.InWorld && c.LapsComplete <= 0;
            uint quiet = s.QuietOf(me), value = pits || away ? quiet : s.ValueOf(me), label = pits ? quiet : s.LabelOf(me);
            // Focus: only the key figure and your own name are heavy, the rest steps back
            bool heavy = !s.KeyOnly || col.IsKey || me && col.IsName;
            uint second = s.KeyOnly ? label : value;
            uint lap = !Relative || me || pits || c.RelativeLap == 0 ? value : c.RelativeLap > 0 ? s.LapAhead : s.LapBehind;
            uint Fade(uint color) { return pits && FadePits ? Argb.Mix(color, s.Bg, 0.6) : color; }
            void Number(string text, uint color, float ratio = 1) { p.Text(x, y, w, h, text, color, col.Align, ratio, heavy); }

            switch (col.Key)
            {
                case "classbar": DrawClass(p, col, c, x, y, w, h, Fade(Argb.FromRgb(c.ClassColor)), Fade); break;
                case "pos":
                    if (c.ClassPos <= 0) break;
                    if (s.PositionBlock)
                    {
                        // one class: a grey block, the class colour says nothing then
                        uint bg = snap.Classes.Count > 1 ? Fade(Argb.FromRgb(c.ClassColor)) : me ? 0x40FFFFFFu : 0x24FFFFFFu;
                        p.Block(x, y, w, h, bg);
                        p.Text(x, y, w, h, c.ClassPos.ToString(), snap.Classes.Count > 1 ? Argb.ContrastText(bg) : value, Align.Center);
                    }
                    else Number(c.ClassPos.ToString(), lap);
                    break;
                case "gain": if (c.PositionsGained.HasValue) Change(p, x, y, w, h, c.PositionsGained.Value, "=", me); break;
                case "irdelta": if (c.IRatingDelta.HasValue) Change(p, x, y, w, h, (int)Math.Round(c.IRatingDelta.Value), "0", me); break;
                case "num": p.Text(x, y, w, h, "#" + c.Number, label, col.Align, NumberSize, heavy); break;
                case "name": p.Text(x, y, w, h, StandingsDefs.DriverName(c, col.Format), lap, Align.Left, 1, heavy, TextFit.Ellipsis); break;
                case "brand": p.Text(x, y, w, h, c.Brand, label, Align.Left, s.SmallSize, false); break;
                case "lic": DrawLicense(p, col, c, x, y, w, h, value, label, heavy, Fade); break;
                case "ir": Number(Fmt.Rating(c.IRating, col.Format), second); break;
                case "rating": DrawRating(p, col, c, x, y, w, h, value, label, second, heavy, me, pits, Fade); break;
                case "gap":
                    if (IsLeader(c)) p.Text(x, y, w, h, "Gap", quiet, col.Align, LeaderSize, false);
                    else if (snap.IsRace && c.LapsDown > 0) Number("+" + c.LapsDown + "L", value, s.KeySize);
                    else if (c.GapToClassLeader.HasValue) Number(StandingsWidget.GapText(c.GapToClassLeader.Value, Decimals(col.Format, 1), snap.IsRace), value, s.KeySize);
                    break;
                case "int":
                    if (IsLeader(c)) p.Text(x, y, w, h, "Int", quiet, col.Align, LeaderSize, false);
                    else if (snap.IsRace && c.IntervalLaps > 0) Number("+" + c.IntervalLaps + "L", second);
                    else if (c.Interval.HasValue) Number(StandingsWidget.GapText(c.Interval.Value, Decimals(col.Format, 1), snap.IsRace), second);
                    break;
                case "laps": if (c.LapsComplete > 0) Number(c.LapsComplete.ToString(), second); break;
                case "stint": if (c.Lap > 0) Number(c.StintLaps.ToString(), second); break;
                case "best": if (c.BestLap > 0) Number(Fmt.Lap(c.BestLap, Decimals(col.Format, 3)), second); break;
                case "last":
                    if (c.LastLap <= 0) break;
                    string t = Fmt.Lap(c.LastLap, Decimals(col.Format, 1));
                    float edge = m.Of(0.2f), tw = Metrics.Em(t, heavy) * m.T;
                    if (c.LastIsClassBest)
                    {
                        p.Block(x, y, w, h, s.Best);
                        p.Text(x, y, w - edge, h, t, s.OnBlock, Align.Right);
                    }
                    else
                    {
                        uint good = s.GoodOf(me);
                        p.Text(x, y, w - edge, h, t, c.LastIsPersonalBest ? good : value, Align.Right, 1, heavy);
                        if (c.LastIsPersonalBest) p.Rect(x + w - edge - tw, y + Metrics.Round(h / 2 + m.T * 0.5f), tw, Math.Max(1, m.Of(0.1f)), good);
                    }
                    break;
                case "tire":
                    // iRacing reports a compound index per car; the names ("Hard", "Wet") only come for the player's car,
                    // so other car types in a multiclass field may show a best guess
                    if (c.TireCompound < 0 || !c.InWorld || col.Format != "always" && col.Format != "hide" && !compoundsDiffer) break;
                    string name;
                    if (!snap.TireNames.TryGetValue(c.TireCompound, out name) || string.IsNullOrEmpty(name)) name = c.TireCompound == 0 ? "Dry" : "Wet";
                    float d = Math.Min(Math.Min(w, m.Of(1.3f)), h - 3), dx = x + Metrics.Round((w - d) / 2);
                    p.Rect(dx, y + Metrics.Round((h - d) / 2), d, d, name.StartsWith("W", StringComparison.OrdinalIgnoreCase) ? 0xFF1F6FD0 : 0xFF4E545C, d / 2);
                    p.Text(dx, y, d, h, name.Substring(0, 1).ToUpperInvariant(), 0xFFFFFFFF, Align.Center, 0.72f);
                    break;
                case "lap": if (Relative && !me && c.RelativeLap != 0) p.Text(x, y, w, h, LapTag(c), lap, Align.Center, s.SmallSize, heavy); break;
                case "pit": DrawPit(p, c, x, y, w, h, me); break;
                case "rel": if (!me) Number(Fmt.Signed(c.RelativeTime, 1), pits ? quiet : value, s.KeySize); break;
            }
        }

        /// <summary>"+1L": a lap ahead of you, "-1L": a lap behind you.</summary>
        public static string LapTag(CarInfo c) { return (c.RelativeLap > 0 ? "+" : "-") + Math.Abs(c.RelativeLap) + "L"; }

        /// <summary>Place of the car's class in the field: 1 = the fastest class.</summary>
        int Rank(CarInfo c) { return snap.Classes.FindIndex(k => k.ClassId == c.ClassId) + 1; }

        /// <summary>
        /// The class, always its colour and the same shape as in the class headers (ClassMark: 1 piece = the fastest class):
        /// a narrow bar, a mark wide enough to read the shape at a glance, or with the name of the class.
        /// </summary>
        void DrawClass(Pen p, Column col, CarInfo c, float x, float y, float w, float h, uint color, Func<uint, uint> fade)
        {
            var m = p.M;
            int rank = Rank(c);
            float mark = Metrics.Round(h * 0.68f);
            if (col.Format == "symbol")
            {
                float s = Math.Min(mark, m.Of(SymbolHeight));   // a symbol keeps its shape in a high row
                p.ClassMark(x, y + Metrics.Round((h - s) / 2), w, s, rank, color);
            }
            else if (col.Format == "name" && p.S.ClassChip)
            {
                float pad = m.Of(ClassGap);
                p.Block(x, y, w, h, color);
                p.Text(x + pad, y, w - 2 * pad, h, c.ClassName, fade(Argb.ContrastText(Argb.FromRgb(c.ClassColor))), Align.Center, p.S.SmallSize, true, TextFit.Ellipsis);
            }
            else
            {
                p.ClassMark(x, y + Metrics.Round(h * 0.16f), Bar(m), mark, rank, color);
                if (col.Format != "name") return;
                float text = x + Bar(m) + m.Of(ClassGap);
                p.Text(text, y, x + w - text, h, c.ClassName, color, Align.Left, p.S.SmallSize, true, TextFit.Ellipsis);
            }
        }

        /// <summary>A gain or loss: an arrow, the number and the colour say the same.</summary>
        static void Change(Pen p, float x, float y, float w, float h, int v, string none, bool me, bool dim = false)
        {
            var m = p.M;
            float s = m.Of(Arrow), text = x + s + m.Of(ArrowGap);
            if (v == 0) { p.Text(text, y, x + w - text, h, none, p.S.QuietOf(me), Align.Left, NumberSize, false); return; }
            uint color = dim ? p.S.QuietOf(me) : v > 0 ? p.S.GoodOf(me) : p.S.BadOf(me);
            p.List.Icon(x, y + Metrics.Round((h - s) / 2), s, v > 0 ? Icons.Up : Icons.Down, color);
            p.Text(text, y, x + w - text, h, Math.Abs(v).ToString(), color, Align.Left, NumberSize, !p.S.KeyOnly);
        }

        void DrawLicense(Pen p, Column col, CarInfo c, float x, float y, float w, float h, uint value, uint label, bool heavy, Func<uint, uint> fade)
        {
            if (c.LicLetter == ' ') return;
            var m = p.M;
            uint color = Fmt.LicenseColor(c.LicLetter), ink = Argb.ContrastText(color);
            string rating = col.Format == "L" ? "" : Fmt.License(c.LicLetter, c.LicSR, "SR" + col.Format[col.Format.Length - 1]);
            if (!col.Format.StartsWith("L"))
            {
                if (p.S.LicenseBlock) { p.Block(x, y, w, h, fade(color)); p.Text(x, y, w, h, rating, fade(ink), Align.Center, LicenseSize); }
                else p.Text(x, y, w, h, rating, label, Align.Right, LicenseSize, heavy);
                return;
            }
            float lw = LetterWidth(m);
            if (p.S.LicenseBlock)
            {
                float side = Math.Min(lw, h - 3);
                p.Rect(x, y + Metrics.Round((h - side) / 2), lw, side, fade(color), p.S.BlockRadius * m.Px);
                p.Text(x, y, lw, h, c.LicLetter.ToString(), fade(ink), Align.Center, p.S.SmallSize);
            }
            else p.Text(x, y, lw, h, c.LicLetter.ToString(), value, Align.Left, LicenseSize, heavy);
            if (rating.Length > 0) p.Text(x + lw + m.Of(LicenseGap), y, w - lw - m.Of(LicenseGap), h, rating, label, Align.Left, LicenseSize, heavy);
        }

        /// <summary>License, iRating and the estimated gain as one label. Klasse: one block that starts in the license colour.</summary>
        void DrawRating(Pen p, Column col, CarInfo c, float x, float y, float w, float h, uint value, uint label, uint second, bool heavy, bool me, bool pits, Func<uint, uint> fade)
        {
            bool sr = col.Format.StartsWith("L1");
            string ir = Fmt.Rating(c.IRating, col.Format.EndsWith("full") ? "full" : "k1");
            if (c.LicLetter == ' ' && ir.Length == 0) return;
            var m = p.M;
            var part = Rating(m, col.Format);
            if (p.S.LicenseBlock)
            {
                p.Block(x, y, w, h, me ? 0x40000000u : 0x1AFFFFFFu);   // dark on your own row: green and red read badly on a light blue
                if (c.LicLetter != ' ')
                {
                    uint color = Fmt.LicenseColor(c.LicLetter);
                    p.Block(x, y, part.License, h, fade(color));
                    p.Text(x, y, part.License, h, Fmt.License(c.LicLetter, c.LicSR, sr ? "L1" : "L"), fade(Argb.ContrastText(color)), Align.Center, LicenseSize);
                }
            }
            else if (c.LicLetter != ' ')
            {
                float lw = m.Width("D", LicenseSize), from = lw + m.Of(LicenseGap);
                p.Text(x, y, lw, h, c.LicLetter.ToString(), value, Align.Left, LicenseSize, heavy);
                if (sr) p.Text(x + from, y, part.License - from, h, Fmt.License(c.LicLetter, c.LicSR, "SR1"), label, Align.Left, LicenseSize, heavy);
            }
            float at = x + part.License + m.Of(RatingGap);
            p.Text(at, y, part.IRating - m.Of(RatingGap), h, ir, second, Align.Right, 1, heavy);
            at = x + part.License + part.IRating + m.Of(RatingGap);
            if (part.Gain > 0 && c.IRatingDelta.HasValue) Change(p, at, y, part.Gain - m.Of(RatingGap), h, (int)Math.Round(c.IRatingDelta.Value), "0", me, pits);
        }

        /// <summary>
        /// Pit status, the same meaning as in Classic (Widget.DrawPitStatus): race: TOW, PIT and the number of stops;
        /// practice / qualifying: standing in the pit box is only a grey PIT. Always: DQ, the driver's flags and OUT.
        /// </summary>
        void DrawPit(Pen p, CarInfo c, float x, float y, float w, float h, bool me)
        {
            const uint Black = 0xFF000000, White = 0xFFFFFFFF;
            var s = p.S;
            var f = c.DriverFlags;
            bool race = snap.IsRace, stop = c.OnPitRoad && (race || !c.InPitStall) || race && c.InPitStall;
            if ((f & SessionFlags.Disqualify) != 0)
            {
                p.IconBadge(x, y, w, h, null, Black, White);
                p.Text(x + 1, y, w - 2, h, "DQ", White, Align.Center, s.SmallSize);
            }
            else if (c.Towing) p.Badge(x, y, w, h, "TOW", s.Bad, s.OnBlock);
            else if (stop) p.Badge(x, y, w, h, "PIT", s.Warn, s.OnBlock);
            else if (c.InPitStall) p.Text(x, y, w, h, "PIT", s.QuietOf(me), Align.Center, s.SmallSize, false);
            else if ((f & SessionFlags.Black) != 0) p.IconBadge(x, y, w, h, Icons.Flag, Black, White);
            else if ((f & SessionFlags.Furled) != 0) p.IconBadge(x, y, w, h, Icons.Flag, s.Warn, Black);
            else if ((f & SessionFlags.Repair) != 0) p.IconBadge(x, y, w, h, Icons.Ball, Black, 0xFFF08C1E);
            else if (c.OutLap) p.Text(x, y, w, h, "OUT", s.Warn, Align.Center, s.SmallSize);
            else if (race && !Relative && c.PitCount > 0) p.Text(x, y, w, h, "P" + c.PitCount, s.QuietOf(me), Align.Center, s.SmallSize, false);
        }
    }
}
