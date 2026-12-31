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
        AdaptiveWindow.Attach(this, initialWidth: 1100, initialHeight: 760, minimumWidth: 540, minimumHeight: 420, centerOwner: true);
        Title = Heading.Text = T("ISO ve sistem araçları", "ISO and system tools");
        IsoTab.Header = T("ISO analizi", "ISO analysis"); CompatibilityTab.Header = T("Windows uyumluluğu", "Windows compatibility");
        IsoHint.Text = T("ISO içindeki Windows kurulum imajını salt okunur açarak sürüm, Build, mimari ve dil bilgilerini okuyun. Medyadan hiçbir dosya çalıştırılmaz.", "Read version, build, architecture and language from the installation image in a read-only ISO. No media executables are run.");
        AnalyzeButton.Content = T("ISO seç ve analiz et", "Select and analyze ISO"); IsoHashButton.Content = T("SHA-256 hesapla", "Calculate SHA-256");
        CompatibilityHint.Text = T("Donanımınızı Windows 10 (22H2 x64), Windows 11 (x64 / ARM64) ve Windows Server 2025 (x64) gereksinimleriyle karşılaştırın.", "Compare your hardware against Windows 10 (22H2 x64), Windows 11 (x64 / ARM64) and Windows Server 2025 (x64) requirements.");
        CompatibilityEmpty.Text = T("Sonuçları görmek için Bilgisayarımı kontrol et düğmesine tıklayın.", "Select Check my PC to view results.");
        HardwareNameHeader.Text = T("Donanım", "Component");
        HardwareValueHeader.Text = T("Bilgisayarınız", "Your PC");
        Windows10Title.Text = Windows10Header.Text = "Windows 10 · 22H2";
        Windows11Title.Text = Windows11Header.Text = "Windows 11";
        WindowsServerTitle.Text = WindowsServerHeader.Text = "Windows Server 2025";
        CompatibilityNote.Text = T("Bu tablo kurulum garantisi değildir. Sarı işaretler ve 'Kontrol gerekli' sonuçları ayrıca doğrulanmalıdır. Windows 10 x86 değerlendirilmez; standart Windows 10 desteği sona ermiştir. Sunucu rolleri ve özel güvenlik özellikleri ek gereksinimler getirebilir. Kesin Windows 11 değerlendirmesi için Microsoft PC Health Check kullanın.", "This table is not an installation guarantee. Review items need independent verification. Windows 10 x86 is not evaluated; standard Windows 10 support has ended. Server roles and special security features may add requirements. Use Microsoft PC Health Check for Windows 11.");
        CheckButton.Content = T("Bilgisayarımı kontrol et", "Check my PC");
        Requirements10Button.Content = T("Windows 10 gereksinimleri", "Windows 10 requirements");
        RequirementsButton.Content = T("Windows 11 gereksinimleri", "Windows 11 requirements");
        RequirementsServerButton.Content = T("Server gereksinimleri", "Server requirements");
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
        var rows = SystemCompatibility.BuildComparisonRows(hardware, App.Language == "en");
        HardwareRows.ItemsSource = rows;
        CompatibilitySummary.Text = T("Donanım ön kontrolü · Ölçülen değerler ve minimum gereksinimler", "Hardware pre-check · Measured values and minimum requirements");
        SetSummary(Windows10Summary, rows.Select(x => x.Windows10));
        SetSummary(Windows11Summary, rows.Select(x => x.Windows11));
        SetSummary(WindowsServerSummary, rows.Select(x => x.WindowsServer));
        CompatibilityEmpty.Visibility = Visibility.Collapsed;
        CompatibilityResults.Visibility = Visibility.Visible;
    }
    private void SetSummary(System.Windows.Controls.TextBlock target, IEnumerable<CompatibilityCell> cells)
    {
        var states = cells.Select(x => x.State).ToArray();
        int pass = states.Count(x => x == CheckState.Pass), fail = states.Count(x => x == CheckState.Fail), review = states.Count(x => x == CheckState.Review);
        target.Text = T($"{pass} karşılıyor · {fail} karşılamıyor\n{review} kontrol gerekli", $"{pass} passed · {fail} failed\n{review} need review");
        target.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty,
            fail > 0 ? "CheckFailBrush" : review > 0 ? "CheckReviewBrush" : "CheckPassBrush");
    }
    private void Requirements10_Click(object sender, RoutedEventArgs e) => OpenLink("https://support.microsoft.com/tr-tr/windows/experience/windows-10-system-requirements");
    private void Requirements_Click(object sender, RoutedEventArgs e) => OpenLink("https://learn.microsoft.com/en-us/windows/whats-new/windows-11-requirements");
    private void RequirementsServer_Click(object sender, RoutedEventArgs e) => OpenLink("https://learn.microsoft.com/en-us/windows-server/get-started/hardware-requirements?pivots=windows-server-2025");
    private void OpenLink(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch (Exception ex) { Status.Text = ex.Message; }
    }
}
