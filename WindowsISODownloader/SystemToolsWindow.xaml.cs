using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using Microsoft.Win32;

namespace WindowsISODownloader;

public partial class SystemToolsWindow : Window
{
    private CancellationTokenSource? _work;
    private string? _isoPath;
    private bool _canCancel;
    private static string T(string tr, string en) => App.Language == "en" ? en : tr;

    public SystemToolsWindow()
    {
        InitializeComponent(); App.AttachTitleBarTheme(this);
        AdaptiveWindow.Attach(this, initialWidth: 900, initialHeight: 700, minimumWidth: 540, minimumHeight: 420, centerOwner: true);
        Title = Heading.Text = T("ISO ve sistem araçları", "ISO and system tools");
        IsoTab.Header = T("ISO analizi", "ISO analysis"); CompatibilityTab.Header = T("Windows 11 uyumluluk", "Windows 11 compatibility");
        IsoHint.Text = T("ISO içindeki Windows kurulum imajını salt okunur açarak sürüm, Build, mimari ve dil bilgilerini okuyun. Medyadan hiçbir dosya çalıştırılmaz.", "Read version, build, architecture and language from the installation image in a read-only ISO. No media executables are run.");
        AnalyzeButton.Content = T("ISO seç ve analiz et", "Select and analyze ISO"); IsoHashButton.Content = T("SHA-256 hesapla", "Calculate SHA-256");
        CompatibilityHint.Text = T("Bilgisayarınızın Windows 11 gereksinimlerini karşılayıp karşılamadığını inceleyin.", "Check your PC against Windows 11 requirements.");
        CompatibilityEmpty.Text = T("Sonuçları görmek için Bilgisayarımı kontrol et düğmesine tıklayın.", "Select Check my PC to view results.");
        HardwareNameHeader.Text = T("Donanım", "Component");
        HardwareValueHeader.Text = T("Bilgisayarınız", "Your PC");
        HardwareMinimumHeader.Text = T("Minimum gereksinim", "Minimum requirement");
        HardwareStatusHeader.Text = T("Durum", "Status");
        CompatibilityNote.Text = T("İşlemci modeli, grafik ve ekran ayrıca doğrulanmalıdır. Diskteki boş alan ve yükseltme koşulları sürüme göre değişebilir. Kesin değerlendirme için Microsoft PC Health Check kullanın.", "Verify the approved CPU model, graphics and display separately. Free space and upgrade conditions can vary. Use Microsoft PC Health Check for a definitive assessment.");
        CheckButton.Content = T("Bilgisayarımı kontrol et", "Check my PC"); RequirementsButton.Content = T("Microsoft gereksinimleri", "Microsoft requirements");
        CancelWorkButton.Content = T("İptal", "Cancel");
        Closing += (_, e) =>
        {
            if (_work != null) { e.Cancel = true; Status.Text = T("Önce etkin işlemin tamamlanmasını bekleyin.", "Wait for the active operation to finish."); }
        };
    }

    private async Task RunAsync(Func<CancellationToken, Task> action, bool cancellable, string status)
    {
        if (_work != null) return;
        using var work = new CancellationTokenSource(); _work = work; _canCancel = cancellable;
        CancelWorkButton.IsEnabled = cancellable; ToolsTabs.IsEnabled = false; Status.Text = status;
        try { await action(work.Token); }
        catch (OperationCanceledException) { Status.Text = T("İşlem iptal edildi.", "Operation cancelled."); }
        catch (Exception ex)
        {
            Status.Text = T("İşlem tamamlanamadı: ", "Operation failed: ") + ex.Message;
        }
        finally { _work = null; _canCancel = false; ToolsTabs.IsEnabled = true; CancelWorkButton.IsEnabled = false; }
    }
    private void CancelWork_Click(object sender, RoutedEventArgs e) { if (_canCancel) _work?.Cancel(); }

    private string? PickIso()
    {
        var dialog = new OpenFileDialog { Filter = "ISO (*.iso)|*.iso", CheckFileExists = true, Multiselect = false };
        return dialog.ShowDialog(this) == true ? dialog.FileName : null;
    }
    private async void Analyze_Click(object sender, RoutedEventArgs e)
    {
        if (PickIso() is string path) await AnalyzeAsync(path);
    }
    private async Task AnalyzeAsync(string path)
    {
        IsoTab.IsSelected = true; _isoPath = path;
        IsoOutput.Text = path + "\n" + T("Kurulum imajı okunuyor…", "Reading installation image…");
        await RunAsync(async _ =>
        {
            var (container, editions) = await IsoMetadata.AnalyzeAsync(path);
            var text = new StringBuilder().AppendLine(path).AppendLine(T("Kaynak: ", "Source: ") + container)
                .AppendLine(T("Boyut: ", "Size: ") + $"{new FileInfo(path).Length / 1073741824d:F2} GiB").AppendLine();
            string Known(string? value) => string.IsNullOrWhiteSpace(value) ? T("Bilinmiyor", "Unknown") : value;
            foreach (var image in editions)
            {
                text.AppendLine($"#{image.Index} · {Known(image.Name)}");
                text.AppendLine(T("Edisyon: ", "Edition: ") + Known(image.Edition));
                text.AppendLine(T("Sürüm / Build: ", "Version / build: ") + $"{Known(image.Version)} / {Known(image.Build)}");
                text.AppendLine(T("Mimari: ", "Architecture: ") + Known(image.Architecture));
                text.AppendLine(T("Diller: ", "Languages: ") + Known(image.Languages));
                text.AppendLine(T("Varsayılan dil: ", "Default language: ") + Known(image.DefaultLanguage));
                if (!string.IsNullOrWhiteSpace(image.ServicePackBuild)) text.AppendLine("SPBUILD: " + image.ServicePackBuild);
                text.AppendLine();
            }
            IsoOutput.Text = text.ToString();
            Status.Text = T("ISO analizi tamamlandı. Bilgiler doğrudan kurulum imajından okundu.", "ISO analysis complete. Data was read from the installation image.");
        }, false, T("ISO salt okunur analiz ediliyor…", "Analyzing read-only ISO…"));
    }
    private async void IsoHash_Click(object sender, RoutedEventArgs e)
    {
        string? path = _isoPath ?? PickIso();
        if (path == null) return; _isoPath = path;
        await RunAsync(async token =>
        {
            await using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024, true);
            var hash = Convert.ToHexString(await SHA256.HashDataAsync(file, token));
            IsoOutput.AppendText("\nSHA-256 · " + path + "\n" + hash + "\n");
            Status.Text = T("SHA-256 hesaplandı; güvenilir yayıncı değeriyle karşılaştırın.", "SHA-256 calculated; compare with a trusted publisher value.");
        }, true, T("SHA-256 hesaplanıyor…", "Calculating SHA-256…"));
    }
    private async void Check_Click(object sender, RoutedEventArgs e)
    {
        HardwareRows.ItemsSource = null;
        CompatibilityResults.Visibility = Visibility.Collapsed;
        CompatibilityEmpty.Visibility = Visibility.Visible;
        CompatibilityEmpty.Text = T("Donanım bilgileri okunuyor…", "Reading hardware details…");
        await RunAsync(async _ =>
        {
            var hardware = await SystemCompatibility.ReadAsync();
            ShowCompatibilityResults(hardware);
            Status.Text = T("Ön kontrol tamamlandı.", "Pre-check complete.");
        }, false, T("Donanım bilgileri okunuyor…", "Reading hardware details…"));
        if (CompatibilityResults.Visibility != Visibility.Visible)
            CompatibilityEmpty.Text = T("Donanım bilgileri okunamadı. Aşağıdaki durum mesajını kontrol edip yeniden deneyin.", "Hardware details unavailable. Check the status below and retry.");
    }
    internal void ShowCompatibilityResults(HardwareSnapshot hardware)
    {
        var rows = SystemCompatibility.BuildRows(hardware, App.Language == "en");
        int pass = rows.Count(x => x.State == CheckState.Pass);
        int fail = rows.Count(x => x.State == CheckState.Fail);
        int review = rows.Count(x => x.State == CheckState.Review);
        HardwareRows.ItemsSource = rows;
        CompatibilitySummary.Text = fail > 0
            ? T("Bazı gereksinimler karşılanmıyor.", "Some requirements are not met.")
            : review > 0 ? T("Ön kontrol tamamlandı; ek doğrulama gerekli.", "Pre-check complete; additional verification required.")
            : T("Ölçülen donanım gereksinimleri karşılanıyor.", "Measured hardware requirements are met.");
        PassSummary.Text = T($"{pass} karşılıyor", $"{pass} passed");
        FailSummary.Text = T($"{fail} karşılamıyor", $"{fail} failed");
        ReviewSummary.Text = T($"{review} kontrol gerekli", $"{review} need review");
        CompatibilityEmpty.Visibility = Visibility.Collapsed;
        CompatibilityResults.Visibility = Visibility.Visible;
    }
    private void Requirements_Click(object sender, RoutedEventArgs e) => OpenLink("https://support.microsoft.com/en-us/windows/experience/compatibility/windows-11-system-requirements");
    private void OpenLink(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch (Exception ex) { Status.Text = ex.Message; }
    }
}
