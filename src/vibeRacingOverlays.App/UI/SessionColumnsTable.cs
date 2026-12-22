using System.Windows;
using System.Windows.Controls;
using vibeRacingOverlays.App.Widgets;

namespace vibeRacingOverlays.App.UI
{
    /// <summary>One table with a check box per column and kind of session (practice &amp; qualifying, race).</summary>
    static class SessionColumnsTable
    {
        static readonly SessionKind[] Kinds = { SessionKind.PracticeQualify, SessionKind.Race };

        public static string KindName(SessionKind k) { return k == SessionKind.Race ? "Race" : "Practice & qualifying"; }

        static IEnumerable<(string Key, SessionKind Kind)> Cells(ISessionColumns t) { return t.SessionColumns().SelectMany(c => Kinds.Select(k => (c.Key, k))); }

        public static bool Same(ISessionColumns a, ISessionColumns b) { return Cells(a).All(c => a.ShowsColumn(c.Key, c.Kind) == b.ShowsColumn(c.Key, c.Kind)); }

        public static void Copy(ISessionColumns from, ISessionColumns to) { foreach (var c in Cells(to)) to.ShowColumn(c.Key, c.Kind, from.ShowsColumn(c.Key, c.Kind)); }

        /// <param name="tip">The explanation of a column, by its name in the column list; null = none.</param>
        /// <param name="onRefresh">Gets the actions that set the check boxes again after a change elsewhere (the column list).</param>
        public static void Build(Panel card, ISessionColumns t, Func<string, string> tip, Action changed, Action<Action> onRefresh)
        {
            GridLength name = new GridLength(Ui.LabelWidth + 80), practice = new GridLength(150), race = new GridLength(70), rest = new GridLength(1, GridUnitType.Star);
            var head = Ui.ListRow(card, name, practice, race, rest);
            for (int i = 0; i < Kinds.Length; i++)
            {
                var title = Ui.Caption(KindName(Kinds[i]));
                title.HorizontalAlignment = HorizontalAlignment.Center;
                title.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(title, i + 1);
                head.Children.Add(title);
            }
            foreach (var def in t.SessionColumns())
            {
                var row = Ui.ListRow(card, name, practice, race, rest);
                row.ToolTip = tip(def.Label);
                row.Children.Add(new TextBlock { Text = def.Label, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 12, 0) });
                for (int i = 0; i < Kinds.Length; i++)
                {
                    var kind = Kinds[i];
                    var box = Ui.Toggle(t.ShowsColumn(def.Key, kind));
                    box.HorizontalAlignment = HorizontalAlignment.Center;
                    box.VerticalAlignment = VerticalAlignment.Center;
                    System.Windows.Automation.AutomationProperties.SetName(box, def.Label + ", " + KindName(kind));
                    // Checked/Unchecked instead of Click: also fires for keyboard and UI Automation
                    RoutedEventHandler onSwitch = (s, e) =>
                    {
                        bool on = box.IsChecked == true;
                        if (t.ShowsColumn(def.Key, kind) == on) return;   // set by a refresh
                        t.ShowColumn(def.Key, kind, on);
                        changed();
                    };
                    box.Checked += onSwitch;
                    box.Unchecked += onSwitch;
                    onRefresh(() => box.IsChecked = t.ShowsColumn(def.Key, kind));
                    Grid.SetColumn(box, i + 1);
                    row.Children.Add(box);
                }
            }
        }
    }
}
