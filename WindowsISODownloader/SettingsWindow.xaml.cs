using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace WindowsISODownloader;

public partial class SettingsWindow : Window
{
    private readonly MainWindow _owner;
    private bool _initializing = true;
    private static string T(string tr, string en) => App.Language == "en" ? en : tr;

    internal SettingsWindow(MainWindow owner)
    {
        _owner = owner;
        InitializeComponent();
        App.AttachTitleBarTheme(this);
        // Reserve enough initial height for the full list including the normal
        // one-line update status. Smaller work areas may scroll automatically.
        AdaptiveWindow.Attach(this, initialWidth: 610, initialHeight: 680, minimumWidth: 360, minimumHeight: 330, centerOwner: true);
        UiLanguageCombo.SelectedIndex = App.Language == "en" ? 1 : 0;
        RefreshThemeSelection();
        _initializing = false;
        Localize();
        App.LanguageChanged += Localize;
        App.ThemeChanged += RefreshThemeSelection;
        Closed += (_, _) =>
        {
            App.LanguageChanged -= Localize;
            App.ThemeChanged -= RefreshThemeSelection;
        };
        SizeChanged += (_, _) => CloseDropdowns();
        LocationChanged += (_, _) => CloseDropdowns();
        StateChanged += (_, _) => CloseDropdowns();
        DpiChanged += (_, _) => CloseDropdowns();
    }
    private void CloseDropdowns() => UiLanguageCombo.IsDropDownOpen = false;
    private void RefreshThemeSelection()
    {
        bool previous = _initializing;
        _initializing = true;
        try
        {
            var selected = App.ThemeMode switch { "Dark" => DarkTheme, "Light" => LightTheme, _ => SystemTheme };
            selected.IsChecked = true;
        }
        finally { _initializing = previous; }
    }
    private void Localize()
    {
        Title = Heading.Text = T("Ayarlar", "Settings");
        PreferencesHeading.Text = T("Görünüm ve dil", "Appearance and language");
        InterfaceLanguageLabel.Text = T("Arayüz dili", "Interface language");
        ThemeLabel.Text = T("Tema", "Theme");
        LightThemeLabel.Text = App.T("Text_dbcd5e7bb7a0");
        DarkThemeLabel.Text = App.T("Text_60acc53f13a5");
        SystemThemeLabel.Text = App.T("Text_6725e7bbcd28");
        AutomationProperties.SetName(LightTheme, LightThemeLabel.Text);
        AutomationProperties.SetName(DarkTheme, DarkThemeLabel.Text);
        AutomationProperties.SetName(SystemTheme, SystemThemeLabel.Text);
        ToolsHeading.Text = T("Güncelleme ve araçlar", "Updates and tools");
        UpdateTitle.Text = App.T("Text_f26f3275e735");
        AutomationProperties.SetName(UpdateButton, UpdateTitle.Text);
        UpdateDescription.Text = T("Yüklü sürüm: ", "Installed version: ") + RuntimeInfo.Version;
        ManagedDownloadsTitle.Text = T("İndirme yöneticisi ve geçmiş", "Download manager and history");
        ManagedDownloadsDescription.Text = T("İndirmeleri, sırayı ve tamamlanan dosyaları yönetin.", "Manage downloads, the queue and completed files.");
        AutomationProperties.SetName(ManagedDownloadsButton, ManagedDownloadsTitle.Text);
        AutomationProperties.SetHelpText(ManagedDownloadsButton, ManagedDownloadsDescription.Text);
        SystemToolsTitle.Text = T("ISO ve sistem araçları", "ISO and system tools");
        SystemToolsDescription.Text = T("ISO içeriğini ve Windows 11 uyumluluğunu kontrol edin.", "Inspect ISO contents and Windows 11 compatibility.");
        AutomationProperties.SetName(SystemToolsButton, SystemToolsTitle.Text);
        AutomationProperties.SetHelpText(SystemToolsButton, SystemToolsDescription.Text);
        SavedHint.Text = T("Değişiklikler otomatik kaydedilir.", "Changes are saved automatically.");
        CloseButton.Content = T("Kapat", "Close");
        CancelUpdateButton.Content = T("Güncellemeyi iptal et","Cancel update");
        _initializing = true;
        UiLanguageCombo.SelectedIndex = App.Language == "en" ? 1 : 0;
        _initializing = false;
        _owner.RefreshSettingsState();
    }
    internal void RefreshState(string updateCaption, string status, bool checking, bool canChangeLanguage)
    {
        UpdateTitle.Text = updateCaption;
        AutomationProperties.SetName(UpdateButton, updateCaption);
        UpdateButton.IsEnabled = !checking;
        if (checking && string.IsNullOrWhiteSpace(status))
            status = T("Güncellemeler kontrol ediliyor…", "Checking for updates…");
        UpdateStatus.Text = status;
        UpdateStatusCard.Visibility = string.IsNullOrWhiteSpace(status) ? Visibility.Collapsed : Visibility.Visible;
        AutomationProperties.SetHelpText(UpdateButton, string.IsNullOrWhiteSpace(status) ? UpdateDescription.Text : status);
        UiLanguageCombo.IsEnabled = canChangeLanguage;
        UiLanguageCombo.ToolTip = canChangeLanguage ? null : T("Arayüz dili, aktif indirme bitince değiştirilebilir.", "Interface language can be changed after the active download finishes.");
    }
    internal void RefreshUpdateProgress(int? percent,bool canCancel,bool installing)
    {
        UpdateProgressRow.Visibility=percent.HasValue?Visibility.Visible:Visibility.Collapsed;
        UpdateProgressBar.Value=percent??0;
        UpdateProgressText.Text=(percent??0).ToString()+"%";
        CancelUpdateButton.Visibility=canCancel?Visibility.Visible:Visibility.Collapsed;
        ManagedDownloadsButton.IsEnabled=!installing;
        SystemToolsButton.IsEnabled=!installing;
    }
    private void CancelUpdateButton_Click(object sender,RoutedEventArgs e) => _owner.CancelUpdateDownload();
    private void UiLanguageCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_initializing && UiLanguageCombo.SelectedItem is ComboBoxItem item && item.Tag is string language)
            App.SetLanguage(language);
    }
    private void ThemeOption_Checked(object sender, RoutedEventArgs e)
    {
        if (!_initializing && sender is RadioButton { Tag: string theme, IsChecked: true } && App.ThemeMode != theme)
            App.SetTheme(theme);
    }
    private async void UpdateButton_Click(object sender, RoutedEventArgs e) => await _owner.HandleUpdateRequestAsync();
    private void ManagedDownloadsButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
        _owner.OpenManagedDownloads();
    }
    private void SystemToolsButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
        _owner.OpenSystemTools();
    }
    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        if (UiLanguageCombo.IsDropDownOpen)
            CloseDropdowns();
        else Close();
        e.Handled = true;
    }
}
