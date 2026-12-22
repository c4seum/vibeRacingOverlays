using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace vibeRacingOverlays.App.Rendering
{
    /// <summary>
    /// The text settings of every surface that shows a widget: overlay window, preview, snapshots. Animated hinting:
    /// WPF's normal hinting fits letters to whole pixels in height, which turns curves into steps; without it the text
    /// is as soft as in a browser (user's choice, 2026-12-22, for all widgets). Grayscale: no coloured edges.
    /// </summary>
    public static class SoftText
    {
        public static void Apply(DependencyObject element)
        {
            TextOptions.SetTextFormattingMode(element, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(element, TextRenderingMode.Grayscale);
            TextOptions.SetTextHintingMode(element, TextHintingMode.Animated);
        }
    }

    /// <summary>Draws a widget's display list on a "track-like" backdrop (editor preview, PNG snapshots).</summary>
    public static class PreviewRenderer
    {
        static readonly Brush Backdrop = Frozen(new LinearGradientBrush(Color.FromRgb(0x4E, 0x5C, 0x52), Color.FromRgb(0x33, 0x3B, 0x36), 90));

        static Brush Frozen(Brush b) { b.Freeze(); return b; }

        public static void Draw(DrawingContext dc, WpfRenderer renderer, DisplayList dl, double scale, double pad, double width, double height)
        {
            dc.DrawRoundedRectangle(Backdrop, null, new Rect(0, 0, width, height), 6, 6);
            dc.PushTransform(new TranslateTransform(pad, pad));
            dc.PushTransform(new ScaleTransform(scale, scale));
            renderer.Render(dc, dl);
            dc.Pop();
            dc.Pop();
        }

        /// <summary>The overlay windows use Display; --font-samples can compare.</summary>
        public static TextFormattingMode VisualMode = TextFormattingMode.Display;

        /// <summary>An element that shows one drawing. Text options only work through an element: on a bare visual WPF ignores them.</summary>
        sealed class Host : FrameworkElement
        {
            readonly DrawingVisual visual;
            public Host(DrawingVisual v) { visual = v; AddVisualChild(v); }
            protected override int VisualChildrenCount { get { return 1; } }
            protected override Visual GetVisualChild(int index) { return visual; }
        }

        public static RenderTargetBitmap ToBitmap(DisplayList dl, string font, double pad)
        {
            int w = (int)Math.Ceiling(dl.Width + pad * 2), h = (int)Math.Ceiling(dl.Height + pad * 2);
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen()) Draw(dc, new WpfRenderer(font), dl, 1, pad, w, h);
            var bmp = new RenderTargetBitmap(Math.Max(1, w), Math.Max(1, h), 96, 96, PixelFormats.Pbgra32);
            // the same text settings as the overlay windows, so snapshots look like the real widgets
            var host = new Host(visual) { Width = w, Height = h };
            SoftText.Apply(host);
            TextOptions.SetTextFormattingMode(host, VisualMode);
            host.Measure(new Size(w, h));
            host.Arrange(new Rect(0, 0, w, h));
            host.UpdateLayout();
            bmp.Render(host);
            return bmp;
        }
    }
}
