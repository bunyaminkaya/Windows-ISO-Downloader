using System.Diagnostics;
using System.Windows;
using System.Windows.Navigation;

namespace WindowsISODownloader;

public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();
        App.AttachTitleBarTheme(this);
        AdaptiveWindow.Attach(this, initialWidth: 720, initialHeight: 680, minimumWidth: 360, minimumHeight: 260, centerOwner: true);
        Title = App.T("Text_740cb53032c2");
        AboutVersionText.Text = App.T("Text_92b2c95e99f0") + RuntimeInfo.Version;
        DeveloperText.Text = App.T("Text_ef7cd3929976");
        EmailLabel.Text = App.T("Text_620b685b667f");
        AboutNoticeText.Text = App.T("Text_9e2483cc592f");
        CloseButton.Content = App.T("Text_7d9eb7acb13e");
        OtherProgramsHeading.Text = App.T("AboutOtherPrograms");
        UupStudioTitle.Text = App.T("AboutUupStudioShort");
        UupStudioDescription.Text = App.T("AboutUupStudioDescription");
        UupStudioLinkText.Text = App.T("AboutOpenPage");
        UupStudioLink.ToolTip = App.T("AboutUupStudio");
        TunvekTitle.Text = App.T("AboutTunvekShort");
        TunvekDescription.Text = App.T("AboutTunvekDescription");
        TunvekLinkText.Text = App.T("AboutOpenPage");
        TunvekLink.ToolTip = App.T("AboutTunvek");
        DnsHubTitle.Text = App.T("AboutDnsHubShort");
        DnsHubDescription.Text = App.T("AboutDnsHubDescription");
        DnsHubLinkText.Text = App.T("AboutOpenPage");
        DnsHubLink.ToolTip = App.T("AboutDnsHub");
        DriverBackupTitle.Text = App.T("AboutDriverBackupShort");
        DriverBackupDescription.Text = App.T("AboutDriverBackupDescription");
        DriverBackupLinkText.Text = App.T("AboutOpenPage");
        DriverBackupLink.ToolTip = App.T("AboutDriverBackup");
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private void Link_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true }); }
        catch (Exception ex) { MessageBox.Show(this, App.T("Text_76a113fb9d7b") + ex.Message, App.T("Text_4efca0d10c5f"), MessageBoxButton.OK, MessageBoxImage.Warning); }
        e.Handled = true;
    }
}
