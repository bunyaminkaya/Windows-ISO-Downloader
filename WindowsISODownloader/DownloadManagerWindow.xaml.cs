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
    internal bool Busy => _adding != null || _jobs.Any(j => j.State is ManagedJobState.Queued or ManagedJobState.Running or ManagedJobState.Stopping);
    private static string T(string tr, string en) => App.Language == "en" ? en : tr;
    internal DownloadManagerWindow(MainWindow owner, HttpClient client, DownloadHistory history)
    {
        InitializeComponent();
        App.AttachTitleBarTheme(this);
        _owner = owner; _client = client; _history = history;
        QueueList.ItemsSource = _jobs;
        Localize();
        Limit_Changed(Limit, null!);
        App.LanguageChanged += Localize;
        Closing += (_, e) => { if (!_exiting) { e.Cancel = true; Hide(); } };
        Closed += (_, _) => App.LanguageChanged -= Localize;
        IsVisibleChanged += (_, _) => { if (IsVisible) LoadHistory(); };
    }
    private void Localize()
    {
        Title = Heading.Text = T("İndirme yöneticisi", "Download manager");
        Hint.Text = T("Ana ekranda Windows 10 veya 11 ve ISO seçeneklerini seçin. Buradan sıraya ekleyin; aynı anda en fazla 2 ISO indirilir.", "Select Windows 10 or 11 and ISO options on the main screen. Add them here; up to 2 ISOs download at once.");
        AddButton.Content = T("Seçili ISO'yu ekle", "Add selected ISO");
        RefreshButton.Content = T("Windows kataloğunu yenile", "Refresh Windows catalog");
        LimitLabel.Text = T("Yeni iş / hız:", "New job / speed:");
        ((ComboBoxItem)Limit.Items[0]).Content = T("Sınırsız", "Unlimited");
        ParallelOption.Content = T("Çok bağlantı", "Multiconnection");
        ParallelOption.ToolTip = T("Sınırsız hızda, sunucu desteklerse 3 bağlantı. Duraklatılan paralel parçalar yeniden başlar.", "At unlimited speed, 3 connections if supported. Paused parallel segments restart.");
        QueueTab.Header = T("İndirme sırası", "Download queue"); HistoryTab.Header = T("Geçmiş", "History");
        PauseButton.Content = T("Duraklat", "Pause"); ResumeButton.Content = T("Devam et / yeniden dene", "Resume / retry"); RemoveButton.Content = T("Listeden kaldır", "Remove from list");
        ReloadButton.Content = T("Yenile", "Refresh"); OpenFolderButton.Content = T("Klasörü aç", "Open folder"); ClearButton.Content = T("Geçmişi temizle", "Clear history");
    }
    private void Limit_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (ParallelOption != null)
            ParallelOption.IsEnabled = (Limit?.SelectedItem as ComboBoxItem)?.Tag?.ToString() == "0";
    }
    private async void Add_Click(object sender, RoutedEventArgs e)
    {
        if (_adding != null || _exiting) return;
        if (_jobs.Count >= 100) { Status.Text = T("Liste dolu. Bitmiş işleri listeden kaldırın.", "List is full. Remove finished jobs."); return; }
        using var adding = new CancellationTokenSource(); _adding = adding; AddButton.IsEnabled = false;
        try
        {
            var selection = await _owner.CaptureWindowsSelectionAsync(adding.Token);
            adding.Token.ThrowIfCancellationRequested();
            var folder = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var name = string.Join("_", selection.Product.Replace(" ", ""), selection.Release, selection.Language, selection.Architecture);
            foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            var dialog = new SaveFileDialog { FileName = name + ".iso", Filter = "ISO (*.iso)|*.iso", DefaultExt = ".iso", AddExtension = true, OverwritePrompt = false, InitialDirectory = Path.Combine(folder, "Downloads") };
            if (dialog.ShowDialog(this) != true) return;
            string target = Path.GetFullPath(dialog.FileName);
            if (!Path.GetExtension(target).Equals(".iso", StringComparison.OrdinalIgnoreCase) || File.Exists(target) ||
                _jobs.Any(j => j.Target.Equals(target, StringComparison.OrdinalIgnoreCase)))
                throw new IOException(T("Mevcut veya sıradaki dosyanın üzerine yazılmaz. Farklı bir ad seçin.", "Existing or queued files are not overwritten. Choose another name."));
            int limit = int.Parse(((ComboBoxItem)Limit.SelectedItem).Tag.ToString()!);
            _jobs.Add(new ManagedJob(selection, target, limit * 1048576L, ParallelOption.IsChecked == true && limit == 0) { Detail = T("Sırada", "Queued") });
            QueueList.SelectedIndex = _jobs.Count - 1;
            QueueTab.IsSelected = true;
            Status.Text = T("İş sıraya eklendi.", "Job queued.");
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { Status.Text = ex.Message; }
        finally { _adding = null; AddButton.IsEnabled = !_exiting; Pump(); }
    }
    private void Pump()
    {
        if (_exiting) return;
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
        try
        {
            job.Indeterminate = true; job.Detail = T("Bağlantı hazırlanıyor…", "Resolving link…");
            if (File.Exists(job.Target)) throw new IOException(T("Hedef dosya zaten mevcut.", "Destination file already exists."));
            var selection = job.Selection;
            var uri = await selection.Resolve(cancel.Token);
            string identity = string.Join("|", selection.Product, selection.Release, selection.Architecture, selection.Language, uri.GetLeftPart(UriPartial.Path));
            string partial = job.Target + ".part";
            string hash = await ResumableDownload.RunAsync(_client, uri, partial, identity, ".iso", 100_000_000, null, p =>
            {
                job.Indeterminate = !p.Total.HasValue;
                if (p.Total is > 0) job.Percent = Math.Min(100, p.Received * 100.0 / p.Total.Value);
                job.Detail = $"{p.Received / 1048576.0:F0} / {(p.Total.HasValue ? (p.Total.Value / 1048576.0).ToString("F0") : "?")} MiB · {p.BytesPerSecond / 1048576.0:F1} MiB/s" +
                    (p.Attempt > 0 ? $" · {T("Deneme", "Retry")} {p.Attempt}" : "");
            }, cancel.Token, refreshUrl: selection.Resolve, bytesPerSecond: job.BytesPerSecond, allowParallel: job.Parallel);
            cancel.Token.ThrowIfCancellationRequested();
            // Never overwrite a destination that appeared while the job was running.
            File.Move(partial, job.Target, false);
            job.State = ManagedJobState.Completed; job.Percent = 100;
            job.Detail = T("Tamamlandı · SHA-256: ", "Completed · SHA-256: ") + hash;
            try { MainWindow.RecordDownload(selection.Product, selection.Release, selection.Architecture, selection.Language, job.Target, hash); }
            catch { job.Detail += T(" · Geçmiş kaydedilemedi.", " · History could not be saved."); }
            LoadHistory();
        }
        catch (OperationCanceledException) { job.State = ManagedJobState.Paused; job.Detail = job.Parallel ? T("Duraklatıldı · Paralel parçalar yeniden başlar; tek bağlantı yarım dosyası korunur.", "Paused · Parallel segments restart; single-connection partial is retained.") : T("Duraklatıldı · Yarım dosya korunur.", "Paused · Partial file retained."); }
        catch (Exception ex)
        {
            job.State = ManagedJobState.Failed;
            // Do not store signed URLs or tokens in history or UI diagnostics.
            job.Detail = T("İndirme başarısız. Yeniden deneyebilirsiniz. ", "Download failed. You can retry. ") + ex.GetType().Name;
        }
        finally { job.Cancel = null; job.Indeterminate = false; Pump(); }
    }
    private void Pause_Click(object sender, RoutedEventArgs e)
    {
        if (QueueList.SelectedItem is not ManagedJob job) return;
        if (job.State == ManagedJobState.Running) { job.State = ManagedJobState.Stopping; job.Detail = T("Duraklatılıyor…", "Pausing…"); job.Cancel?.Cancel(); }
        else if (job.State == ManagedJobState.Queued) { job.State = ManagedJobState.Paused; job.Detail = T("Duraklatıldı.", "Paused."); }
        Pump();
    }
    private void Resume_Click(object sender, RoutedEventArgs e)
    {
        if (_owner.UpdateInstallBusy) { Status.Text=T("Güncelleme tamamlanana kadar bekleyin.","Wait for the update to finish."); return; }
        if (QueueList.SelectedItem is ManagedJob job && job.State is ManagedJobState.Paused or ManagedJobState.Failed)
        { job.State = ManagedJobState.Queued; job.Detail = T("Sırada", "Queued"); Pump(); }
    }
    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (QueueList.SelectedItem is ManagedJob job && job.State is not (ManagedJobState.Running or ManagedJobState.Stopping))
        { _jobs.Remove(job); Status.Text = T("İş listeden kaldırıldı; diskten dosya silinmedi.", "Job removed; no disk files deleted."); Pump(); }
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
        foreach (var job in _jobs) job.Cancel?.Cancel();
    }
}
internal enum ManagedJobState { Queued, Running, Stopping, Paused, Failed, Completed }
internal sealed class ManagedJob(ManagedSelection selection, string target, long bytesPerSecond, bool parallel) : INotifyPropertyChanged
{
    internal ManagedSelection Selection { get; } = selection;
    public string Target { get; } = target;
    internal long BytesPerSecond { get; } = bytesPerSecond;
    internal bool Parallel { get; } = parallel;
    internal ManagedJobState State { get; set; }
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
