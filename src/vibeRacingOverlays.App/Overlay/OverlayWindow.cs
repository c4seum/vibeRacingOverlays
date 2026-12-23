using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.Rendering;
using vibeRacingOverlays.App.Widgets;
using vibeRacingOverlays.Data.Model;

namespace vibeRacingOverlays.App.Overlay
{
    /// <summary>
    /// A transparent, topmost, click-through window that shows one widget.
    /// Redraws only when the widget's display list changed.
    /// </summary>
    public sealed class OverlayWindow : Window
    {
        sealed class Surface : FrameworkElement
        {
            public readonly DrawingVisual Visual = new DrawingVisual();
            public Surface() { AddVisualChild(Visual); }
            protected override int VisualChildrenCount { get { return 1; } }
            protected override Visual GetVisualChild(int index) { return Visual; }
        }

        readonly Surface surface = new Surface();
        readonly WpfRenderer renderer;
        DisplayList current = new DisplayList();
        DisplayList next = new DisplayList();
        IntPtr hwnd;
        bool editMode;
        bool forceRedraw = true;
        bool sized;      // drawn at least once, so the size (needed for anchoring) is known
        bool dragging;
        DateTime nextFrame = DateTime.MinValue;

        public Widget Widget { get; private set; }
        public event Action<OverlayWindow> Moved;
        /// <summary>Clicked in edit mode (the main window selects it).</summary>
        public event Action<OverlayWindow> Grabbed;
        /// <summary>Set by the manager: snap settings and the rectangles of the other visible widgets.</summary>
        public AppSettings Snapping;
        internal Func<OverlayWindow, IEnumerable<Native.RECT>> SnapTargets;

        public OverlayWindow(Widget widget, string font)
        {
            Widget = widget;
            renderer = new WpfRenderer(font);
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.Manual;
            Title = Core.BuildInfo.AppName + " - " + widget.Settings.Title;
            Left = widget.Settings.X;
            Top = widget.Settings.Y;
            Width = 10; Height = 10;
            Content = surface;
            SoftText.Apply(this);
            SoftText.Apply(surface);
            RenderOptions.SetEdgeMode(surface, EdgeMode.Unspecified);

            MouseLeftButtonDown += (s, e) =>
            {
                if (!editMode) return;
                if (Grabbed != null) Grabbed(this);
                if (Widget.Settings.Locked) return;
                if (StartResize(EdgesAt(e.GetPosition(this)))) { e.Handled = true; return; }
                dragging = true;
                try { DragMove(); } finally { dragging = false; }
                SavePosition();
            };
            MouseWheel += OnWheel;
            MouseMove += (s, e) =>
            {
                if (resizing) Resize();
                else Cursor = editMode && !Widget.Settings.Locked ? CursorOf(EdgesAt(e.GetPosition(this))) : null;
            };
            MouseLeftButtonUp += (s, e) => { if (resizing) ReleaseMouseCapture(); };
            LostMouseCapture += (s, e) => EndResize();
        }

        // ---------------------------------------------------------------- resizing by the edges (the styles Klasse and Focus)

        [Flags] enum Edges { None = 0, Left = 1, Top = 2, Right = 4, Bottom = 8 }

        bool resizing, resized;
        Edges grip;
        Native.POINT grabbedAt;
        Native.RECT before;        // the window at the start: the opposite edges stay where they are
        int boxWidth, boxHeight;   // the box at the start; can be higher than the window (fewer cars than rows)

        /// <summary>The edges near this point; corners give two. Classic widgets have no size of their own to drag.</summary>
        Edges EdgesAt(Point p)
        {
            if (Widget.Settings.IsClassic || Widget.Size == null) return Edges.None;
            const double Grip = 9;
            var e = Edges.None;
            if (p.X < Grip) e |= Edges.Left; else if (p.X > ActualWidth - Grip) e |= Edges.Right;
            if (p.Y < Grip) e |= Edges.Top; else if (p.Y > ActualHeight - Grip) e |= Edges.Bottom;
            return e;
        }

        static Cursor CursorOf(Edges e)
        {
            switch (e)
            {
                case Edges.None: return null;
                case Edges.Left: case Edges.Right: return Cursors.SizeWE;
                case Edges.Top: case Edges.Bottom: return Cursors.SizeNS;
                case Edges.Left | Edges.Top: case Edges.Right | Edges.Bottom: return Cursors.SizeNWSE;
                default: return Cursors.SizeNESW;
            }
        }

        bool StartResize(Edges e)
        {
            if (e == Edges.None || !Native.GetWindowRect(hwnd, out before) || !Native.GetCursorPos(out grabbedAt) || !CaptureMouse()) return false;
            grip = e;
            boxWidth = Widget.Size.Width;
            boxHeight = Widget.Size.Height;
            resizing = true;
            resized = false;
            return true;
        }

        /// <summary>The dragged edges follow the mouse (and snap); the content says how small the widget can get.</summary>
        void Resize()
        {
            Native.POINT p;
            if (!Native.GetCursorPos(out p)) return;
            int dx = p.X - grabbedAt.X, dy = p.Y - grabbedAt.Y;
            if (!resized && Math.Abs(dx) < 3 && Math.Abs(dy) < 3) return;   // a click on the edge isn't a resize
            var r = before;
            if ((grip & Edges.Left) != 0) r.Left += dx;
            if ((grip & Edges.Right) != 0) r.Right += dx;
            if ((grip & Edges.Top) != 0) r.Top += dy;
            if ((grip & Edges.Bottom) != 0) r.Bottom += dy;
            if (Snapping != null && Snapping.SnapEnabled && (Keyboard.Modifiers & ModifierKeys.Shift) == 0)
            {
                var screen = Placement.At(Placement.Monitors(), p.X, p.Y).Bounds;
                var others = SnapTargets != null ? SnapTargets(this) : Enumerable.Empty<Native.RECT>();
                Placement.SnapEdges(ref r, (grip & Edges.Left) != 0, (grip & Edges.Top) != 0, (grip & Edges.Right) != 0, (grip & Edges.Bottom) != 0,
                    screen, others, Math.Max(1, Snapping.SnapDistance), Math.Max(0, Snapping.SnapMargin));
            }
            int maxWidth, maxHeight;
            Placement.MaxSize(out maxWidth, out maxHeight);
            int w = Math.Max(20, Math.Min(maxWidth, boxWidth + r.Width - before.Width)), h = Math.Max(20, Math.Min(maxHeight, boxHeight + r.Height - before.Height));
            var ws = Widget.Settings;
            if (ws.KeepProportions || (Keyboard.Modifiers & ModifierKeys.Control) != 0)
            {
                // a side edge decides by its own direction, a corner by the direction that changed most
                double fw = w / (double)boxWidth, fh = h / (double)boxHeight;
                bool wide = (grip & (Edges.Top | Edges.Bottom)) == 0 || (grip & (Edges.Left | Edges.Right)) != 0 && Math.Abs(fw - 1) >= Math.Abs(fh - 1);
                double f = Math.Min(wide ? fw : fh, Math.Min(maxWidth / (double)boxWidth, maxHeight / (double)boxHeight));
                w = (int)Math.Round(boxWidth * f);
                h = (int)Math.Round(boxHeight * f);
            }
            if (resized && ws.Width == w && ws.Height == h) return;
            resized = true;
            ws.SizeMode = Panels.SizeMode.Own;
            ws.Width = w;
            ws.Height = h;
            forceRedraw = true;
        }

        void EndResize()
        {
            if (!resizing) return;
            resizing = false;
            if (!resized) return;
            settle = true;   // the last size is drawn first (Tick), then remembered
            forceRedraw = true;
        }

        bool settle;

        /// <summary>After resizing: a box that was too small has grown to the smallest size, that is the size to remember.</summary>
        void Settle()
        {
            settle = false;
            if (Widget.Size == null) return;
            Widget.Settings.Width = Widget.Size.Width;
            Widget.Settings.Height = Widget.Size.Height;
            SavePosition();
        }

        /// <summary>While an edge is dragged the opposite edge stays where it was.</summary>
        void KeepOppositeEdge()
        {
            double w, h;
            PixelSize(out w, out h);
            int x = (grip & Edges.Left) != 0 ? before.Right - (int)w : before.Left, y = (grip & Edges.Top) != 0 ? before.Bottom - (int)h : before.Top;
            Native.SetWindowPos(hwnd, IntPtr.Zero, x, y, 0, 0, Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            hwnd = new WindowInteropHelper(this).Handle;
            var source = HwndSource.FromHwnd(hwnd);
            source.AddHook(WndProc);
            // drawn by the processor: a transparent window ends up in normal memory anyway, and the graphics card is what
            // iRacing is short of. All widgets together: 4.9% less FPS drawn by the card, 1.1% this way (DEVELOPMENT.md)
            source.CompositionTarget.RenderMode = RenderMode.SoftwareOnly;
            ApplyExStyle();
        }

        /// <summary>Snapping while dragging: Windows asks where to put the window (WM_MOVING); Shift = no snapping.</summary>
        IntPtr WndProc(IntPtr h, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == Native.WM_MOVING && dragging && Snapping != null && Snapping.SnapEnabled && (Keyboard.Modifiers & ModifierKeys.Shift) == 0)
            {
                var r = System.Runtime.InteropServices.Marshal.PtrToStructure<Native.RECT>(lParam);
                var screen = Placement.At(Placement.Monitors(), (r.Left + r.Right) / 2.0, (r.Top + r.Bottom) / 2.0).Bounds;
                var others = SnapTargets != null ? SnapTargets(this) : Enumerable.Empty<Native.RECT>();
                Placement.Snap(ref r, screen, others, Math.Max(1, Snapping.SnapDistance), Math.Max(0, Snapping.SnapMargin));
                System.Runtime.InteropServices.Marshal.StructureToPtr(r, lParam, false);
                handled = true;
                return new IntPtr(1);
            }
            return IntPtr.Zero;
        }

        public void SetFont(string font) { renderer.SetFont(font); forceRedraw = true; }

        public void SetEditMode(bool on)
        {
            editMode = on;
            ApplyExStyle();
            forceRedraw = true;
        }

        void ApplyExStyle()
        {
            if (hwnd == IntPtr.Zero) return;
            int ex = Native.GetWindowLong(hwnd, Native.GWL_EXSTYLE);
            ex |= Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | Native.WS_EX_LAYERED;
            if (editMode) ex &= ~Native.WS_EX_TRANSPARENT; else ex |= Native.WS_EX_TRANSPARENT; // click-through when locked
            Native.SetWindowLong(hwnd, Native.GWL_EXSTYLE, ex);
        }

        /// <summary>Puts the widget on top of all always-on-top windows (only while iRacing is in front, see OverlayManager).</summary>
        public void BringToTop()
        {
            if (hwnd != IntPtr.Zero)
                Native.SetWindowPos(hwnd, Native.HWND_TOPMOST, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
        }

        /// <summary>
        /// A visible window of another app that lies over this widget (Zero = none). Only those are a reason to bring
        /// the widget back on top: lifting it every time shuffled overlapping widgets.
        /// </summary>
        static readonly string OwnName = IRacingWindow.ProcessName((uint)Environment.ProcessId);

        public IntPtr CoveringWindow()
        {
            Native.RECT me;
            if (hwnd == IntPtr.Zero || !Native.GetWindowRect(hwnd, out me)) return IntPtr.Zero;
            uint own = (uint)Environment.ProcessId;
            // only the windows above this one in the z-order (a few topmost windows at most)
            for (IntPtr h = Native.GetWindow(hwnd, Native.GW_HWNDPREV); h != IntPtr.Zero; h = Native.GetWindow(h, Native.GW_HWNDPREV))
            {
                uint pid;
                Native.RECT r;
                if (!Native.IsWindowVisible(h)) continue;
                Native.GetWindowThreadProcessId(h, out pid);
                // widgets of another copy of this app (DEV next to the release) aren't a reason: both would keep lifting
                if (pid == own || IRacingWindow.ProcessName(pid) == OwnName || !Native.GetWindowRect(h, out r)) continue;
                if (r.Left < me.Right && me.Left < r.Right && r.Top < me.Bottom && me.Top < r.Bottom) return h;
            }
            return IntPtr.Zero;
        }

        void OnWheel(object sender, MouseWheelEventArgs e)
        {
            if (!editMode || Widget.Settings.Locked) return;
            var st = Widget.Settings;
            if (st.IsClassic) st.Scale = Math.Round(Math.Max(0.5, Math.Min(3, st.Scale + (e.Delta > 0 ? 0.05 : -0.05))), 2);
            else if (st.SizeMode == Panels.SizeMode.Fit) st.TextSize = Math.Max(11, Math.Min(40, Math.Round(st.TextSize) + (e.Delta > 0 ? 1 : -1)));
            else if (Widget.Size != null)
            {
                int maxWidth, maxHeight;
                Placement.MaxSize(out maxWidth, out maxHeight);
                double f = e.Delta > 0 ? Math.Min(1.05, Math.Min(maxWidth / (double)Widget.Size.Width, maxHeight / (double)Widget.Size.Height)) : 1 / 1.05;
                st.Width = Math.Max(Widget.Size.MinWidth, (int)Math.Round(Widget.Size.Width * f));
                st.Height = Math.Max(Widget.Size.MinHeight, (int)Math.Round(Widget.Size.Height * f));
            }
            forceRedraw = true;
            Moved?.Invoke(this);
        }

        /// <summary>After dragging: the widget keeps its anchor; screen and offsets follow the new position.</summary>
        void SavePosition()
        {
            Native.RECT r;
            if (hwnd == IntPtr.Zero || !Native.GetWindowRect(hwnd, out r)) return;
            var ws = Widget.Settings;
            var mon = Placement.At(Placement.Monitors(), (r.Left + r.Right) / 2.0, (r.Top + r.Bottom) / 2.0);
            ws.Screen = mon.Label;
            Placement.ToOffsets(ws, mon.Bounds, r.Left, r.Top, r.Width, r.Height);
            ws.X = r.Left;
            ws.Y = r.Top;
            Moved?.Invoke(this);
        }

        public void Invalidate() { forceRedraw = true; }

        /// <summary>Window size in screen pixels (Width/Height are device independent units).</summary>
        void PixelSize(out double w, out double h)
        {
            var dpi = VisualTreeHelper.GetDpi(this);
            w = Math.Round(Width * dpi.DpiScaleX);
            h = Math.Round(Height * dpi.DpiScaleY);
        }

        /// <summary>
        /// Puts the window where its anchor, screen and offsets say. Widgets without a screen yet (older
        /// settings, new or duplicated widgets) get one, plus offsets, from their X/Y.
        /// A saved screen that isn't there (e.g. a laptop without the other monitors) falls back to the main screen.
        /// </summary>
        public void ApplyPosition()
        {
            if (hwnd == IntPtr.Zero || !sized) return;
            var ws = Widget.Settings;
            var monitors = Placement.Monitors();
            double w, h, x, y;
            PixelSize(out w, out h);
            Placement.Monitor mon;
            if (ws.Screen == null)
            {
                mon = Placement.At(monitors, ws.X + w / 2, ws.Y + h / 2);
                ws.Screen = mon.Label;
                Placement.ToOffsets(ws, mon.Bounds, ws.X, ws.Y, w, h);
                Moved?.Invoke(this);
            }
            else mon = Placement.Find(monitors, ws.Screen) ?? monitors.FirstOrDefault(m => m.Primary) ?? monitors[0];
            Placement.ToPosition(ws, mon.Bounds, w, h, out x, out y);
            ws.X = x;
            ws.Y = y;
            Native.SetWindowPos(hwnd, IntPtr.Zero, (int)x, (int)y, 0, 0, Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
        }

        /// <summary>Called by the manager's timer. Respects the widget's own refresh rate.</summary>
        public void Tick(RaceSnapshot snap, DateTime now)
        {
            if (!forceRedraw && now < (Widget.ExactRefresh ? nextFrame.AddMilliseconds(-8) : nextFrame)) return;
            nextFrame = now.AddSeconds(1.0 / Math.Max(1, Widget.Settings.RefreshHz));

            var dpi = VisualTreeHelper.GetDpi(this);
            Widget.Px = (float)dpi.PixelsPerDip;
            next.Clear();
            try { Widget.Paint(next, snap); }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine("Widget draw: " + ex); }

            if (editMode) DrawEditFrame(next);

            if (!forceRedraw && next.SameAs(current)) return;
            forceRedraw = false;
            var tmp = current; current = next; next = tmp;

            // Classic counts in WPF's units and is scaled; the other styles are laid out in screen pixels
            bool classic = Widget.Settings.IsClassic;
            double scale = classic ? Widget.Settings.Scale : 1 / dpi.PixelsPerDip, slack = classic ? 0.5 : 0.01;
            double w = Math.Max(10, classic ? Math.Ceiling(current.Width * scale) : current.Width * scale), h = Math.Max(10, classic ? Math.Ceiling(current.Height * scale) : current.Height * scale);
            bool changed = !sized || Math.Abs(Width - w) > slack || Math.Abs(Height - h) > slack;
            if (Math.Abs(Width - w) > slack) Width = w;
            if (Math.Abs(Height - h) > slack) Height = h;
            sized = true;
            // anchored widgets grow away from their anchor (e.g. bottom right grows up and to the left)
            if (changed && (resizing || settle)) KeepOppositeEdge();
            else if (changed && !dragging) ApplyPosition();

            renderer.SetDpi(dpi.PixelsPerDip, scale);
            using (var dc = surface.Visual.RenderOpen())
            {
                dc.PushTransform(new ScaleTransform(scale, scale));
                renderer.Render(dc, current);
                dc.Pop();
            }
            if (settle && !resizing) Settle();
        }

        void DrawEditFrame(DisplayList dl)
        {
            if (dl.Width < 40) { dl.Width = 260; dl.Height = Math.Max(dl.Height, 60); }
            float w = dl.Width, h = dl.Height;
            bool locked = Widget.Settings.Locked;
            uint border = locked ? 0xFF8A8F96u : 0xFF2F8CFFu;
            // translucent fill so empty overlays can still be grabbed, plus a border and a label (grey = locked)
            dl.Ops.Insert(0, new DrawOp(OpKind.Rect, 0, 0, w, h, locked ? 0x30808080u : 0x302080FFu));
            if (dl.ClipCount > 0) dl.ClipCount++;   // the widget's own ops moved one place: keep clipping all of them
            dl.Rect(0, 0, w, 2, border);
            dl.Rect(0, h - 2, w, 2, border);
            dl.Rect(0, 0, 2, h, border);
            dl.Rect(w - 2, 0, 2, h, border);
            var size = Widget.Size;
            string sizeText = size == null ? (int)Math.Round(Widget.Settings.Scale * 100) + "%"
                : Widget.Settings.SizeMode == Panels.SizeMode.Own ? size.Width + " × " + size.Height : "text " + Math.Round(size.TextSize, 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + " px";
            string label = Widget.Settings.Title + "  " + sizeText + (locked ? "  LOCKED" : "");
            dl.Rect(0, 0, Math.Min(w, 8 + label.Length * 7.5f), 18, locked ? 0xE0707780u : 0xE02F8CFFu);
            dl.Text(4, 0, w - 8, 18, label, 12, 0xFFFFFFFF);
        }
    }
}
