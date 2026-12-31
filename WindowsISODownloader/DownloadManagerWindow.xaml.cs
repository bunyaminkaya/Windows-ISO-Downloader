using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace WindowsISODownloader;

public partial class DownloadManagerWindow : Window
{
    private readonly MainWindow _owner;
    private readonly HttpClient _client;
    private readonly DownloadHistory _history;
    private readonly ObservableCollection<ManagedJob> _jobs = new();
    private CancellationTokenSource? _adding;
    private bool _exiting;
    internal bool Adding => _adding != null;
    internal int UnfinishedCount => _jobs.Count(j => j.State != ManagedJobState.Completed);
    internal bool Busy => _adding != null || _jobs.Any(j => j.State is ManagedJobState.Queued or ManagedJobState.Running or ManagedJobState.Stopping);
    private static string T(string tr, string en) => App.Language == "en" ? en : tr;
    internal DownloadManagerWindow(MainWindow owner, HttpClient client, DownloadHistory history)
    {
        InitializeComponent();
        App.AttachTitleBarTheme(this);
        _owner = owner; _client = client; _history = history;
        QueueList.ItemsSource = _jobs;
        Localize();
        RefreshControls();
        Limit_Changed(Limit, null!);
        App.LanguageChanged += Localize;
        Closing += (_, e) => { if (!_exiting) { e.Cancel = true; Hide(); } };
        Closed += (_, _) => App.LanguageChanged -= Localize;
        IsVisibleChanged += (_, _) => { if (IsVisible) LoadHistory(); };
    }
    private void Localize()
    {
        Title = Heading.Text = T("İndirme yöneticisi", "Download manager");
        Hint.Text = T("Ana ekrandan yeni ISO indirin veya seçili ISO’yu buradan ekleyin. Aynı anda en fazla 2 Windows 10/11 ISO indirilir. Bir satırı seçerek duraklatabilir veya devam ettirebilirsiniz.", "Download another ISO on the main screen or add the selected ISO here. Up to two Windows 10/11 ISOs run at once. Select a row to pause or resume.");
        AddButton.Content = T("Seçili ISO'yu ekle", "Add selected ISO");
        RefreshButton.Content = T("Windows kataloğunu yenile", "Refresh Windows catalog");
        LimitLabel.Text = T("Yeni iş / hız:", "New job / speed:");
        ((ComboBoxItem)Limit.Items[0]).Content = T("Sınırsız", "Unlimited");
        ParallelOption.Content = T("Çok bağlantı", "Multiconnection");
        ParallelOption.ToolTip = T("Sınırsız hızda, sunucu desteklerse 3 bağlantı. Duraklatılan paralel parçalar yeniden başlar.", "At unlimited speed, 3 connections if supported. Paused parallel segments restart.");
        QueueTab.Header = T("İndirme sırası", "Download queue"); HistoryTab.Header = T("Geçmiş", "History");
        RemoveButton.Content = T("Listeden kaldır", "Remove from list");
        OfficialPageButton.Content = T("Microsoft indirme sayfası", "Microsoft download page");
        foreach (var job in _jobs) job.RefreshLabels();
        RefreshControls();
        ReloadButton.Content = T("Yenile", "Refresh"); OpenFolderButton.Content = T("Klasörü aç", "Open folder"); ClearButton.Content = T("Geçmişi temizle", "Clear history");
    }
    private void Limit_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (ParallelOption != null)
            ParallelOption.IsEnabled = (Limit?.SelectedItem as ComboBoxItem)?.Tag?.ToString() == "0";
    }
    private async void Add_Click(object sender, RoutedEventArgs e) => await AddSelectedAsync(this);

    // The owner and the manager both enter through this method. The save
    // dialog is parented to the actual entry point so it is always visible.
    internal async Task AddSelectedAsync(Window dialogOwner)
    {
        if (_adding != null || _exiting || !_owner.CanAddManagedDownload) return;
        if (_jobs.Count >= 100)
        {
            ShowAddError(dialogOwner, T("Liste dolu. Bitmiş işleri listeden kaldırın.", "List is full. Remove finished jobs."));
            return;
        }
        using var adding = new CancellationTokenSource();
        _adding = adding;
        RefreshControls(); _owner.OnManagedQueueChanged();
        try
        {
            var selection = await _owner.CaptureWindowsSelectionAsync(adding.Token);
            adding.Token.ThrowIfCancellationRequested();
            var defaultFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            var name = string.Join("_", selection.Product.Replace(" ", ""), selection.Release, selection.Language, selection.Architecture);
            foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            var dialog = new SaveFileDialog
            {
                Title = T("ISO kayıt konumu", "ISO save location"),
                FileName = name + ".iso", Filter = "ISO (*.iso)|*.iso", DefaultExt = ".iso", AddExtension = true,
                OverwritePrompt = false, InitialDirectory = Directory.Exists(_owner.LastDownloadFolder) ? _owner.LastDownloadFolder : defaultFolder
            };
            if (dialog.ShowDialog(dialogOwner) != true) return;
            adding.Token.ThrowIfCancellationRequested();
            if (!_owner.CanAddManagedDownload || _exiting) return;
            string target = Path.GetFullPath(dialog.FileName);
            int limit = int.Parse(((ComboBoxItem)Limit.SelectedItem).Tag.ToString()!);
            EnqueueCaptured(selection, target, limit * 1048576L, ParallelOption.IsChecked == true && limit == 0);
            _owner.RememberManagedDestination(target);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { ShowAddError(dialogOwner, ex.Message); }
        finally
        {
            _adding = null;
            Pump();
            RefreshControls(); _owner.OnManagedQueueChanged();
        }
    }

    // The same enqueue path is exercised by the native WPF test with fake
    // resolvers; no test needs a SaveFileDialog, Internet connection or real ISO.
    internal ManagedJob EnqueueCaptured(ManagedSelection selection, string target, long limit, bool parallel)
    {
        if (_exiting || !_owner.CanAddManagedDownload || _jobs.Count >= 100)
            throw new InvalidOperationException(T("Yeni iş eklenemiyor.", "Cannot add another job."));
        target = Path.GetFullPath(target);
        if (!Path.GetExtension(target).Equals(".iso", StringComparison.OrdinalIgnoreCase) || File.Exists(target) ||
            _jobs.Any(j => j.Target.Equals(target, StringComparison.OrdinalIgnoreCase)))
            throw new IOException(T("Mevcut veya sıradaki dosyanın üzerine yazılmaz. Devam etmek için ilgili işi seçin ya da farklı bir ad kullanın.", "Existing or queued files are not overwritten. Resume the existing job or choose another name."));
        var job = new ManagedJob(selection, target, limit, parallel && limit == 0) { Detail = T("Sırada", "Queued") };
        job.PropertyChanged += JobChanged;
        _jobs.Add(job);
        QueueList.SelectedItem = job;
        QueueTab.IsSelected = true;
        _owner.TrackManagedJob(job);
        Status.Text = T("İş sıraya eklendi.", "Job queued.");
        Pump(); RefreshControls(); _owner.OnManagedQueueChanged();
        return job;
    }
    internal void RefreshAvailability() => RefreshControls();

    private void ShowAddError(Window dialogOwner, string message)
    {
        Status.Text = message;
        // The manager may be hidden when invoked from the main screen.
        if (ReferenceEquals(dialogOwner, _owner)) MessageBox.Show(dialogOwner, message, Title, MessageBoxButton.OK, MessageBoxImage.Information);
    }
    private void JobChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(ManagedJob.State)) return;
        RefreshControls(); _owner.OnManagedQueueChanged();
    }
    private void QueueSelection_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (QueueList?.SelectedItem is ManagedJob job) _owner?.TrackManagedJob(job);
        RefreshControls();
    }
    private void RefreshControls()
    {
        if (PauseButton == null || RemoveButton == null || AddButton == null || _owner == null) return;
        var job = QueueList.SelectedItem as ManagedJob;
        bool available = !_exiting && _owner.CanAddManagedDownload;
        AddButton.IsEnabled = available && !Adding;
        PauseButton.Content = job?.ActionText ?? T("Duraklat", "Pause");
        PauseButton.IsEnabled = available && job?.CanToggle == true;
        RemoveButton.IsEnabled = available && job != null && job.State is not (ManagedJobState.Running or ManagedJobState.Stopping);
        if (OfficialPageButton != null) OfficialPageButton.Visibility = job is { State: ManagedJobState.Failed, ProviderRejected: true } ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Pump()
    {
        if (_exiting || _owner.UpdateInstallBusy) return;
        while (_jobs.Count(j => j.State is ManagedJobState.Running or ManagedJobState.Stopping) < 2)
        {
            var job = _jobs.FirstOrDefault(j => j.State == ManagedJobState.Queued);
            if (job == null) break;
            job.State = ManagedJobState.Running;
            _ = RunAsync(job);
        }
    }
    private async Task RunAsync(ManagedJob job)
    {
        using var cancel = new CancellationTokenSource(); job.Cancel = cancel;
        string stage = T("Bağlantı hazırlama", "Link resolution");
        try
        {
            job.ProviderRejected = false;
            job.Indeterminate = true; job.Detail = T("Bağlantı hazırlanıyor…", "Resolving link…");
            if (File.Exists(job.Target))
                throw new IOException(T("Hedef dosya zaten mevcut.", "Destination file already exists."), unchecked((int)0x80070050));
            var selection = job.Selection;
            var uri = await selection.Resolve(cancel.Token);
            string identity = string.Join("|", selection.Product, selection.Release, selection.Architecture, selection.Language, uri.GetLeftPart(UriPartial.Path));
            string partial = job.Target + ".part";
            stage = T("Dosya aktarımı", "File transfer");
            string hash = await ResumableDownload.RunAsync(_client, uri, partial, identity, ".iso", 100_000_000, null, p =>
            {
                job.Indeterminate = !p.Total.HasValue;
                if (p.Total is > 0) job.Percent = Math.Min(100, p.Received * 100.0 / p.Total.Value);
                string eta = p.Total.HasValue && p.BytesPerSecond > 0
                    ? TimeSpan.FromSeconds(Math.Clamp((p.Total.Value - p.Received) / p.BytesPerSecond, 0, 35999999)).ToString(@"hh\:mm\:ss") : "—";
                job.Detail = $"{p.Received / 1048576.0:F0} / {(p.Total.HasValue ? (p.Total.Value / 1048576.0).ToString("F0") : "?")} MiB · {p.BytesPerSecond / 1048576.0:F1} MiB/s · {T("Kalan", "Remaining")}: {eta}" +
                    (p.Attempt > 0 ? $" · {T("Deneme", "Retry")} {p.Attempt}" : "");
            }, cancel.Token, refreshUrl: selection.Resolve, bytesPerSecond: job.BytesPerSecond, allowParallel: job.Parallel);
            cancel.Token.ThrowIfCancellationRequested();
            // Never overwrite a destination that appeared while the job was running.
            stage = T("Dosya kaydetme", "Saving file");
            File.Move(partial, job.Target, false);
            job.Hash = hash; job.Percent = 100; job.Indeterminate = false;
            job.State = ManagedJobState.Completed;
            job.Detail = T("Tamamlandı · SHA-256: ", "Completed · SHA-256: ") + hash;
            try { MainWindow.RecordDownload(selection.Product, selection.Release, selection.Architecture, selection.Language, job.Target, hash); }
            catch { job.Detail += T(" · Geçmiş kaydedilemedi.", " · History could not be saved."); }
            LoadHistory();
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        {
            job.Indeterminate = false;
            job.Detail = job.Parallel
                ? T("Duraklatıldı. Paralel parçalar yeniden başlatılabilir; doğrulanabilir tek bağlantı verisi korunur.", "Paused. Parallel segments may restart; validated single-connection data is retained.")
                : T("Duraklatıldı. Aynı dosyaya devam etmek için Devam et'e basın.", "Paused. Choose Resume to continue the same file.");
            // Stopping continues to count against the limit until all file
            // resources have unwound. No new job can start prematurely.
            if (!File.Exists(job.Target + ".part")) job.Percent = 0;
            job.State = ManagedJobState.Paused;
        }
        catch (Exception ex)
        {
            job.ProviderRejected = ex is MicrosoftLinkRejectedException;
            job.State = ManagedJobState.Failed;
            // Do not store signed URLs or tokens in history or UI diagnostics.
            job.Detail = stage + " · " + DescribeDownloadFailure(ex);
        }
        finally { job.Cancel = null; job.Indeterminate = false; Pump(); RefreshControls(); _owner.OnManagedQueueChanged(); }
    }
    // Never expose the raw resolver exception or a signed URL. Known local
    // validation messages and system/network status codes identify the cause.
    internal static string DescribeDownloadFailure(Exception ex)
    {
        if (ex is MicrosoftLinkRejectedException denied)
        {
            string text = T("Microsoft bağlantı isteğini reddetti", "Microsoft rejected the link request") + " (" + denied.Code + "). " +
                T("Bu bir dosya aktarım hatası değildir. Resmi Microsoft indirme sayfasını kontrol edin.", "This is not a file-transfer error. Check the official Microsoft download page.");
            if (denied.RetryAfter is { } retryAfter)
                text += " " + T("Program yeni bağlantı isteklerini", "The application pauses new link requests until") + " " +
                    retryAfter.ToLocalTime().ToString("HH:mm") + " " + T("saatine kadar bekletir (yerel koruma; Microsoft'un süre garantisi yoktur).", "(local safeguard; no guarantee the provider will lift the restriction).");
            return text;
        }
        string message = ex.Message;
        string identityError = App.T("Text_2f46ad6dde36");
        if (message.StartsWith(identityError, StringComparison.Ordinal))
        {
            var name = message[identityError.Length..].Trim();
            return System.Text.RegularExpressions.Regex.IsMatch(name, @"^\[[A-Za-z0-9_.-]{1,184}\.iso\]$", System.Text.RegularExpressions.RegexOptions.IgnoreCase)
                ? identityError + " " + name : identityError;
        }
        foreach (var key in new[]{"Text_2f46ad6dde36","Text_6ed45e24c780","Text_0f7eecd29cde","Text_92d3e63f37ac",
            "Text_0fccf3569e46","Text_6704bc43917d","Text_e19876e427ee","Text_c37ccc46aee1",
            "Text_fa100960595c","Text_1dd9f2981ef7","Text_a7b22e40b62f","Text_4efe679cdde8","Text_19b2dd70dce6"})
            if (message == App.T(key)) return App.T(key);
        if (message.StartsWith(App.T("Text_8448a5a88cec"), StringComparison.Ordinal))
        {
            if (message.Contains("715-123130", StringComparison.OrdinalIgnoreCase))
                return T("Microsoft bağlantı isteğini kısıtladı (715-123130). Daha sonra yeniden deneyin.", "Microsoft restricted the link request (715-123130). Try again later.");
            return T("Microsoft ISO bağlantısı alınamadı. Seçili ürün/sürüm/dili ve ağ bağlantısını kontrol edin.", "Could not resolve the Microsoft ISO link. Check the selected product/release/language and network.");
        }
        if (ex is HttpRequestException { StatusCode: { } status })
            return T("Sunucu HTTP ", "Server HTTP ") + (int)status + T(" yanıtı verdi. Yeniden deneyin.", " response. Retry.");
        if (ex is UnauthorizedAccessException)
            return T("Kayıt konumuna erişim reddedildi. Yazılabilir bir klasör seçin.", "Access to the destination was denied. Choose a writable folder.");
        if (ex is IOException)
        {
            switch (unchecked((uint)ex.HResult))
            {
                case 0x80070020u: case 0x80070021u:
                    return T("Dosya başka bir işlem tarafından kullanılıyor. Diğer indirme işlemini kapatın veya farklı kayıt adı seçin.", "File is in use by another process. Close the other download or choose a different name.");
                case 0x80070050u: case 0x800700B7u:
                    return T("Hedef dosya zaten mevcut. Farklı kayıt adı seçin.", "Destination file already exists. Choose a different name.");
                case 0x80070070u: case 0x80070027u:
                    return T("Diskte yeterli boş alan yok.", "Not enough free disk space.");
                case 0x800700DFu:
                    return T("Dosya boyutu hedef dosya sisteminin sınırını aşıyor.", "The file exceeds the destination filesystem size limit.");
            }
        }
        if (ex is OperationCanceledException)
            return T("Ağ veya bağlantı hazırlama işlemi zaman aşımına uğradı.", "Network or link resolution timed out.");
        return T("İşlem başarısız. Yeniden deneyebilirsiniz. Hata: ", "Operation failed. You can retry. Error: ")
            + ex.GetType().Name + " (0x" + unchecked((uint)ex.HResult).ToString("X8") + ")";
    }
    private void Pause_Click(object sender, RoutedEventArgs e)
    {
        if (QueueList.SelectedItem is ManagedJob job) ToggleJob(job);
    }
    internal void ToggleJob(ManagedJob job)
    {
        if (_exiting || !_owner.CanAddManagedDownload || !_jobs.Contains(job)) return;
        if (job.State == ManagedJobState.Running)
        {
            job.State = ManagedJobState.Stopping;
            job.Detail = T("Duraklatılıyor…", "Pausing…");
            job.Cancel?.Cancel();
        }
        else if (job.State == ManagedJobState.Queued)
        {
            job.Detail = T("Duraklatıldı.", "Paused.");
            job.State = ManagedJobState.Paused;
        }
        else if (job.State is ManagedJobState.Paused or ManagedJobState.Failed)
        {
            job.Detail = T("Sırada", "Queued");
            job.State = ManagedJobState.Queued;
        }
        Pump(); RefreshControls(); _owner.OnManagedQueueChanged();
    }
    private void OfficialPage_Click(object sender, RoutedEventArgs e)
    {
        if (QueueList.SelectedItem is not ManagedJob job || !job.ProviderRejected) return;
        var page = WindowsMediaCatalog.OfficialPage(job.Selection.Product, job.Selection.Architecture);
        var locale = App.Language == "en" ? "en-us" : "tr-tr";
        try { Process.Start(new ProcessStartInfo("https://www.microsoft.com/" + locale + "/software-download/" + page) { UseShellExecute = true }); }
        catch { Status.Text = T("Microsoft sayfası açılamadı.", "Could not open the Microsoft page."); }
    }
    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (!_owner.CanAddManagedDownload) return;
        if (QueueList.SelectedItem is ManagedJob job && job.State is not (ManagedJobState.Running or ManagedJobState.Stopping))
        {
            job.PropertyChanged -= JobChanged;
            _owner.ForgetManagedJob(job);
            _jobs.Remove(job);
            Status.Text = T("İş listeden kaldırıldı; diskten dosya silinmedi.", "Job removed; no disk files deleted.");
            Pump(); RefreshControls(); _owner.OnManagedQueueChanged();
        }
    }
    private async void Refresh_Click(object sender, RoutedEventArgs e)
    {
        RefreshButton.IsEnabled = false;
        try { await _owner.RefreshCatalogNowAsync(); Status.Text = T("Katalog sorgusu tamamlandı; ana ekrandaki sonuçları kontrol edin.", "Catalog query finished; check the main-screen result."); }
        catch (Exception ex) { Status.Text = ex.Message; }
        finally { RefreshButton.IsEnabled = true; }
    }
    private void LoadHistory()
    {
        try { HistoryList.ItemsSource = _history.Read(); }
        catch { Status.Text = T("Geçmiş dosyası okunamadı. Dosya değiştirilmedi.", "History could not be read. File was not modified."); }
    }
    private void Reload_Click(object sender, RoutedEventArgs e) => LoadHistory();
    private void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        if (HistoryList.SelectedItem is not DownloadHistoryEntry item) return;
        try
        {
            var folder = Path.GetDirectoryName(item.Path);
            if (folder == null || !Directory.Exists(folder)) throw new IOException();
            Process.Start(new ProcessStartInfo("explorer.exe") { UseShellExecute = true, ArgumentList = { folder } });
        }
        catch { Status.Text = T("Klasör bulunamadı veya açılamadı.", "Folder not found or could not be opened."); }
    }
    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show(this, T("Yalnızca geçmiş kayıtları silinsin mi? İndirilen dosyalar silinmez.", "Clear records only? Downloaded files are not deleted."), Title, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        try { _history.Clear(); LoadHistory(); }
        catch { Status.Text = T("Geçmiş temizlenemedi.", "Could not clear history."); }
    }
    internal void StopForExit()
    {
        _exiting = true; _adding?.Cancel();
        foreach (var job in _jobs) { job.Cancel?.Cancel(); job.PropertyChanged -= JobChanged; }
    }
}
internal enum ManagedJobState { Queued, Running, Stopping, Paused, Failed, Completed }
internal sealed class ManagedJob(ManagedSelection selection, string target, long bytesPerSecond, bool parallel) : INotifyPropertyChanged
{
    internal ManagedSelection Selection { get; } = selection;
    internal bool ProviderRejected { get; set; }
    public string Target { get; } = target;
    internal long BytesPerSecond { get; } = bytesPerSecond;
    internal bool Parallel { get; } = parallel;
    private ManagedJobState _state;
    internal ManagedJobState State
    {
        get => _state;
        set { if (_state == value) return; _state = value; Changed(nameof(State)); RefreshLabels(); }
    }
    internal string? Hash { get; set; }
    internal bool CanToggle => State is ManagedJobState.Queued or ManagedJobState.Running or ManagedJobState.Paused or ManagedJobState.Failed;
    public string ActionText => State switch
    {
        ManagedJobState.Paused => Label("Devam et", "Resume"),
        ManagedJobState.Failed => Label("Yeniden dene", "Retry"),
        ManagedJobState.Stopping => Label("Duraklatılıyor…", "Pausing…"),
        _ => Label("Duraklat", "Pause")
    };
    public string StateText => State switch
    {
        ManagedJobState.Queued => Label("Sırada", "Queued"),
        ManagedJobState.Running => Label("İndiriliyor", "Downloading"),
        ManagedJobState.Stopping => Label("Duraklatılıyor", "Pausing"),
        ManagedJobState.Paused => Label("Duraklatıldı", "Paused"),
        ManagedJobState.Failed => Label("Başarısız", "Failed"),
        _ => Label("Tamamlandı", "Completed")
    };
    internal void RefreshLabels() { Changed(nameof(ActionText)); Changed(nameof(StateText)); }
    private static string Label(string tr, string en) => App.Language == "en" ? en : tr;
    internal CancellationTokenSource? Cancel { get; set; }
    public string Name => $"{Selection.Product} · {Selection.Release} · {Selection.Architecture} · {Selection.Language}";
    private string _detail = "";
    public string Detail { get => _detail; set { _detail = value; Changed(nameof(Detail)); } }
    private double _percent;
    public double Percent { get => _percent; set { _percent = value; Changed(nameof(Percent)); } }
    private bool _indeterminate;
    public bool Indeterminate { get => _indeterminate; set { _indeterminate = value; Changed(nameof(Indeterminate)); } }
    public event PropertyChangedEventHandler? PropertyChanged;
    private void Changed(string name) => PropertyChanged?.Invoke(this, new(name));
}
