using System.Diagnostics;
using System.Windows;
using System.Windows.Navigation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Documents;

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
        LicensesButton.Content = App.Language == "en" ? "Licenses and source code" : "Lisanslar ve kaynak kod";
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

    private void LicensesButton_Click(object sender, RoutedEventArgs e)
    {
        var window=new Window { Owner=this, Title=App.Language=="en"?"Licenses and source code":"Lisanslar ve kaynak kod",
            Width=720,Height=600,MinWidth=360,MinHeight=260,WindowStartupLocation=WindowStartupLocation.CenterOwner,
            FontFamily=FontFamily,FontSize=14,Icon=Icon };
        window.SetResourceReference(BackgroundProperty,"BgBrush");
        window.SetResourceReference(ForegroundProperty,"TextBrush");
        App.AttachTitleBarTheme(window);
        AdaptiveWindow.Attach(window,initialWidth:720,initialHeight:600,minimumWidth:360,minimumHeight:260,centerOwner:true);
        var panel=new DockPanel { Margin=new Thickness(16) };
        var source=new TextBlock { TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,12) };
        var link=new Hyperlink(new Run(App.Language=="en"?"Fido source and release packages":"Fido kaynak kodu ve yayın paketleri"))
        { NavigateUri=new Uri("https://github.com/bunyaminkaya/Windows-ISO-Downloader/releases/latest") };
        link.SetResourceReference(Hyperlink.ForegroundProperty,"Accent2Brush");
        link.RequestNavigate+=Link_RequestNavigate;
        source.Inlines.Add(link);
        DockPanel.SetDock(source,Dock.Top);panel.Children.Add(source);
        var close=new Button{Content=App.T("Text_7d9eb7acb13e"),MinWidth=96,Padding=new Thickness(12,7,12,7),
            HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};
        close.Click+=(_,_)=>window.Close();DockPanel.SetDock(close,Dock.Bottom);panel.Children.Add(close);
        var tabs=new TabControl();
        foreach(var item in new[]{("Fido – GPL-3.0-or-later","FIDO-LICENSE.txt"),("Inter – SIL OFL","INTER-OFL.txt")})
        {
            var text=new TextBox{Text=RuntimeInfo.ReadLicense(item.Item2),IsReadOnly=true,TextWrapping=TextWrapping.Wrap,
                VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,
                Padding=new Thickness(10),AcceptsReturn=true};
            text.SetResourceReference(BackgroundProperty,"PanelBrush");
            text.SetResourceReference(ForegroundProperty,"TextBrush");
            tabs.Items.Add(new TabItem{Header=item.Item1,Content=text,Padding=new Thickness(12,7,12,7)});
        }
        panel.Children.Add(tabs);window.Content=panel;window.ShowDialog();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private void Link_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true }); }
        catch (Exception ex) { MessageBox.Show(this, App.T("Text_76a113fb9d7b") + ex.Message, App.T("Text_4efca0d10c5f"), MessageBoxButton.OK, MessageBoxImage.Warning); }
        e.Handled = true;
    }
}
