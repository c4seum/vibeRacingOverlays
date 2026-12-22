using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Overlay;

namespace vibeRacingOverlays.App.UI
{
    /// <summary>
    /// Layout > Switch automatically: the switch, the situation now and the list of rules (first that fits counts). The
    /// rule that fits now is marked while you edit. Like the Hotkeys window it edits a copy: Save makes it count (and is
    /// one undo step), Cancel or closing throws the changes away.
    /// </summary>
    public sealed class LayoutRulesWindow : Window
    {
        /// <summary>A choice in a combo box.</summary>
        sealed class Choice
        {
            public object Value;
            public string Text;
            public override string ToString() { return Text; }
        }

        readonly AppSettings settings;
        readonly OverlayManager overlays;
        readonly List<LayoutRule> work;
        bool on;
        readonly string original;
        bool saved, discard;

        readonly StackPanel host = new StackPanel { Margin = new Thickness(20, 16, 20, 16) };
        readonly TextBlock status = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
        TextBlock situation, result;
        readonly List<TextBlock> marks = new List<TextBlock>();
        readonly DispatcherTimer timer;

        LayoutRulesWindow(AppSettings settings, OverlayManager overlays)
        {
            this.settings = settings;
            this.overlays = overlays;
            on = settings.AutoLayout;
            work = (settings.LayoutRules ?? new List<LayoutRule>()).Select(Clone).ToList();
            original = Signature();
            Title = "Switch layouts automatically";
            Width = 900;
            Height = 560;
            MinWidth = 820;
            MinHeight = 420;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ShowInTaskbar = false;
            SetResourceReference(BackgroundProperty, "Bg");
            SetResourceReference(ForegroundProperty, "Fg");
            FontFamily = (System.Windows.Media.FontFamily)FindResource("UiFont");
            FontSize = 13;
            var root = new DockPanel();
            var bar = Bar(); DockPanel.SetDock(bar, Dock.Bottom); root.Children.Add(bar);
            root.Children.Add(new ScrollViewer { Content = host, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            Content = root;

            PreviewKeyDown += (s, e) =>
            {
                // an open list closes with Esc by itself
                if (e.Key != Key.Escape || (Keyboard.FocusedElement is ComboBoxItem)) return;
                e.Handled = true;
                Close();
            };
            SourceInitialized += (s, e) => ThemeManager.ApplyTitleBar(this);
            overlays.WatchSituation = true;
            timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            timer.Tick += (s, e) => ShowNow();
            timer.Start();
            Closing += OnClosing;
            Closed += (s, e) => { timer.Stop(); overlays.WatchSituation = false; };
            Build();
        }

        public static void Show(Window owner, AppSettings settings, OverlayManager overlays)
        {
            new LayoutRulesWindow(settings, overlays) { Owner = owner }.ShowDialog();
        }

        static LayoutRule Clone(LayoutRule r)
        {
            return new LayoutRule { Id = r.Id, Session = r.Session, Car = r.Car, Screens = r.Screens, LayoutId = r.LayoutId };
        }

        string Signature() { return on + ";" + AppSettings.ToJson(work, typeof(List<LayoutRule>)); }
        bool Dirty { get { return Signature() != original; } }

        string LayoutName(string id)
        {
            var l = settings.Layouts.FirstOrDefault(x => x.Id == id);
            return l != null ? l.Name : null;
        }

        // ------------------------------------------------------------ content

        void Build()
        {
            host.Children.Clear();
            marks.Clear();

            var card = Ui.Card(host, Ui.Header("Automatic layouts", null));
            Hint(card, "The first rule in the list that fits chooses the layout. When no rule fits, the layout stays as it is. A layout you choose yourself "
                + "stays until another rule starts to fit. Nothing switches while Edit layout is on. Session and car only count with iRacing, not with the demo race.");
            var toggle = Ui.Toggle(on);
            AutomationProperties.SetName(toggle, "Switch automatically");
            toggle.Checked += (s, e) => { on = true; Changed(); };
            toggle.Unchecked += (s, e) => { on = false; Changed(); };
            Ui.Row(card, "Switch automatically", toggle, "Let the rules below choose the layout", null);
            situation = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis };
            Ui.Row(card, "Situation now", situation, "What the rules look at: session type, in or out of the car, and the number of screens", null);
            result = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis };
            Ui.Row(card, "Rule that fits now", result, "The rule that counts in this situation, with the rules as they are in this window", null);

            var rules = Ui.Card(host, Ui.Header("Rules", null));
            if (work.Count > 0)
            {
                var titles = RuleRow(rules);
                string[] names = { "", "Session", "Car", "Screens", "Layout" };
                for (int i = 1; i < names.Length; i++)
                {
                    var t = Ui.Caption(names[i]);
                    t.VerticalAlignment = VerticalAlignment.Center;
                    Put(titles, t, i);
                }
            }
            else Hint(rules, "No rules yet. For example: Race uses your race layout, Practice another one.");
            for (int i = 0; i < work.Count; i++) AddRow(rules, i);

            var add = new Button { Content = "Add rule", ToolTip = "Add a rule at the end of the list; it starts with the active layout", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(14, 8, 0, 10) };
            add.Click += (s, e) =>
            {
                work.Add(new LayoutRule { LayoutId = settings.ActiveLayout.Id });
                Changed(true);
            };
            rules.Children.Add(add);
            Changed();
        }

        static void Hint(Panel card, string text)
        {
            var hint = Ui.Caption(text);
            hint.Margin = new Thickness(14, 0, 10, 8);
            card.Children.Add(hint);
        }

        static Grid RuleRow(Panel card)
        {
            return Ui.ListRow(card, new GridLength(56), new GridLength(130), new GridLength(130), new GridLength(130), new GridLength(1, GridUnitType.Star), new GridLength(104));
        }

        static void Put(Grid row, FrameworkElement e, int column)
        {
            Grid.SetColumn(e, column);
            row.Children.Add(e);
        }

        void AddRow(Panel card, int index)
        {
            var r = work[index];
            var row = RuleRow(card);
            var mark = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
            marks.Add(mark);
            Put(row, mark, 0);

            Put(row, Combo(index, "session", "The session type this rule is for (Warmup and Offline Testing count as practice)", r.Session, v => r.Session = (RuleSession)v,
                new Choice { Value = RuleSession.Any, Text = "Any session" }, new Choice { Value = RuleSession.Practice, Text = "Practice" },
                new Choice { Value = RuleSession.Qualifying, Text = "Qualifying" }, new Choice { Value = RuleSession.Race, Text = "Race" }), 1);
            Put(row, Combo(index, "car", "In the car: you're driving or ready to drive. Out of the car: garage, pits, spectating or replay", r.Car, v => r.Car = (RuleCar)v,
                new Choice { Value = RuleCar.Any, Text = "In or out" }, new Choice { Value = RuleCar.InCar, Text = "In the car" }, new Choice { Value = RuleCar.OutOfCar, Text = "Out of the car" }), 2);
            int most = Math.Max(Math.Max(4, r.Screens), System.Windows.Forms.Screen.AllScreens.Length);
            Put(row, Combo(index, "screens", "How many screens this PC uses (for example 3 at home, 1 on a laptop)", r.Screens, v => r.Screens = (int)v,
                Enumerable.Range(0, most + 1).Select(n => new Choice { Value = n, Text = n == 0 ? "Any screens" : LayoutRules.ScreensText(n) }).ToArray()), 3);
            var layouts = settings.Layouts.Select(l => new Choice { Value = l.Id, Text = l.Name }).ToList();
            if (LayoutName(r.LayoutId) == null) layouts.Insert(0, new Choice { Value = r.LayoutId, Text = "(deleted layout)" });
            Put(row, Combo(index, "layout", "The layout to use when this rule fits", r.LayoutId, v => r.LayoutId = (string)v, layouts.ToArray()), 4);

            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            var up = Ui.IconButton(Ui.IconUp, "Move this rule up: it counts before the ones below it");
            up.IsEnabled = index > 0;
            up.Click += (s, e) => Move(index, -1);
            var down = Ui.IconButton(Ui.IconDown, "Move this rule down");
            down.IsEnabled = index < work.Count - 1;
            down.Click += (s, e) => Move(index, 1);
            var del = Ui.IconButton(Ui.IconDelete, "Remove this rule");
            del.Click += (s, e) => { work.RemoveAt(index); Changed(true); };
            string[] what = { "move up", "move down", "remove" };
            var all = new[] { up, down, del };
            for (int i = 0; i < all.Length; i++)
            {
                AutomationProperties.SetName(all[i], "Rule " + (index + 1) + " " + what[i]);
                buttons.Children.Add(all[i]);
            }
            Put(row, buttons, 5);
        }

        ComboBox Combo(int index, string what, string tooltip, object value, Action<object> set, params Choice[] choices)
        {
            var box = new ComboBox { ItemsSource = choices, ToolTip = tooltip, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
            AutomationProperties.SetName(box, "Rule " + (index + 1) + " " + what);
            box.SelectedItem = choices.FirstOrDefault(c => Equals(c.Value, value));
            box.SelectionChanged += (s, e) =>
            {
                var c = box.SelectedItem as Choice;
                if (c == null) return;
                set(c.Value);
                Changed();
            };
            return box;
        }

        void Move(int index, int by)
        {
            var r = work[index];
            work.RemoveAt(index);
            work.Insert(index + by, r);
            Changed(true);
        }

        void Changed(bool rebuild = false)
        {
            if (rebuild) { Build(); return; }
            bool dirty = Dirty;
            status.Text = dirty ? "Changes not saved yet" : "No unsaved changes";
            status.SetResourceReference(TextBlock.ForegroundProperty, dirty ? "Warning" : "Muted");
            ShowNow();
        }

        /// <summary>The situation, the rule that fits and its mark in the list.</summary>
        void ShowNow()
        {
            var s = overlays.AutoLayout.Situation;
            var rule = LayoutRules.Match(work, s, id => LayoutName(id) != null);
            Set(situation, s == null ? "Looking..." : s.ToString(), "Fg");
            string text = s == null ? "-" : rule == null ? "None: the layout stays as it is"
                : "Rule " + (work.IndexOf(rule) + 1) + " (" + LayoutRules.Describe(rule) + "): layout '" + LayoutName(rule.LayoutId) + "'";
            Set(result, on || s == null ? text : text + "  ·  switching is off", on && rule != null ? "Accent" : "Muted");
            for (int i = 0; i < marks.Count; i++)
            {
                bool now = work[i] == rule;
                Set(marks[i], (i + 1) + (now ? "  Now" : ""), now ? "Accent" : "Muted");
                marks[i].ToolTip = now ? "This rule fits now" : LayoutName(work[i].LayoutId) == null ? "Its layout was deleted: this rule is skipped" : null;
            }
        }

        static void Set(TextBlock t, string text, string color)
        {
            if (t.Text != text) t.Text = text;
            t.SetResourceReference(TextBlock.ForegroundProperty, color);
        }

        // ------------------------------------------------------------ save / cancel

        Border Bar()
        {
            var cancel = new Button { Content = "Cancel", Style = Ui.Style("GhostButton"), MinWidth = 90, Margin = new Thickness(8, 0, 0, 0), ToolTip = "Close without saving: the rules stay as they were" };
            cancel.Click += (s, e) => { discard = true; Close(); };
            var save = new Button { Content = "Save", Style = Ui.Style("PrimaryButton"), MinWidth = 90, Margin = new Thickness(8, 0, 0, 0), ToolTip = "Save the rules and close: they work right away" };
            save.Click += (s, e) => { Save(); Close(); };
            DockPanel.SetDock(save, Dock.Right);
            DockPanel.SetDock(cancel, Dock.Right);
            var row = new DockPanel { LastChildFill = true };
            row.Children.Add(save);
            row.Children.Add(cancel);
            row.Children.Add(status);
            var bar = new Border { Child = row, Padding = new Thickness(20, 10, 20, 10), BorderThickness = new Thickness(0, 1, 0, 0) };
            bar.SetResourceReference(Border.BackgroundProperty, "Panel");
            bar.SetResourceReference(Border.BorderBrushProperty, "Divider");
            return bar;
        }

        void Save()
        {
            settings.AutoLayout = on;
            settings.LayoutRules = work.Count > 0 ? work.Select(Clone).ToList() : null;
            overlays.ScheduleSave();
            saved = true;
        }

        void OnClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (saved || discard || !Dirty) return;   // the window's ✕ or Esc with changes: ask
            var r = MessageBox.Show(this, "Save the changed rules?", Title, MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            if (r == MessageBoxResult.Yes) Save();
            else if (r == MessageBoxResult.Cancel) e.Cancel = true;
        }
    }
}
