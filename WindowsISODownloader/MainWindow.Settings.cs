using System.Windows;

namespace WindowsISODownloader;

public partial class MainWindow
{
    private SettingsWindow? _settingsWindow;
    private string? _updateStatusKey;
    private string _updateStatusPrefix = "";
    private string _updateStatusSuffix = "";
    private string CurrentUpdateStatus => _updateStatusKey == null ? "" : _updateStatusPrefix + App.T(_updateStatusKey) + _updateStatusSuffix;

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        if (_settingsWindow is { } existing)
        {
            if (existing.WindowState == WindowState.Minimized) existing.WindowState = WindowState.Normal;
            existing.Activate();
            return;
        }
        var settings = new SettingsWindow(this) { Owner = this };
        _settingsWindow = settings;
        settings.Closed += (_, _) => { if (ReferenceEquals(_settingsWindow, settings)) _settingsWindow = null; };
        RefreshSettingsState();
        // Modeless, so the download manager can still use the main-screen selections.
        settings.Show();
    }
    internal void RefreshSettingsState()
    {
        if (SettingsButton == null || SettingsButtonText == null || UpdateNoticeDot == null) return;
        SettingsButtonText.Text = Translate("Ayarlar", "Settings");
        UpdateNoticeDot.Visibility = _availableUpdate == null ? Visibility.Collapsed : Visibility.Visible;
        SettingsButton.ToolTip = _availableUpdate == null ? null :
            Translate("Yeni sürüm mevcut: ", "Update available: ") + _availableUpdate.Tag;
        System.Windows.Automation.AutomationProperties.SetName(SettingsButton,
            SettingsButtonText.Text + (_availableUpdate == null ? "" : " · " + SettingsButton.ToolTip));
        _settingsWindow?.RefreshState(
            _availableUpdate == null ? App.T("Text_f26f3275e735") : App.T("Text_628f63a67cbb"),
            CurrentUpdateStatus, _checkingUpdate, _cancel == null && !_installingUpdate);
        _settingsWindow?.RefreshUpdateProgress(_updatePercent,_updateCancellation!=null,_installingUpdate);
    }
    private void SetUpdateStatus(string? resourceKey, string prefix = "", string suffix = "")
    {
        _updateStatusKey = resourceKey;
        _updateStatusPrefix = prefix;
        _updateStatusSuffix = suffix;
        RefreshSettingsState();
    }
}
