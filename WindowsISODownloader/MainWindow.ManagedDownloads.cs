using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace WindowsISODownloader;

public partial class MainWindow
{
    private DownloadManagerWindow? _downloadManager;
    internal bool ManagedDownloadsBusy => _downloadManager?.Busy == true;
    private static readonly DownloadHistory History = new();
    private static string Translate(string tr, string en) => App.Language == "en" ? en : tr;
    internal static void RecordDownload(string product, string release, string architecture, string language, string path, string hash)
    {
        try { History.Add(new(DateTimeOffset.Now, product, release, architecture, language, path, new FileInfo(path).Length, hash)); }
        catch (Exception ex) { App.WriteCrash("Download history: " + ex.Message); throw; }
    }
    internal async Task<ManagedSelection> CaptureWindowsSelectionAsync(CancellationToken token)
    {
        if (_cancel != null || _resultActions > 0 || _checkingUpdate)
            throw new InvalidOperationException(Translate("Önce mevcut işlemi tamamlayın.", "Finish the active operation first."));
        var product = SelectedProduct(); var release = SelectedRelease(); var arch = SelectedArchitecture(); var language = SelectedLanguage();
        if (product is not ("Windows 10" or "Windows 11"))
            throw new InvalidOperationException(Translate("Bu ilk sürümde indirme sırası yalnızca Windows 10 ve 11 ISO içindir.", "This first queue version supports Windows 10 and 11 ISOs only."));
        if (!WindowsMediaCatalog.SupportsArchitecture(product, arch))
            throw new InvalidOperationException(Translate("Desteklenmeyen mimari.", "Unsupported architecture."));
        var displayed = (VersionCombo.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content?.ToString() ?? "";
        var version = System.Text.RegularExpressions.Regex.Match(displayed, @"\b\d{2}H[12]\b");
        var selection = await PinWindowsSelectionAsync(product, release, arch, language, token);
        if (release == "Latest" && version.Success && version.Value != selection.Release)
        {
            await RefreshWindowsReleaseAsync();
            throw new IOException(Translate("Katalog değişti. Ana ekrandaki yeni sürümü kontrol edip yeniden ekleyin.", "Catalog changed. Review the new release and add it again."));
        }
        return selection;
    }
    private static async Task<ManagedSelection> PinWindowsSelectionAsync(string product, string release, string arch, string language, CancellationToken token)
    {
        if (release.StartsWith("Fido:", StringComparison.Ordinal))
        {
            string exact = release[5..];
            return new(product, exact, arch, language, ct => ResolveHistoricalUrlAsync(product, exact, arch, language, ct));
        }
        if (release != "Latest") throw new InvalidOperationException("Unsupported Windows release selection.");
        var pinned = await GetOfficialWindowsReleaseAsync(product, arch, token);
        return new(product, pinned.Version, arch, language, ct => ResolveCheckedWindowsUrlAsync(product, pinned, arch, language, ct));
    }
    internal void OpenSystemTools()
    {
        if (UpdateInstallBusy) return;
        new SystemToolsWindow { Owner = this }.ShowDialog();
    }
    internal void OpenManagedDownloads()
    {
        if (UpdateInstallBusy) return;
        if (_downloadManager != null) { _downloadManager.Show(); _downloadManager.Activate(); return; }
        _downloadManager = new DownloadManagerWindow(this, DownloadClient, History) { Owner = this };
        _downloadManager.Show();
    }
    internal async Task RefreshCatalogNowAsync()
    {
        var product = SelectedProduct(); var arch = SelectedArchitecture();
        if (product is not ("Windows 10" or "Windows 11") || _cancel != null)
            throw new InvalidOperationException(Translate("Ana ekranda boşta olan bir Windows 10 veya 11 seçimi yapın.", "Select Windows 10 or 11 on the idle main screen."));
        ReleaseCache.Invalidate("windows:" + product + ":" + arch);
        await RefreshWindowsReleaseAsync();
    }
    private void InitializeManagedDownloads()
    {
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(15) };
        timer.Tick += async (_, _) => { if (_cancel == null) await RefreshWindowsReleaseAsync(); };
        timer.Start();
        Closing += (_, e) =>
        {
            if (e.Cancel) return;
            if (ManagedDownloadsBusy && MessageBox.Show(this, Translate("İndirmeler sürüyor. Durdurup çıkmak istiyor musunuz? Tek bağlantılı yarım dosyalar korunur; paralel parçalar yeniden indirilir.", "Downloads are running. Stop and exit? Single-connection partials are retained; parallel segments restart."), Title, MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                e.Cancel = true;
            else _downloadManager?.StopForExit();
        };
        Closed += (_, _) => { timer.Stop(); _downloadManager?.StopForExit(); };
    }
}
internal sealed record ManagedSelection(string Product, string Release, string Architecture, string Language, Func<CancellationToken, Task<Uri>> Resolve);
