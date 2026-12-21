using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WindowsISODownloader;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Build and arrange the actual WPF XAML, without showing an interactive
        // window, downloading ISOs, or relying on the CI monitor's resolution.
        var app = new App();
        app.InitializeComponent();
        app.Resources["BannerBrush"] = new SolidColorBrush(Colors.DimGray);
        var window = (MainWindow)Activator.CreateInstance(typeof(MainWindow),
            BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { false }, null)!;
        T Find<T>(string name) where T : FrameworkElement => (T)window.FindName(name);
        var viewport = Find<ViewportFitDecorator>("MainViewport");
        var header = Find<Grid>("HeaderGrid");
        var selection = Find<Grid>("SelectionGrid");
        var product = Find<ComboBox>("ProductCombo");
        var version = Find<ComboBox>("VersionCombo");
        var result = Find<Border>("ResultPanel");
        var hash = Find<TextBox>("HashValue");
        var expected = Find<TextBox>("ExpectedHash");
        var compare = Find<Button>("HashCompareButton");
        var banner = Find<Border>("SiteBanner");
        var footer = Find<Grid>("FooterGrid");
        Find<TextBlock>("SubtitleText").Text = "Ürün, sürüm, mimari ve dili seçerek indirin.";
        Find<TextBlock>("DetailsText").Text = "6371 MB / 8289 MB  •  37,8 MB/s  •  Kalan: 00:00:50";
        Find<TextBlock>("HashHint").Text = "SHA-256: hesaplanan değer; güvenilir kaynaktaki değerle karşılaştırın.";
        Find<TextBlock>("ExpectedHashLabel").Text = "Beklenen SHA-256 (isteğe bağlı)";
        hash.Text = expected.Text = new string('A', 64);
        // Detach from Window sizing: test precise client-area DIPs, including
        // virtual 125%, 150%, 200% DPI resolutions.
        window.Content = null;

        Rect Bounds(FrameworkElement e) => e.TransformToAncestor(viewport)
            .TransformBounds(new Rect(new Point(0, 0), e.RenderSize));
        void Ensure(bool condition, string detail) { if (!condition) throw new InvalidOperationException(detail); }

        int count = 0;
        foreach (bool completed in new[] { false, true })
        {
            result.Visibility = completed ? Visibility.Visible : Visibility.Collapsed;
            foreach (var (width, height) in new[] {
                         (1280d, 655d), (1920d, 980d), (900d, 430d), (720d, 420d),
                         (1280d, 930d), (625d, 450d), (1900d, 420d), (1500d, 800d),
                         (1024d, 560d), (1280d, 655d) })
            {
                // Width and height vary repeatedly in both directions, with
                // and without the completed-download result panel.
                var size = new Size(width, height);
                viewport.Measure(size);
                viewport.Arrange(new Rect(new Point(0, 0), size));
                viewport.UpdateLayout();
                var matrix = ((UIElement)viewport.Child).RenderTransform.Value;
                Ensure(matrix.M11 > 0 && Math.Abs(matrix.M11 - matrix.M22) < 1e-6, "Nonuniform scaling");
                var elements = new List<FrameworkElement> { header, selection, product, version, banner, footer };
                if (completed) elements.AddRange(new FrameworkElement[] { result, hash, expected, compare });
                foreach (var el in elements)
                {
                    var r = Bounds(el);
                    Ensure(r.Width > 0 && r.Height > 0 && r.Left >= -1.5 && r.Top >= -1.5 &&
                           r.Right <= width + 1.5 && r.Bottom <= height + 1.5,
                           $"Clipping at {width}x{height}: {el.Name} {r}");
                    count++;
                }
                var b = Bounds(banner);
                var f = Bounds(footer);
                Ensure(f.Top >= b.Bottom - 1.5 && f.Top - b.Bottom <= 20 * matrix.M11 + 2,
                    "Footer has an elastic gap or overlaps the banner");
                Ensure(Math.Abs(Bounds(product).Left - Bounds(version).Left) <= 1.5, "Selection controls misaligned");
                if (completed)
                {
                    var e = Bounds(expected);
                    var c = Bounds(compare);
                    Ensure(Math.Abs(e.Top - c.Top) <= 1.5 && Math.Abs(e.Height - c.Height) <= 1.5, "Hash and comparison button mismatch");
                }
            }
        }
        Console.WriteLine($"PASS: {count} actual WPF element-bounds checks across resized client areas.");
        app.Shutdown();
    }
}
