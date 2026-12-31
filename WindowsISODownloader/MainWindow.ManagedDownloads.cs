using System.IO;
using System.ComponentModel;
using System.Windows.Shell;
using System.Windows;
using System.Windows.Threading;

namespace WindowsISODownloader;

public partial class MainWindow
{
    private DownloadManagerWindow? _downloadManager;
    private ManagedJob? _trackedJob;
    private ManagedJob? _shownCompletedJob;
    internal bool CanAddManagedDownload => _cancel == null && _resultActions == 0 && !_installingUpdate;
    private bool IsWindowsQueueProduct => SelectedProduct() is "Windows 10" or "Windows 11";
    internal string LastDownloadFolder => _lastFolder;
    internal void RememberManagedDestination(string target)
    {
        _lastFolder = Path.GetDirectoryName(target) ?? _lastFolder;
        PersistSelections();
    }
    private DownloadManagerWindow GetDownloadManager() =>
        _downloadManager ??= new DownloadManagerWindow(this, DownloadClient, History) { Owner = this };
    private void DownloadsShortcutButton_Click(object sender, RoutedEventArgs e) => OpenManagedDownloads();

    // Both entry points use the very same queue, never concurrent independent writers.
    private async Task StartManagedDownloadAsync()
    {
        if (!CanAddManagedDownload) return;
        var manager = GetDownloadManager();
        await manager.AddSelectedAsync(this);
    }

    internal void TrackManagedJob(ManagedJob job)
    {
        if (_cancel != null || _resultActions > 0 || ReferenceEquals(_trackedJob, job)) return;
        if (_trackedJob != null) _trackedJob.PropertyChanged -= TrackedJobChanged;
        _trackedJob = job;
        _shownCompletedJob = null;
        _officeConfig = null;
        InstallOfficeButton.Visibility = Visibility.Collapsed;
        ResultPanel.Visibility = Visibility.Collapsed;
        ExpectedHash.Clear();
        job.PropertyChanged += TrackedJobChanged;
        RenderTrackedJob();
    }

    internal void ForgetManagedJob(ManagedJob job)
    {
        if (!ReferenceEquals(_trackedJob, job)) return;
        job.PropertyChanged -= TrackedJobChanged;
        _trackedJob = null;
        _shownCompletedJob = null;
        if (_cancel == null && _resultActions == 0)
        {
            ResultPanel.Visibility = Visibility.Collapsed;
            DownloadProgress.IsIndeterminate = false;
            DownloadProgress.Value = 0;
            StatusText.Text = App.T("Text_ce313ea4ba99");
            DetailsText.Text = App.T("Text_a9cfda34d193");
            if (TaskbarItemInfo != null) TaskbarItemInfo.ProgressState = TaskbarItemProgressState.None;
            RefreshMainDownloadControls();
        }
    }

    private void TrackedJobChanged(object? sender, PropertyChangedEventArgs e) => RenderTrackedJob();
    private void RenderTrackedJob()
    {
        if (_trackedJob is not { } job || _cancel != null) return;
        StatusText.Text = job.Name + " · " + job.StateText;
        DetailsText.Text = job.State == ManagedJobState.Completed ? job.Target : job.Detail;
        DownloadProgress.IsIndeterminate = job.Indeterminate && job.State == ManagedJobState.Running;
        DownloadProgress.Value = job.Percent;
        if (TaskbarItemInfo != null)
        {
            TaskbarItemInfo.ProgressValue = Math.Clamp(job.Percent / 100, 0, 1);
            TaskbarItemInfo.ProgressState = job.State switch
            {
                ManagedJobState.Running => job.Indeterminate ? TaskbarItemProgressState.Indeterminate : TaskbarItemProgressState.Normal,
                ManagedJobState.Paused or ManagedJobState.Stopping or ManagedJobState.Queued => TaskbarItemProgressState.Paused,
                ManagedJobState.Failed => TaskbarItemProgressState.Error,
                _ => TaskbarItemProgressState.None
            };
        }
        if (_resultActions == 0 && job.State == ManagedJobState.Completed && job.Hash is { } hash &&
            !ReferenceEquals(_shownCompletedJob, job))
        {
            _shownCompletedJob = job;
            ShowCompletedFile(job.Target, hash);
        }
        RefreshMainDownloadControls();
    }
    internal void RefreshMainDownloadControls()
    {
        // XAML selection events may run before all named controls exist.
        if (DownloadsShortcutButton == null || DownloadButtonText == null || CancelButton == null) return;
        bool windows = IsWindowsQueueProduct;
        bool busy = ManagedDownloadsBusy;
        bool adding = _downloadManager?.Adding == true;
        bool canStart = _cancel == null && _resultActions == 0 && !UpdateInstallBusy && !adding;
        bool valid = VersionCombo.SelectedItem != null && SelectedRelease() != "Loading";
        DownloadButton.IsEnabled = canStart && valid && (windows || !busy);
        DownloadButtonText.Text = adding ? Translate("Hazırlanıyor…", "Preparing…") :
            windows && (_downloadManager?.UnfinishedCount ?? 0) > 0
            ? Translate("Yeni ISO indir", "Download another ISO") : App.T("Text_9de4149fb971");
        DownloadsShortcutButton.Content = Translate("İndirmeler", "Downloads") +
            ((_downloadManager?.UnfinishedCount ?? 0) > 0 ? $" ({_downloadManager!.UnfinishedCount})" : "");
        DownloadsShortcutButton.IsEnabled = !UpdateInstallBusy;
        CancelButton.Content = _cancel != null ? Translate("İptal", "Cancel") :
            _trackedJob?.ActionText ?? Translate("Duraklat", "Pause");
        CancelButton.IsEnabled = !UpdateInstallBusy && (_cancel != null ||
            _resultActions == 0 && _trackedJob?.CanToggle == true);
        CancelButton.ToolTip = _cancel == null && _trackedJob != null ? _trackedJob.Name : null;
        _downloadManager?.RefreshAvailability();
    }
    internal void OnManagedQueueChanged()
    {
        RefreshMainDownloadControls();
        RefreshSettingsState();
    }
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
        if (!CanAddManagedDownload)
            throw new InvalidOperationException(Translate("Önce mevcut işlemi tamamlayın.", "Finish the active operation first."));
        var product = SelectedProduct(); var release = SelectedRelease(); var arch = SelectedArchitecture(); var language = SelectedLanguage();
        if (product is not ("Windows 10" or "Windows 11"))
            throw new InvalidOperationException(Translate("İndirme sırası Windows 10 ve 11 ISO dosyaları içindir.", "The download queue supports Windows 10 and 11 ISOs."));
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
        var manager = GetDownloadManager();
        manager.Show();
        if (manager.WindowState == WindowState.Minimized) manager.WindowState = WindowState.Normal;
        manager.Activate();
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
        Closed += (_, _) => {
            timer.Stop();
            if (_trackedJob != null) _trackedJob.PropertyChanged -= TrackedJobChanged;
            _downloadManager?.StopForExit();
        };
    }
}
internal sealed record ManagedSelection(string Product, string Release, string Architecture, string Language, Func<CancellationToken, Task<Uri>> Resolve);
