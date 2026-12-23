using System.Windows;
using System.Windows.Media.Imaging;
using vibeRacingOverlays.App.Core;
using vibeRacingOverlays.App.UI;

namespace vibeRacingOverlays.App
{
    /// <summary>The window of the app: the editor and nothing else.</summary>
    public sealed class MainWindow : Window
    {
        const double Chrome = 16;   // resize borders of a normal window
        public readonly Editor Editor;

        public MainWindow(Editor editor)
        {
            Editor = editor;
            Title = BuildInfo.AppName + " " + BuildInfo.Version;
            Icon = BitmapFrame.Create(new Uri(BuildInfo.Resources + "app.ico"));
            Width = 1480;
            Height = 900;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            UseLayoutRounding = true;
            SetResourceReference(BackgroundProperty, "Bg");
            Content = editor;
            Fit();
            editor.NeedsChanged += Fit;
        }

        /// <summary>The window can't get smaller than its content (limited to the screen, e.g. a laptop at 150% scaling).</summary>
        void Fit()
        {
            var work = SystemParameters.WorkArea;
            MinWidth = Math.Min(Editor.NeedWidth + Chrome, work.Width);
            MinHeight = Math.Min(Editor.NeedHeight, work.Height);
            double target = Math.Min(Math.Max(MinWidth, Editor.LikeWidth), work.Width - 40);
            if (WindowState != WindowState.Normal || Width >= target) return;
            Width = target;
            Left = Math.Max(work.Left, Math.Min(Left, work.Right - Width));
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            ThemeManager.ApplyTitleBar(this);
        }
    }
}
