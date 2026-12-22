using System.Text.Json.Serialization;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Panels;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.Data.Engine.Modules;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Widgets
{
    public sealed class CarSettingsSettings : WidgetSettings, IItemLists, INormalizable
    {
        [JsonIgnore] public override string TypeName { get { return "Car settings"; } }
        [JsonIgnore] public override bool HasClassic { get { return false; } }
        /// <summary>The preview changes a value now and then.</summary>
        [JsonIgnore] public override bool DemoEvents { get { return true; } }

        public CarSettingsSettings()
        {
            Title = "Car settings";
            Style = WidgetStyle.Klasse;
            Font = WidgetFont.Lexend;
            RefreshHz = 5;
            Show = ShowWhen.InCar;
        }

        [Setting("Only show changes", Group = "Content", Order = 0, Tooltip = "The widget is only on screen for a moment after you change a setting. In Edit layout it always shows")]
        public bool OnlyChanges { get; set; } = false;

        [Setting("Show a change for (s)", Group = "Content", Min = 1, Max = 10, Step = 0.5, Order = 1, Tooltip = "How long a setting is shown big, with an arrow for up or down, after you change it. Another change starts the time again")]
        public double ChangeTime { get; set; } = 3;

        /// <summary>The settings to show: order and on / off.</summary>
        public List<ColumnConfig> Values { get; set; } = ItemList.Complete(null, AvailableValues);

        public static readonly IReadOnlyList<ColumnDef> AvailableValues = new[]
        {
            Def(CarSetting.BrakeBias, "Brake bias", true),
            Def(CarSetting.TractionControl, "Traction control (TC)", true),
            Def(CarSetting.TractionControl2, "Traction control 2 (TC 2)", true),
            Def(CarSetting.Abs, "ABS", true),
            Def(CarSetting.AntiRollFront, "Anti-roll bar, front", true),
            Def(CarSetting.AntiRollRear, "Anti-roll bar, rear", true),
            Def(CarSetting.EngineMap, "Engine map", true),
            Def(CarSetting.FuelMixture, "Fuel mixture", true),
            Def(CarSetting.ThrottleShape, "Throttle shape", false),
        };

        static ColumnDef Def(CarSetting c, string label, bool on) { return new ColumnDef(c.ToString(), label, "", 0, on, Align.Left); }

        public void Normalize() { Values = ItemList.Complete(Values, AvailableValues); }

        [JsonIgnore]
        public IReadOnlyList<ItemList> ItemLists
        {
            get
            {
                return new[] { new ItemList("Content", "Order and on / off of the settings. What your car doesn't have is left out by itself; what is off isn't shown when it changes either.",
                    AvailableValues, () => Values, v => Values = v) };
            }
        }
    }

    public sealed class CarSettingsWidget : Widget
    {
        readonly CarSettingsSettings s;
        public CarSettingsWidget(CarSettingsSettings s) : base(s) { this.s = s; }

        /// <summary>The settings that are on and that this car has, in the user's order.</summary>
        List<CarSetting> Shown(CarSettingsInfo info)
        {
            var res = new List<CarSetting>();
            foreach (var v in s.Values)
                if (v.Enabled && Enum.TryParse(v.Key, out CarSetting c) && info.Value(c).HasValue) res.Add(c);
            return res;
        }

        /// <summary>The setting that changed last, while it is to be shown big; null = none.</summary>
        CarSetting? Changed(List<CarSetting> shown, RaceSnapshot snap)
        {
            CarSetting? res = null;
            foreach (var c in shown)
            {
                if (snap.CarSettings.Step(c) == 0) continue;
                double at = snap.CarSettings.ChangedAt(c), ago = snap.SessionTime - at;
                if (ago < -1 || ago >= s.ChangeTime) continue;
                if (res == null || at > snap.CarSettings.ChangedAt(res.Value)) res = c;
            }
            return res;
        }

        public override bool ShouldShow(RaceSnapshot snap)
        {
            return base.ShouldShow(snap) && (!s.OnlyChanges || Changed(Shown(snap.CarSettings), snap) != null);
        }

        protected override IReadOnlyList<Stack> Plans(PanelContext ctx)
        {
            var info = ctx.Snap.CarSettings;
            var shown = Shown(info);
            // no car yet, or a car without any of these
            if (shown.Count == 0) return new[] { new Stack().Add(new HeroBlock(new[] { new HeroCell { Label = "Car settings", Value = "-", Sample = "88.8", Color = ctx.Style.Quiet } }, 1)) };

            var cells = shown.Select(c => Cell(c, info.Value(c).Value)).ToList();
            var changed = Changed(shown, ctx.Snap);
            // only changes: Edit layout and the preview show the first one in between
            var big = changed != null ? cells[shown.IndexOf(changed.Value)] : s.OnlyChanges ? cells[0] : null;
            int step = changed != null ? info.Step(changed.Value) : 0;

            Stack Plan(int columns) { return new Stack().Add(new CarSettingsBlock(cells, s.OnlyChanges ? null : new HeroBlock(cells, columns), big, step)); }
            var plans = new List<Stack> { Plan(cells.Count) };
            if (!s.OnlyChanges)
            {
                if (cells.Count > 2) plans.Add(Plan(2));
                if (cells.Count > 4) plans.Add(Plan(3));
                if (cells.Count > 1) plans.Add(Plan(1));
            }
            return plans;
        }

        static HeroCell Cell(CarSetting c, float value)
        {
            // most settings are whole steps; brake bias always has its decimal, so it doesn't change width
            bool bias = c == CarSetting.BrakeBias;
            return new HeroCell { Label = Name(c), Value = Fmt.Num(value, bias ? "0.0" : "0.#"), Sample = bias ? "88.8" : "88", IsKey = bias };
        }

        static string Name(CarSetting c)
        {
            switch (c)
            {
                case CarSetting.BrakeBias: return "Brake bias";
                case CarSetting.TractionControl: return "TC";
                case CarSetting.TractionControl2: return "TC 2";
                case CarSetting.Abs: return "ABS";
                case CarSetting.AntiRollFront: return "Front ARB";
                case CarSetting.AntiRollRear: return "Rear ARB";
                case CarSetting.EngineMap: return "Map";
                case CarSetting.FuelMixture: return "Fuel mix";
                default: return "Throttle";
            }
        }
    }
}
