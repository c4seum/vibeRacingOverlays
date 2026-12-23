using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Overlay;
using vibeRacingOverlays.App.UI;
using vibeRacingOverlays.App.Widgets;
using vibeRacingOverlays.Data.Engine;

namespace vibeRacingOverlays.App
{
    /// <summary>
    /// The whole editor. A control instead of a window, so another program can show it on a page of its own; in this app
    /// <see cref="MainWindow"/> is the window around it.
    /// </summary>
    public partial class Editor : UserControl, IDisposable
    {
        readonly AppSettings settings;
        readonly TelemetryService telemetry;
        readonly OverlayManager overlays;
        readonly DispatcherTimer statusTimer;
        readonly PreviewData previewData;
        readonly PreviewPanel preview;
        readonly PositionPanel position;
        readonly bool sharedData;
        bool loading;

        /// <param name="sharedData">The telemetry belongs to the program around it, which also chooses the source.</param>
        public Editor(AppSettings settings, TelemetryService telemetry, OverlayManager overlays, bool sharedData = false)
        {
            InitializeComponent();
            this.settings = settings;
            this.telemetry = telemetry;
            this.overlays = overlays;
            this.sharedData = sharedData;
            AppTitle.Text = BuildInfo.AppName;
            if (BuildInfo.IsDev) AppTitle.Foreground = System.Windows.Media.Brushes.Orange;

            loading = true;
            SourceBox.ItemsSource = Enum.GetValues(typeof(SourceMode));
            SourceBox.SelectedItem = settings.Source;
            OverlaysToggle.IsChecked = settings.OverlaysVisible;
            ThemeBox.ItemsSource = Enum.GetValues(typeof(AppTheme));
            ThemeBox.SelectedItem = settings.Theme;
            loading = false;
            if (sharedData) SourceLabel.Visibility = SourceBox.Visibility = Visibility.Collapsed;

            ThemeBox.SelectionChanged += (s, e) =>
            {
                if (loading || ThemeBox.SelectedItem == null) return;
                settings.Theme = (AppTheme)ThemeBox.SelectedItem;
                ThemeManager.Apply(settings.Theme);
                overlays.ScheduleSave();
            };

            SourceBox.SelectionChanged += (s, e) =>
            {
                if (loading || SourceBox.SelectedItem == null) return;
                settings.Source = (SourceMode)SourceBox.SelectedItem;
                telemetry.Mode = settings.Source;
                overlays.ScheduleSave();
            };
            // Checked/Unchecked instead of Click: also fires for UI Automation (the manager syncs IsChecked back)
            EditToggle.Checked += (s, e) => { if (!overlays.EditMode) overlays.SetEditMode(true); };
            EditToggle.Unchecked += (s, e) => { if (overlays.EditMode) overlays.SetEditMode(false); };
            OverlaysToggle.Click += (s, e) => overlays.ToggleOverlays();
            overlays.StateChanged += () =>
            {
                EditToggle.IsChecked = overlays.EditMode;
                OverlaysToggle.IsChecked = settings.OverlaysVisible;
                // the layout may have been switched with the hotkey
                if (shownLayoutId != settings.ActiveLayoutId) ShowActiveLayout();
            };

            // dragged, scaled or renamed: the position panel follows
            overlays.WidgetChanged += ws => { if (ws == Selected) { position.Refresh(); SettingsPanel.SizeChanged(ws); } };
            // clicking a widget on screen in edit layout mode selects it
            overlays.WidgetGrabbed += ws =>
            {
                foreach (ListBoxItem item in WidgetList.Items)
                    if (item.Tag == ws) WidgetList.SelectedItem = item;
            };

            LayoutBox.SelectionChanged += (s, e) =>
            {
                var l = LayoutBox.SelectedItem as LayoutConfig;
                if (loading || l == null) return;
                overlays.SwitchLayout(l.Id);
            };
            // the menus are built when they open, so they always show the current presets
            LayoutMenu.SubmenuOpened += (s, e) => { if (e.OriginalSource == LayoutMenu) BuildLayoutMenu(); };
            WidgetMenu.SubmenuOpened += (s, e) => { if (e.OriginalSource == WidgetMenu) BuildWidgetMenu(); };
            // drop layout, preset or widget files on the window to import them
            DragOver += (s, e) => { e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; };
            Drop += (s, e) => { var files = e.Data.GetData(DataFormats.FileDrop) as string[]; if (files != null) ImportFiles(files); };
            // preset files added or changed in the library folder (also while the app runs)
            if (Core.PresetLibrary.Current != null) Core.PresetLibrary.Current.Changed += () => { overlays.ScheduleSave(); ShowSelected(); };

            AddLayoutButton.Click += (s, e) => NewLayout(null);
            RenameLayoutButton.Click += (s, e) => RenameLayout();
            DuplicateLayoutButton.Click += (s, e) => DuplicateLayout();
            DeleteLayoutButton.Click += (s, e) => DeleteLayout();
            AddButton.Click += (s, e) => ShowAddMenu();
            DuplicateButton.Click += (s, e) => Duplicate();
            RemoveButton.Click += (s, e) => Remove();
            WidgetList.SelectionChanged += (s, e) => ShowSelected();

            InitFooter();
            UpdateFooter();
            HotkeysMenu.Click += (s, e) => { HotkeysWindow.Show(Host, settings, overlays); UpdateFooter(); };
            // a hotkey or wheel button showed / hid a widget or changed the fuel target: the list and settings follow, once the
            // presses stop. Rebuilding the settings panel on every press (or repeat) held up the UI thread the widgets draw on
            var editedTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            WidgetSettings edited = null; bool editedOther = false;
            editedTimer.Tick += (s, e) =>
            {
                editedTimer.Stop();
                RefreshList();
                if (edited == Selected || editedOther) ShowSelected();
                edited = null; editedOther = false;
            };
            overlays.WidgetEdited += ws =>
            {
                if (edited != null && edited != ws) editedOther = true;
                edited = ws;
                editedTimer.Stop(); editedTimer.Start();
            };

            SettingsPanel.App = settings;
            previewData = new PreviewData(telemetry);
            preview = new PreviewPanel(previewData, settings);
            preview.Measured += SettingsPanel.SetMeasured;
            PreviewHost.Content = preview;
            position = new PositionPanel(settings, overlays);
            PositionHost.Content = position;
            preview.LayoutToggleRequested += () =>
            {
                settings.PreviewSideBySide = !settings.PreviewSideBySide;
                ApplyEditorLayout();
                overlays.ScheduleSave();
            };
            ApplyEditorLayout();
            ShowActiveLayout();
            InitUndo();

            statusTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            statusTimer.Tick += (s, e) => { if (IsVisible) { UpdateStatus(); RefreshFooter(); } };   // nothing to do in the tray
            statusTimer.Start();
        }

        /// <summary>The window it is in, for its dialogs.</summary>
        Window Host { get { return Window.GetWindow(this); } }

        public void Dispose()
        {
            statusTimer.Stop();
            undoTimer.Stop();
            previewData.Dispose();
        }

        UpdateInfo update;

        /// <summary>A newer release exists: the version bubble in the footer says so and opens its download page.</summary>
        public void ShowUpdate(UpdateInfo info)
        {
            update = info;
            RefreshFooter();
        }

        const string ReleasesPage = "https://github.com/" + UpdateCheck.Repository + "/releases";

        void InitFooter()
        {
            FolderLink.MouseLeftButtonUp += (s, e) =>
            {
                try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", "\"" + AppSettings.Folder + "\"") { UseShellExecute = true }); }
                catch (Exception) { }
            };
            // the version bubble: what's new in the release notes, or the download page of a newer version
            VersionBubble.MouseLeftButtonUp += (s, e) =>
            {
                if (update != null) { UpdateCheck.Open(update); return; }
                try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(ReleasesPage) { UseShellExecute = true }); }
                catch (Exception) { }
            };
            RefreshFooter();
        }

        // short tips for the footer, one at a time (they change every 20 seconds)
        static readonly string[] Tips =
        {
            "Tip: Ctrl+Z undoes any change, Ctrl+Y redoes it.",
            "Tip: drop a layout or preset file on this window to import it.",
            "Tip: closing this window keeps the widgets running; the app stays in the system tray.",
            "Tip: Edit layout lets you drag widgets on screen and resize them with the mouse wheel.",
            "Tip: keys and wheel buttons for layouts, widgets and fuel are in the Hotkeys menu.",
        };

        /// <summary>
        /// Footer (user's choice, 2026-10-04). Left: the active layout and how many of its widgets are on, then a hint for
        /// what you're doing (edit layout: how to move and resize; no hotkeys yet: where to set them; otherwise a tip).
        /// Right: save state, the settings folder and a version bubble (highlighted when an update is available).
        /// </summary>
        void RefreshFooter()
        {
            var l = settings.ActiveLayout;
            int on = l.Widgets.Count(w => w.Enabled);
            LayoutInfo.Text = "Layout: " + l.Name + "  ·  " + (settings.OverlaysVisible ? on + " of " + l.Widgets.Count + " widgets on" : "widgets hidden") + AutoLayoutText();

            string hint;
            if (overlays.EditMode) hint = "Edit layout: drag widgets to move them (Shift: no snapping), mouse wheel to resize, click one to select it.";
            else if (!settings.Hotkeys.Any(b => Hotkeys.Input(b) != null)) hint = "Tip: set keys or wheel buttons for layouts, widgets and fuel in the Hotkeys menu.";
            else hint = Tips[(int)(DateTime.Now.Ticks / TimeSpan.FromSeconds(20).Ticks % Tips.Length)];
            if (FooterText.Text != hint) FooterText.Text = hint;

            if (AppSettings.SaveProblem != null)
            {
                SaveText.Text = "Not saved: see errors.log";
                SaveText.SetResourceReference(TextBlock.ForegroundProperty, "Danger");
            }
            else
            {
                SaveText.Text = AppSettings.LastSaved == DateTime.MinValue ? "Every change is saved automatically" : "All changes saved  ·  " + AppSettings.LastSaved.ToString("HH:mm");
                SaveText.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
            }

            if (update != null)
            {
                VersionText.Text = "Version " + update.Version + " available";
                VersionBubble.SetResourceReference(Border.BackgroundProperty, "Accent");
                VersionText.SetResourceReference(TextBlock.ForegroundProperty, "AccentFg");
                VersionBubble.ToolTip = "Open the download page (you're using " + BuildInfo.Version + ")";
            }
            else
            {
                VersionText.Text = BuildInfo.IsDev ? "DEV build" : "v" + BuildInfo.Version;
                VersionBubble.ToolTip = "What's new: the release notes";
            }
        }

        /// <summary>Which rule the active layout comes from (nothing while automatic layouts are off).</summary>
        string AutoLayoutText()
        {
            if (!settings.AutoLayout) return "";
            var rule = overlays.AutoLayout.Active;
            string text = rule == null ? "no rule fits"
                : rule.LayoutId == settings.ActiveLayoutId ? "rule: " + Core.LayoutRules.Describe(rule)
                : overlays.AutoLayout.Waiting ? "switches after Edit layout" : "chosen by hand";
            return "  ·  Auto: " + text;
        }

        /// <summary>Tooltips of Edit layout and Toggle overlay name their hotkey when there is one (none by default).</summary>
        void UpdateFooter()
        {
            string K(HotkeyAction a) { var b = Hotkeys.Of(settings, a); return b != null && !string.IsNullOrEmpty(b.Keys) ? " (" + Hotkeys.Show(b.Keys) + ")" : ""; }
            EditToggle.ToolTip = "Move, resize and lock widgets on screen" + K(HotkeyAction.EditLayout);
            OverlaysToggle.ToolTip = "Show or hide all widgets" + K(HotkeyAction.ToggleWidgets);
            RefreshFooter();
        }

        /// <summary>
        /// Stacked: preview on top, below it the settings with the position panel on their right.
        /// Side by side: settings left, splitter, preview right with the position panel below it.
        /// </summary>
        // fixed widths of the settings and position blocks (their rows don't stretch); set in Editor.xaml too
        // area = block + padding on both sides + the vertical scroll bar
        const double SidebarWidth = 250, SettingsArea = 620 + 2 * 20 + 10, PositionArea = 480 + 2 * 20 + 10, SplitterWidth = 4;

        /// <summary>The smallest size at which everything fits, and the width it likes to have. They follow the preview's place.</summary>
        public double NeedWidth { get; private set; }
        public double NeedHeight { get; private set; }
        public double LikeWidth { get; private set; }
        public event Action NeedsChanged;

        void ApplyEditorLayout()
        {
            bool side = settings.PreviewSideBySide;
            var cols = EditorGrid.ColumnDefinitions;
            var rows = EditorGrid.RowDefinitions;
            if (side)
            {
                // settings in a column of their own width (the splitter can only make it wider),
                // the right column holds the preview above the position panel, sharing the height
                cols[0].Width = new GridLength(SettingsArea);
                cols[0].MinWidth = SettingsArea;
                cols[1].Width = GridLength.Auto;
                cols[2].Width = new GridLength(1, GridUnitType.Star);
                cols[2].MinWidth = PositionArea;
                rows[0].Height = new GridLength(1, GridUnitType.Star);
                rows[0].MinHeight = 200;
                rows[1].Height = new GridLength(1, GridUnitType.Star);
                Place(SettingsScroll, 0, 0, 2, 1);
                Place(EditorSplitter, 0, 1, 2, 1);
                Place(PreviewHost, 0, 2, 1, 1);
                Place(PositionScroll, 1, 2, 1, 1);
                EditorSplitter.Visibility = Visibility.Visible;
            }
            else
            {
                // preview across the top; settings and position each get half of the rest, centred in it
                cols[0].Width = new GridLength(1, GridUnitType.Star);
                cols[0].MinWidth = SettingsArea;
                cols[1].Width = new GridLength(0);
                cols[2].Width = new GridLength(1, GridUnitType.Star);
                cols[2].MinWidth = PositionArea;
                rows[0].Height = GridLength.Auto;
                rows[0].MinHeight = 0;
                rows[1].Height = new GridLength(1, GridUnitType.Star);
                Place(PreviewHost, 0, 0, 1, 3);
                Place(SettingsScroll, 1, 0, 1, 1);
                Place(PositionScroll, 1, 2, 1, 1);
                EditorSplitter.Visibility = Visibility.Collapsed;
            }

            NeedWidth = SidebarWidth + SettingsArea + PositionArea + (side ? SplitterWidth : 0);
            NeedHeight = side ? 640 : 760;
            LikeWidth = side ? 1600 : 1480;
            NeedsChanged?.Invoke();
            preview.SetSideBySide(side);
        }

        static void Place(UIElement e, int row, int col, int rowSpan, int colSpan)
        {
            Grid.SetRow(e, row);
            Grid.SetColumn(e, col);
            Grid.SetRowSpan(e, rowSpan);
            Grid.SetColumnSpan(e, colSpan);
        }

        readonly DateTime noticeUntil = DateTime.Now.AddSeconds(20);

        void UpdateStatus()
        {
            var snap = telemetry.Latest;
            bool live = telemetry.IRacingConnected;
            string src = telemetry.ActiveSource;
            // a failing save must never go unnoticed (layouts and presets would only live in memory)
            if (AppSettings.SaveProblem != null)
            {
                StatusDot.SetResourceReference(Shape.FillProperty, "Danger");
                StatusText.Text = "Settings can't be saved - see " + AppSettings.ErrorLog;
                StatusText.ToolTip = AppSettings.SaveProblem;
                return;
            }
            StatusText.ToolTip = null;
            // a notice about this start (e.g. "Get started" added after an update) shows for the first 20 seconds
            if (AppSettings.Notice != null && DateTime.Now < noticeUntil)
            {
                StatusDot.SetResourceReference(Shape.FillProperty, "Accent");
                StatusText.Text = AppSettings.Notice;
                return;
            }
            if (src == "iRacing" && live && IRacingWindow.BlocksWidgets())
            {
                // exclusive full screen: Windows can't draw other windows over the game
                StatusDot.SetResourceReference(Shape.FillProperty, "Warning");
                StatusText.Text = "iRacing runs in full screen: widgets can't show over it. Turn full screen off in iRacing's graphics options";
                StatusText.ToolTip = "Widgets need iRacing in a window. Without a border it looks like full screen (also across triple screens).";
            }
            else if (src == "iRacing" && live)
            {
                StatusDot.SetResourceReference(Shape.FillProperty, "Success");
                StatusText.Text = snap.Connected && snap.Source == "iRacing"
                    ? "iRacing connected - " + snap.SessionType + " @ " + snap.TrackName
                    : "iRacing connected - loading session...";
            }
            else if (src == "Demo")
            {
                StatusDot.SetResourceReference(Shape.FillProperty, "Warning");
                StatusText.Text = "Demo race (iRacing not running)";
            }
            else
            {
                StatusDot.SetResourceReference(Shape.FillProperty, "Muted");
                StatusText.Text = "Waiting for iRacing...";
            }
        }

        static string TypeIcon(WidgetSettings w)
        {
            if (w is StandingsSettings) return Ui.IconList;
            if (w is RelativeSettings) return Ui.IconSort;
            if (w is FuelSettings) return Ui.IconFuel;
            return Ui.IconWidget;
        }

        void RefreshList()
        {
            var selected = WidgetList.SelectedItem as ListBoxItem;
            string selectedId = selected != null ? ((WidgetSettings)selected.Tag).Id : null;
            WidgetList.Items.Clear();
            foreach (var ws in settings.Widgets)
            {
                var w = ws;
                // only the switch shows / hides the widget; clicking the name selects it (opens its settings)
                var sw = Ui.Toggle(w.Enabled);
                sw.ToolTip = "Show / hide this widget";
                sw.Margin = new Thickness(8, 0, 0, 0);
                RoutedEventHandler onSwitch = (s, e) => { bool v = sw.IsChecked == true; if (w.Enabled != v) { w.Enabled = v; overlays.Invalidate(w); } };
                sw.Checked += onSwitch;
                sw.Unchecked += onSwitch;
                DockPanel.SetDock(sw, Dock.Right);
                var icon = new TextBlock { Text = TypeIcon(w), FontFamily = (FontFamily)FindResource("IconFont"), FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
                icon.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
                // display name (user editable) + the widget type, shown when the name differs from it
                var name = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
                SetListName(name, w);
                var row = new DockPanel { Background = Brushes.Transparent, MinHeight = 26 };   // transparent = whole row is clickable
                row.Children.Add(sw);
                row.Children.Add(icon);
                row.Children.Add(name);
                var item = new ListBoxItem { Content = row, Tag = w };
                WidgetList.Items.Add(item);
                if (w.Id == selectedId) WidgetList.SelectedItem = item;
            }
        }

        // ---------------------------------------------------------------- menu bar (presets and files)

        static MenuItem Item(string header, Action click, bool enabled = true, string tooltip = null)
        {
            var mi = new MenuItem { Header = header, IsEnabled = enabled, ToolTip = tooltip };
            if (click != null) mi.Click += (s, e) => { e.Handled = true; click(); };
            return mi;
        }

        static MenuItem Tip(MenuItem m, string tooltip) { m.ToolTip = tooltip; return m; }

        /// <summary>Tooltips for menu items by their header (items that already have one keep it).</summary>
        static void Explain(MenuItem menu, Dictionary<string, string> tips)
        {
            foreach (var mi in menu.Items.OfType<MenuItem>())
            {
                string tip;
                if (mi.ToolTip == null && mi.Header is string && tips.TryGetValue((string)mi.Header, out tip)) mi.ToolTip = tip;
            }
        }

        static MenuItem Sub(string header, IEnumerable<MenuItem> items, string empty = "(none yet)")
        {
            var mi = new MenuItem { Header = header };
            foreach (var i in items) mi.Items.Add(i);
            if (mi.Items.Count == 0) mi.Items.Add(new MenuItem { Header = empty, IsEnabled = false });
            return mi;
        }

        List<LayoutPreset> SortedLayoutPresets()
        {
            return settings.LayoutPresets.OrderBy(p => p.IsBuiltIn ? 0 : 1).ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// <summary>
        /// Layout menu: new layouts (empty or from a preset: a preset never overwrites a layout you work with),
        /// rename / delete the active layout, store it as a preset, manage presets, export / import files.
        /// </summary>
        void BuildLayoutMenu()
        {
            var m = LayoutMenu;
            m.Items.Clear();
            var l = settings.ActiveLayout;
            m.Items.Add(Item("New empty layout...", () => NewLayout(null), true, "A new layout without widgets; it becomes the active one"));
            m.Items.Add(Tip(Sub("New layout from preset", SortedLayoutPresets().Select(p => Item(p.Name + (p.IsBuiltIn ? "  (built-in)" : ""), () => NewLayout(p)))), "A new layout made from a layout preset (a preset never overwrites a layout you work with)"));
            m.Items.Add(Item("Rename '" + l.Name + "'...", RenameLayout, true, "Give the active layout another name"));
            m.Items.Add(Item("Duplicate '" + l.Name + "'", DuplicateLayout, true, "A copy of the active layout with all its widgets"));
            m.Items.Add(Tip(Sub("Copy '" + l.Name + "' in the style", new[] { Panels.WidgetStyle.Klasse, Panels.WidgetStyle.Focus }.Select(st => Item(st.ToString(), () => DuplicateLayout(st)))),
                "A copy of the active layout with all its widgets in another style; this layout stays as it is"));
            m.Items.Add(Item("Switch automatically..." + (settings.AutoLayout ? "  (on)" : ""), () => { LayoutRulesWindow.Show(Host, settings, overlays); RefreshFooter(); }, true,
                "Rules that choose the layout by session type, number of screens and in / out of the car"));
            m.Items.Add(Item("Delete '" + l.Name + "'", DeleteLayout, settings.Layouts.Count > 1, settings.Layouts.Count > 1 ? null : "The last layout can't be deleted"));
            m.Items.Add(new Separator());
            m.Items.Add(Item("Save as preset...", SaveLayoutAsPreset, true, "Store the active layout (widgets, positions, settings) as a new layout preset"));
            m.Items.Add(Sub("Save to preset", SortedLayoutPresets().Where(p => !p.IsBuiltIn).Select(p => Item(p.Name, () => SaveLayoutToPreset(p)))));
            m.Items.Add(Sub("Manage presets", SortedLayoutPresets().Where(p => !p.IsBuiltIn).Select(p =>
            {
                var pm = new MenuItem { Header = p.Name };
                pm.Items.Add(Item("Rename...", () => RenameLayoutPreset(p)));
                pm.Items.Add(Item("Delete", () => DeleteLayoutPreset(p)));
                return pm;
            })));
            m.Items.Add(new Separator());
            m.Items.Add(Item("Export layout...", ExportLayout, true, "Save layout '" + l.Name + "' with all its widgets and their settings to a file"));
            m.Items.Add(Item("Import layout...", ImportLayout, true, "Add a layout file as a preset (you can also drop files on the window)"));
            Explain(m, new Dictionary<string, string>
            {
                { "Save to preset", "Overwrite one of your layout presets with the active layout" },
                { "Manage presets", "Rename or delete your layout presets" },
            });
        }

        /// <summary>Widget menu (for the selected widget): load a preset into it, store it as a preset, manage presets, files.</summary>
        void BuildWidgetMenu()
        {
            var m = WidgetMenu;
            m.Items.Clear();
            var ws = Selected;
            if (ws == null) { m.Items.Add(new MenuItem { Header = "Select a widget in the list first", IsEnabled = false }); return; }
            var presets = WidgetPresets.OfType(settings, ws);
            m.Items.Add(new MenuItem { Header = ws.Title + "  (" + ws.TypeName + ")", IsEnabled = false });
            m.Items.Add(new Separator());
            m.Items.Add(Sub("Load preset", presets.Select(p => Item(p.Name + (p.IsDefault ? "  (built-in)" : ""), () => { if (WidgetPresets.Load(Host, ws, p)) WidgetPresetsChanged(ws); }))));
            m.Items.Add(Item("Save as preset...", () => { if (WidgetPresets.SaveAs(Host, settings, ws)) WidgetPresetsChanged(ws); }));
            m.Items.Add(Sub("Save to preset", presets.Where(p => !p.IsDefault).Select(p => Item(p.Name, () => { if (WidgetPresets.SaveTo(Host, settings, ws, p)) WidgetPresetsChanged(ws); }))));
            m.Items.Add(Sub("Manage presets", presets.Where(p => !p.IsDefault).Select(p =>
            {
                var pm = new MenuItem { Header = p.Name };
                pm.Items.Add(Item("Rename...", () => { if (WidgetPresets.Rename(Host, settings, p)) WidgetPresetsChanged(ws); }));
                pm.Items.Add(Item("Delete", () => { if (WidgetPresets.Delete(Host, settings, p)) WidgetPresetsChanged(ws); }));
                return pm;
            })));
            m.Items.Add(new Separator());
            m.Items.Add(Item("Export preset...", () => WidgetPresets.Export(Host, ws), true, "Save this widget's settings as a preset file (to share)"));
            m.Items.Add(Item("Import preset...", () => { if (WidgetPresets.Import(Host, settings, ws) != null) WidgetPresetsChanged(ws); }, true, "Add a preset file (and load it into this widget)"));
            Explain(m, new Dictionary<string, string>
            {
                { "Load preset", "Replace the settings of this widget with a preset (its name and position stay)" },
                { "Save as preset...", "Store the settings of this widget as a new preset" },
                { "Save to preset", "Overwrite one of your presets with the settings of this widget" },
                { "Manage presets", "Rename or delete your presets of this widget type" },
            });
        }

        void WidgetPresetsChanged(WidgetSettings ws)
        {
            overlays.Invalidate(ws);
            overlays.ScheduleSave();
            ShowSelected();
        }

        // ---------------------------------------------------------------- layouts (always the current version)

        string shownLayoutId;

        void RefreshLayouts()
        {
            loading = true;
            LayoutBox.ItemsSource = null;
            LayoutBox.ItemsSource = settings.Layouts;
            LayoutBox.SelectedItem = settings.ActiveLayout;
            loading = false;
            DeleteLayoutButton.IsEnabled = settings.Layouts.Count > 1;
            DeleteLayoutButton.ToolTip = settings.Layouts.Count > 1 ? "Delete this layout" : "The last layout can't be deleted";
        }

        /// <summary>A copy of the active layout with all its widgets (new ids, so both can be changed on their own); it becomes active.</summary>
        void DuplicateLayout() { DuplicateLayout(null); }

        /// <param name="style">The style of the widgets in the copy; null = as they are.</param>
        void DuplicateLayout(Panels.WidgetStyle? style)
        {
            var src = settings.ActiveLayout;
            var l = new LayoutConfig { Name = UniqueLayoutName(src.Name + (style.HasValue ? " (" + style + ")" : " (copy)")), PresetId = src.PresetId, Widgets = AppSettings.CloneList(src.Widgets) };
            foreach (var w in l.Widgets)
            {
                w.Id = Defaults.NewId();
                if (style.HasValue) w.SetStyle(style.Value, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            }
            settings.Layouts.Insert(settings.Layouts.IndexOf(src) + 1, l);
            overlays.SwitchLayout(l.Id);
            overlays.SaveNow();
            ShowActiveLayout();
        }

        /// <summary>Shows the widgets of the active layout (after switching, creating or deleting layouts).</summary>
        void ShowActiveLayout()
        {
            shownLayoutId = settings.ActiveLayoutId;
            RefreshLayouts();
            RefreshList();
            if (WidgetList.Items.Count > 0) WidgetList.SelectedIndex = 0;
            else { SettingsHost.Children.Clear(); preview.SetWidget(null); position.SetWidget(null); }
        }

        string UniqueLayoutName(string name)
        {
            string n = name;
            for (int i = 2; settings.Layouts.Any(l => string.Equals(l.Name, n, StringComparison.OrdinalIgnoreCase)); i++) n = name + " (" + i + ")";
            return n;
        }

        /// <summary>A new layout: empty, or a copy of a layout preset. It becomes the active layout.</summary>
        void NewLayout(LayoutPreset from)
        {
            string name = InputDialog.Ask(Host, "New layout", from == null ? "Name of the new, empty layout:" : "Name of the new layout made from preset '" + from.Name + "':",
                UniqueLayoutName(from != null ? from.Name : "Layout " + (settings.Layouts.Count + 1)));
            if (name == null) return;
            var l = new LayoutConfig { Name = UniqueLayoutName(name.Trim()) };
            if (from != null) settings.LoadLayoutPreset(l, from);
            settings.Layouts.Add(l);
            overlays.SwitchLayout(l.Id);
            overlays.SaveNow();
            ShowActiveLayout();
        }

        void RenameLayout()
        {
            var l = settings.ActiveLayout;
            string name = InputDialog.Ask(Host, "Rename layout", "New name for layout '" + l.Name + "':", l.Name);
            if (name == null || name == l.Name) return;
            l.Name = settings.Layouts.Any(x => x != l && string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)) ? UniqueLayoutName(name) : name;
            overlays.ScheduleSave();
            RefreshLayouts();
        }

        void DeleteLayout()
        {
            var l = settings.ActiveLayout;
            if (settings.Layouts.Count < 2) return;
            if (MessageBox.Show(Host, "Delete layout '" + l.Name + "' and its " + l.Widgets.Count + " widgets?\n(Your layout presets stay.)", "vibeRacingOverlays", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            int i = settings.Layouts.IndexOf(l);
            var next = settings.Layouts[i == 0 ? 1 : i - 1];
            overlays.SwitchLayout(next.Id);
            settings.Layouts.Remove(l);
            // deleted on purpose: an update doesn't put "Get started" back (New layout from preset still can)
            if (string.Equals(l.Name.Trim(), Defaults.StartLayoutName, StringComparison.OrdinalIgnoreCase)) settings.StartLayoutDeclined = true;
            overlays.ScheduleSave();
            ShowActiveLayout();
        }

        // ---------------------------------------------------------------- layout presets (saved versions; only loaded into new layouts)

        void SaveLayoutAsPreset()
        {
            var l = settings.ActiveLayout;
            string name = InputDialog.Ask(Host, "Save layout as preset", "Store layout '" + l.Name + "' (all widgets, positions and settings) as a new preset:", settings.UniqueLayoutPresetName(l.Name, null));
            if (name == null) return;
            var p = new LayoutPreset { Name = settings.UniqueLayoutPresetName(name.Trim(), null), Widgets = AppSettings.PresetWidgets(l) };
            settings.LayoutPresets.Add(p);
            l.PresetId = p.Id;
            overlays.SaveNow();
        }

        void SaveLayoutToPreset(LayoutPreset p)
        {
            var l = settings.ActiveLayout;
            if (p == null || p.IsBuiltIn) return;
            if (MessageBox.Show(Host, "Overwrite preset '" + p.Name + "' with layout '" + l.Name + "'?", "vibeRacingOverlays", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            p.Widgets = AppSettings.PresetWidgets(l);
            l.PresetId = p.Id;
            overlays.SaveNow();
        }

        void RenameLayoutPreset(LayoutPreset p)
        {
            if (p == null || p.IsBuiltIn) return;
            string name = InputDialog.Ask(Host, "Rename layout preset", "New name for preset '" + p.Name + "':", p.Name);
            if (name == null || name.Trim() == p.Name) return;
            p.Name = settings.UniqueLayoutPresetName(name.Trim(), p);
            overlays.ScheduleSave();
        }

        void DeleteLayoutPreset(LayoutPreset p)
        {
            if (p == null || p.IsBuiltIn) return;
            if (MessageBox.Show(Host, "Delete layout preset '" + p.Name + "'? Your layouts stay as they are.", "vibeRacingOverlays", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            settings.LayoutPresets.Remove(p);
            foreach (var l in settings.Layouts) if (l.PresetId == p.Id) l.PresetId = null;
            overlays.ScheduleSave();
        }

        // ---------------------------------------------------------------- export / import

        // exported layouts go next to the preset library (Documents\vibeRacingOverlays\layouts)
        static string ExportFolder { get { var d = System.IO.Path.Combine(Core.Exchange.LibraryFolder, "layouts"); System.IO.Directory.CreateDirectory(d); return d; } }

        string AskSavePath(string title, string filter, string fileName)
        {
            var dlg = new Microsoft.Win32.SaveFileDialog { Title = title, Filter = filter, FileName = fileName, InitialDirectory = ExportFolder, AddExtension = true };
            return dlg.ShowDialog(Host) == true ? dlg.FileName : null;
        }

        string AskOpenPath(string title, string filter)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog { Title = title, Filter = filter, InitialDirectory = ExportFolder };
            return dlg.ShowDialog(Host) == true ? dlg.FileName : null;
        }

        void ExportLayout()
        {
            var l = settings.ActiveLayout;
            string path = AskSavePath("Export layout", Core.Exchange.LayoutFilter, Core.Exchange.SafeName(l.Name) + ".vrolayout.json");
            if (path == null) return;
            try { Core.Exchange.ExportLayout(l, path); }
            catch (Exception ex) { MessageBox.Show(Host, "The layout could not be exported:\n" + ex.Message, "vibeRacingOverlays", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        void ImportLayout()
        {
            string path = AskOpenPath("Import layout", Core.Exchange.LayoutFilter);
            if (path != null) ImportFiles(new[] { path });
        }

        /// <summary>
        /// Imports layout files (each as a new layout) and preset / widget files (each as a new preset, loaded into the
        /// selected widget when it's the same type). Used by Import and by dropping files on the window.
        /// </summary>
        public void ImportFiles(IEnumerable<string> paths)
        {
            var report = new List<string>();
            LayoutPreset lastLayout = null;
            WidgetPreset lastPreset = null;
            foreach (var path in paths)
            {
                string name = System.IO.Path.GetFileName(path);
                try
                {
                    string kind = Core.Exchange.Kind(path);
                    if (kind == "layout")
                    {
                        int skipped;
                        var l = Core.Exchange.ImportLayout(path, settings, out skipped);
                        var lp = new LayoutPreset { Name = settings.UniqueLayoutPresetName(l.Name, null), Widgets = l.Widgets };
                        settings.LayoutPresets.Add(lp);
                        lastLayout = lp;
                        report.Add("Layout preset '" + lp.Name + "' (" + lp.Widgets.Count + " widgets" + (skipped > 0 ? ", " + skipped + " of an unknown type skipped" : "") + "): use Layout > New layout from preset");
                    }
                    else if (kind == "preset")
                    {
                        var p = Core.Exchange.ReadPreset(path);
                        if (p == null) { report.Add(name + ": a widget type this version doesn't know"); continue; }
                        p = settings.AddImportedPreset(p);
                        lastPreset = p;
                        report.Add(p.TypeName + " preset '" + p.Name + "'");
                    }
                    else report.Add(name + ": not a vibeRacingOverlays layout, preset or widget file");
                }
                catch (Exception ex) { report.Add(name + ": " + ex.Message); }
            }
            if (lastPreset != null)
            {
                if (Core.PresetLibrary.Current != null) Core.PresetLibrary.Current.Mirror();
                // load it into the selected widget when that's the same type
                var ws = Selected;
                if (ws != null && ws.GetType() == lastPreset.Settings.GetType() && lastLayout == null)
                    SettingsPanel.Load(ws, lastPreset);
            }
            ShowSelected();
            overlays.SaveNow();
            if (report.Count > 0)
                MessageBox.Show(Host, "Imported:\n- " + string.Join("\n- ", report), "vibeRacingOverlays", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        static void SetListName(TextBlock tb, WidgetSettings w)
        {
            tb.Inlines.Clear();
            tb.Inlines.Add(new System.Windows.Documents.Run(w.Title));
            if (!string.Equals(w.Title.Trim(), w.TypeName, StringComparison.OrdinalIgnoreCase))
            {
                var type = new System.Windows.Documents.Run("  " + w.TypeName) { FontSize = 11 };
                type.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "Muted");
                tb.Inlines.Add(type);
            }
            tb.ToolTip = w.TypeName + " widget";
        }

        WidgetSettings Selected
        {
            get { var i = WidgetList.SelectedItem as ListBoxItem; return i != null ? (WidgetSettings)i.Tag : null; }
        }

        void ShowSelected()
        {
            var ws = Selected;
            if (preview != null) preview.SetWidget(ws);
            if (position != null) position.SetWidget(ws);
            if (ws == null) { SettingsHost.Children.Clear(); return; }
            SettingsPanel.Build(SettingsHost, ws, () => overlays.Invalidate(ws), () =>
            {
                foreach (ListBoxItem item in WidgetList.Items)
                    if (item.Tag == ws) SetListName((TextBlock)((DockPanel)item.Content).Children[2], ws);
            });
        }

        void ShowAddMenu()
        {
            var menu = new ContextMenu();
            foreach (var entry in Widget.Catalog)
            {
                var e = entry;
                var mi = new MenuItem { Header = e.Name };
                mi.Click += (s, a) =>
                {
                    var ws = settings.NewWidget(e.Make().GetType());   // Default preset, centre of the main screen
                    Add(ws);
                };
                menu.Items.Add(mi);
            }
            menu.PlacementTarget = AddButton;
            menu.IsOpen = true;
        }

        void Add(WidgetSettings ws)
        {
            settings.Widgets.Add(ws);
            overlays.Sync();
            overlays.ScheduleSave();
            RefreshList();
            WidgetList.SelectedIndex = WidgetList.Items.Count - 1;
        }

        void Duplicate()
        {
            var ws = Selected;
            if (ws == null) return;
            var json = System.Text.Json.JsonSerializer.Serialize<WidgetSettings>(ws);
            var copy = System.Text.Json.JsonSerializer.Deserialize<WidgetSettings>(json);
            copy.Id = Guid.NewGuid().ToString("N").Substring(0, 8);
            copy.Title = ws.Title + " (copy)";
            copy.X += 30; copy.Y += 30;
            copy.Screen = null;   // placed from X/Y, so it doesn't land exactly on top of the original
            Add(copy);
        }

        void Remove()
        {
            var ws = Selected;
            if (ws == null) return;
            if (MessageBox.Show(Host, "Remove widget '" + ws.Title + "'?", "vibeRacingOverlays", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            settings.Widgets.Remove(ws);
            overlays.Sync();
            overlays.ScheduleSave();
            RefreshList();
            if (WidgetList.Items.Count > 0) WidgetList.SelectedIndex = 0; else { SettingsHost.Children.Clear(); preview.SetWidget(null); position.SetWidget(null); }
        }
    }
}
