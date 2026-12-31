using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using ChevronPath = System.Windows.Shapes.Path;
using System.Windows.Media;
using WindowsISODownloader;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Build and arrange the actual WPF XAML, without showing an interactive
        // window, downloading ISOs, or relying on the CI monitor's resolution.
        // App.xaml is compiled for the exact App type in the application assembly.
        // A derived type in this test assembly cannot load that BAML. Use the
        // internal constructor that suppresses normal startup, not a subclass.
        var app = (App)Activator.CreateInstance(typeof(App), BindingFlags.Instance | BindingFlags.NonPublic,
            null, new object[] { false }, null)!;
        app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        app.InitializeComponent();
        app.Dispatcher.Invoke(new Action(() => {}), System.Windows.Threading.DispatcherPriority.ContextIdle);
        if (app.GetType() != typeof(App) || app.Windows.Count != 0 || app.MainWindow != null ||
            app.Resources["AppFont"] is not FontFamily)
            throw new InvalidOperationException("Isolated App.xaml startup preflight failed.");
        Console.WriteLine("PASS: original compiled App.xaml loaded; normal startup suppressed; no window opened.");
        var window = (MainWindow)Activator.CreateInstance(typeof(MainWindow),
            BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { false }, null)!;
        T Find<T>(string name) where T : FrameworkElement => (T)window.FindName(name);
        var viewport = Find<ViewportFitDecorator>("MainViewport");
        var header = Find<Grid>("HeaderGrid");
        var selection = Find<Grid>("SelectionGrid");
        var product = Find<ComboBox>("ProductCombo");
        var version = Find<ComboBox>("VersionCombo");
        var result = Find<Border>("ResultPanel");
        var hash = Find<TextBox>("HashValue");
        var expected = Find<TextBox>("ExpectedHash");
        var compare = Find<Button>("HashCompareButton");
        var shell = Find<Grid>("MainShell");
        var statusBar = Find<Border>("DeveloperStatusBar");
        var developerText = Find<TextBlock>("DeveloperStatusText");
        var siteText = Find<TextBlock>("DeveloperSiteText");
        var siteLink = (System.Windows.Documents.Hyperlink)window.FindName("DeveloperSiteLink");
        var aboutButton = Find<Button>("AboutButton");
        var headerActions = Find<UniformGrid>("HeaderActions");
        var settingsButton = Find<Button>("SettingsButton");
        Find<TextBlock>("SubtitleText").Text = "Ürün, sürüm, mimari ve dili seçerek indirin.";
        Find<TextBlock>("DetailsText").Text = "6371 MB / 8289 MB  •  37,8 MB/s  •  Kalan: 00:00:50";
        Find<TextBlock>("HashHint").Text = "SHA-256: hesaplanan değer; güvenilir kaynaktaki değerle karşılaştırın.";
        Find<TextBlock>("ExpectedHashLabel").Text = "Beklenen SHA-256 (isteğe bağlı)";
        hash.Text = expected.Text = new string('A', 64);
        // Detach from Window sizing: test precise client-area DIPs, including
        // virtual 125%, 150%, 200% DPI resolutions.
        window.Content = null;

        Rect Bounds(FrameworkElement e) => e.TransformToAncestor(shell)
            .TransformBounds(new Rect(new Point(0, 0), e.RenderSize));
        void Ensure(bool condition, string detail) { if (!condition) throw new InvalidOperationException(detail); }

        IEnumerable<T> Visuals<T>(DependencyObject root) where T : DependencyObject
        {
            if (root is T match) yield return match;
            for (int i=0; i<VisualTreeHelper.GetChildrenCount(root); i++)
                foreach (var child in Visuals<T>(VisualTreeHelper.GetChild(root,i))) yield return child;
        }
        void CheckSurface(Control control, string surfaceName, string presenterName)
        {
            if (control.ActualWidth <= 0 || control.ActualHeight <= 0 || control.Visibility != Visibility.Visible) return;
            control.ApplyTemplate();
            var surface=(Border)control.Template.FindName(surfaceName,control);
            var presenter=(ContentPresenter)control.Template.FindName(presenterName,control);
            var r=surface.TransformToAncestor(control).TransformBounds(new Rect(new Point(),surface.RenderSize));
            Ensure(r.Width>0 && r.Height>0 && r.Left>=-1.5 && r.Top>=-1.5 && r.Right<=control.ActualWidth+1.5 && r.Bottom<=control.ActualHeight+1.5,
                "Clipped button/tab border: "+control.Name+" "+r);
            Ensure(presenter.ActualWidth+1.5>=presenter.DesiredSize.Width && presenter.ActualHeight+1.5>=presenter.DesiredSize.Height,
                "Clipped button/tab content: "+control.Name);
        }
        void CheckButtons(DependencyObject root)
        {
            foreach(var b in Visuals<Button>(root)) CheckSurface(b,"ButtonSurface","ButtonContent");
        }
        void CheckTabs(TabControl tabs)
        {
            tabs.ApplyTemplate();
            var panel=(WrapPanel)tabs.Template.FindName("HeaderPanel",tabs);
            foreach(var tab in tabs.Items.OfType<TabItem>())
            {
                CheckSurface(tab,"TabSurface","TabHeaderContent");
                var r=tab.TransformToAncestor(panel).TransformBounds(new Rect(new Point(),tab.RenderSize));
                Ensure(r.Left>=-1.5 && r.Right<=panel.ActualWidth+1.5 && r.Top>=-1.5 && r.Bottom<=panel.ActualHeight+1.5,
                    "Tab outside its measured wrap panel: "+tab.Header);
            }
        }
        int count = 0;
        foreach (bool completed in new[] { false, true })
        {
            result.Visibility = completed ? Visibility.Visible : Visibility.Collapsed;
            foreach (var (width, height) in new[] {
                         (1280d, 655d), (1920d, 980d), (900d, 430d), (720d, 420d),
                         (1280d, 930d), (625d, 450d), (1900d, 420d), (1500d, 800d),
                         (1024d, 560d), (1280d, 655d) })
            {
                // Width and height vary repeatedly in both directions, with
                // and without the completed-download result panel.
                var size = new Size(width, height);
                shell.Measure(size);
                shell.Arrange(new Rect(new Point(0, 0), size));
                shell.UpdateLayout();
                CheckButtons(shell);
                var matrix = ((UIElement)viewport.Child).RenderTransform.Value;
                Ensure(matrix.M11 > 0 && Math.Abs(matrix.M11 - matrix.M22) < 1e-6, "Nonuniform scaling");
                var elements = new List<FrameworkElement> { header, selection, product, version, statusBar, developerText, siteText, headerActions, settingsButton, aboutButton };
                if (completed) elements.AddRange(new FrameworkElement[] { result, hash, expected, compare });
                foreach (var el in elements)
                {
                    var r = Bounds(el);
                    Ensure(r.Width > 0 && r.Height > 0 && r.Left >= -1.5 && r.Top >= -1.5 &&
                           r.Right <= width + 1.5 && r.Bottom <= height + 1.5,
                           $"Clipping at {width}x{height}: {el.Name} {r}");
                    count++;
                }
                var settingsBounds = Bounds(settingsButton);
                var aboutBounds = Bounds(aboutButton);
                Ensure(Math.Abs(settingsBounds.Top-aboutBounds.Top)<=1.5 &&
                       Math.Abs(settingsBounds.Width-aboutBounds.Width)<=1.5 &&
                       Math.Abs(settingsBounds.Height-aboutBounds.Height)<=1.5 &&
                       aboutBounds.Left>=settingsBounds.Right-1.5,
                       "Settings and About header buttons must be equal and adjacent");
                var footerBounds = Bounds(statusBar);
                var devBounds = Bounds(developerText);
                var webBounds = Bounds(siteText);
                Ensure(Math.Abs(footerBounds.Left)<=1.5 && Math.Abs(footerBounds.Right-width)<=1.5 &&
                       Math.Abs(footerBounds.Bottom-height)<=1.5 && Math.Abs(Bounds(viewport).Bottom-footerBounds.Top)<=1.5,
                       "Developer status bar must fill the bottom edge independently of scaling");
                Ensure(footerBounds.Height>=33 && developerText.FontSize==13 &&
                       devBounds.Right<=webBounds.Left+1.5 && devBounds.Top>=footerBounds.Top &&
                       webBounds.Bottom<=footerBounds.Bottom, "Footer text or native font clipped");
                Ensure(Bounds(completed ? result : Find<WrapPanel>("DownloadActions")).Bottom<=footerBounds.Top+1.5,
                       "Main content overlaps fixed footer");
                Ensure(window.FindName("SiteBanner")==null && siteLink.NavigateUri.AbsoluteUri=="https://bunyaminkaya.com/",
                       "Removed banner or missing website link");
                Ensure(Math.Abs(Bounds(product).Left - Bounds(version).Left) <= 1.5, "Selection controls misaligned");
                if (completed)
                {
                    var e = Bounds(expected);
                    var c = Bounds(compare);
                    Ensure(Math.Abs(e.Top - c.Top) <= 1.5 && Math.Abs(e.Height - c.Height) <= 1.5, "Hash and comparison button mismatch");
                }
            }
        }
        Console.WriteLine($"PASS: {count} actual WPF element-bounds checks across resized client areas.");
        // Instantiate the real new manager XAML without networking or writes.
        var assembly = typeof(MainWindow).Assembly;
        var historyType = assembly.GetType("WindowsISODownloader.DownloadHistory", true)!;
        var store = Activator.CreateInstance(historyType, BindingFlags.Instance | BindingFlags.NonPublic, null,
            new object?[] { System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wid-viewport-" + Guid.NewGuid() + ".json") }, null)!;
        using var client = new System.Net.Http.HttpClient();
        var manager = (Window)Activator.CreateInstance(typeof(DownloadManagerWindow), BindingFlags.Instance | BindingFlags.NonPublic, null,
            new[] { (object)window, client, store }, null)!;
        var managerRoot = (FrameworkElement)manager.Content;
        var tabs = (TabControl)manager.FindName("ManagerTabs");
        var queueTab = (TabItem)manager.FindName("QueueTab");
        var historyTab = (TabItem)manager.FindName("HistoryTab");
        var limit = (ComboBox)manager.FindName("Limit");
        manager.Content = null;
        foreach (var size in new[] { new Size(530, 420), new Size(820, 620), new Size(1280, 800) })
        {
            managerRoot.Measure(size); managerRoot.Arrange(new Rect(new Point(), size)); managerRoot.UpdateLayout();
            CheckTabs(tabs); CheckButtons(managerRoot);
            Ensure(managerRoot.ActualWidth <= size.Width && managerRoot.ActualHeight <= size.Height, "Manager layout exceeds client area");
        }
        // Verify the actual embedded font resolves to the packaged Inter family,
        // not a fallback system font, and supports Turkish letters.
        var inter = (FontFamily)app.Resources["AppFont"];
        var regular = new Typeface(inter, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        Ensure(regular.TryGetGlyphTypeface(out var glyph), "Embedded Inter typeface could not be opened");
        Ensure(glyph.FamilyNames.Values.Any(n => n.Equals("Inter", StringComparison.OrdinalIgnoreCase)), "Inter resolved to a fallback family");
        Ensure(glyph.FontUri.ToString().Contains("Assets/Fonts/Inter_", StringComparison.OrdinalIgnoreCase), "Inter is not loaded from the packaged font resources");
        Ensure("ÇĞİÖŞÜçğıöşü".All(c => glyph.CharacterToGlyphMap.ContainsKey(c)), "Inter is missing a Turkish glyph");

        limit.ApplyTemplate();
        var toggle = (ToggleButton)limit.Template.FindName("Toggle", limit);
        toggle.ApplyTemplate();
        var valueText = (TextBlock)toggle.Template.FindName("SelectedValueText", toggle);
        var chevron = (ChevronPath)toggle.Template.FindName("DropDownChevron", toggle);
        Ensure(valueText.FontSize == 14 && valueText.FontFamily.Source == inter.Source, "Speed menu does not match the Inter 14 DIP toolbar");
        Ensure(chevron.Data != null && product.FontSize == 20, "Shared vector arrow or main menu dimensions missing");
        
        // Exercise the two tab states in both palettes without writing user theme settings.
        var themeProperty = typeof(App).GetProperty("ThemeMode", BindingFlags.Static | BindingFlags.NonPublic)!;
        var applyTheme = typeof(App).GetMethod("ApplyTheme", BindingFlags.Static | BindingFlags.NonPublic)!;
        // Resource dictionary invalidation walks the application's connected
        // window trees, not detached roots used for the exact-DIP geometry tests.
        // Reconnect the real trees before changing the real app palette; do not
        // inject brushes into individual controls or replace their bindings.
        void ApplyPalette(string theme, Action? verifyConnected, params (Window Host, FrameworkElement Root)[] views)
        {
            foreach (var (host, root) in views)
                host.Content = root;
            try
            {
                themeProperty.GetSetMethod(true)!.Invoke(null, new object[] { theme });
                applyTheme.Invoke(null, null);
                // Allow resource/binding invalidations to complete. The isolated
                // App constructor prevents this from starting the real program.
                app.Dispatcher.Invoke(new Action(() => {}), System.Windows.Threading.DispatcherPriority.ContextIdle);
                foreach (var (_, root) in views)
                    root.UpdateLayout();
                verifyConnected?.Invoke();
            }
            finally
            {
                // Native window sizing must not affect the exact-DIP tests.
                foreach (var (host, _) in views)
                    host.Content = null;
            }
        }
        foreach (var theme in new[] { "Dark", "Light" })
        {
            ApplyPalette(theme, () =>
            {
                var expectedBg = ((SolidColorBrush)app.Resources["BgBrush"]).Color;
                var expectedMuted = ((SolidColorBrush)app.Resources["MutedBrush"]).Color;
                Ensure(expectedBg == (Color)ColorConverter.ConvertFromString(theme == "Dark" ? "#181B21" : "#F7F9FC") &&
                       expectedMuted == (Color)ColorConverter.ConvertFromString(theme == "Dark" ? "#B8C0CC" : "#586577"),
                       $"The actual application palette was not activated for {theme}: {expectedBg}, {expectedMuted}");
                Ensure(window.Background is SolidColorBrush windowBrush && windowBrush.Color == expectedBg &&
                       statusBar.Background is SolidColorBrush footerBrush && footerBrush.Color == expectedBg &&
                       statusBar.BorderThickness == new Thickness(0),
                       $"Status bar must seamlessly match the window in {theme}: expected {expectedBg}; window {window.Background}; footer {statusBar.Background}; divider {statusBar.BorderThickness}");
                Ensure(developerText.Foreground is SolidColorBrush devBrush && devBrush.Color == expectedMuted &&
                       siteLink.Foreground is SolidColorBrush siteBrush && siteBrush.Color == devBrush.Color,
                       $"Status bar text did not follow {theme}: expected {expectedMuted}; text {developerText.Foreground}; link {siteLink.Foreground}");
                Console.WriteLine($"PASS: connected status bar palette {theme}, background {expectedBg}, divider 0.");
            }, (window, shell), (manager, managerRoot));
            shell.Measure(new Size(1280,655)); shell.Arrange(new Rect(new Point(),new Size(1280,655))); shell.UpdateLayout();
            for (int selected = 0; selected < 2; selected++)
            {
                tabs.SelectedIndex = selected;
                managerRoot.Measure(new Size(820, 620));
                managerRoot.Arrange(new Rect(new Point(), new Size(820, 620)));
                managerRoot.UpdateLayout();
                CheckTabs(tabs); CheckButtons(managerRoot);
                foreach (var tab in new[] { queueTab, historyTab })
                {
                    tab.ApplyTemplate();
                    var surface = (Border)tab.Template.FindName("TabSurface", tab);
                    var expectedBrush = (SolidColorBrush)app.Resources[tab.IsSelected ? "SelectedBrush" : "Panel2Brush"];
                    Ensure(surface.Background is SolidColorBrush brush && brush.Color == expectedBrush.Color,
                        "Tab surface did not follow " + theme + " palette");
                }
                Ensure(queueTab.IsSelected == (selected == 0) && historyTab.IsSelected == (selected == 1), "Tab selection failed");
            }
        }
        // Use fixture data only; never query or change the runner's actual hardware.
        var hardwareType = assembly.GetType("WindowsISODownloader.HardwareSnapshot",true)!;
        var sample = Activator.CreateInstance(hardwareType,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,null,
            new object?[]{"Fixture CPU",4,2800,64,2L*1024*1024*1024,true,256_000_000_000L,30_000_000_000L,true,"1.2",true,"unknown","UEFI",9,64_000_000_000L},null)!;
        var langProperty = typeof(App).GetProperty("Language",BindingFlags.Static|BindingFlags.NonPublic)!;
        var initialLanguage = langProperty.GetValue(null);
        foreach (var language in new[] { "tr", "en" })
        {
            langProperty.GetSetMethod(true)!.Invoke(null,new object[]{language});
            var preferences = (Window)Activator.CreateInstance(typeof(SettingsWindow),BindingFlags.Instance|BindingFlags.NonPublic,null,new object[]{window},null)!;
            Ensure(preferences.FontFamily.Source==inter.Source,"Settings font mismatch");
            Ensure(preferences.Width==610 && preferences.Height==680,"Settings initial dimensions must reserve space for update status");
            var preferenceRoot=(FrameworkElement)preferences.Content;
            var uiLanguage=(ComboBox)preferences.FindName("UiLanguageCombo");
            var themeOptions = new[] { (RadioButton)preferences.FindName("LightTheme"), (RadioButton)preferences.FindName("DarkTheme"), (RadioButton)preferences.FindName("SystemTheme") };
            Ensure(uiLanguage.SelectedIndex==(language=="en"?1:0) && themeOptions.Count(r=>r.IsChecked==true)==1,"Settings initialization");
            var settingsScroll=(ScrollViewer)preferences.FindName("SettingsScroll");
            var settingsScrollContent=(StackPanel)preferences.FindName("SettingsScrollContent");
            var updateTitle=(TextBlock)preferences.FindName("UpdateTitle");
            var statusCard=(Border)preferences.FindName("UpdateStatusCard");
            typeof(SettingsWindow).GetMethod("RefreshState",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(preferences,new object[]{"Update test","v9.9.9",true,false});
            Ensure(!((Button)preferences.FindName("UpdateButton")).IsEnabled &&
                !uiLanguage.IsEnabled && ((TextBlock)preferences.FindName("UpdateStatus")).Text=="v9.9.9" &&
                updateTitle.Text=="Update test" && statusCard.Visibility==Visibility.Visible,"Settings update/download state");
            typeof(SettingsWindow).GetMethod("RefreshState",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(preferences,new object[]{"Update test","",false,true});
            typeof(SettingsWindow).GetMethod("RefreshUpdateProgress",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(preferences,new object?[]{42,true,true});
            Ensure(((ProgressBar)preferences.FindName("UpdateProgressBar")).Value==42 &&
                ((Button)preferences.FindName("CancelUpdateButton")).Visibility==Visibility.Visible &&
                !((Button)preferences.FindName("ManagedDownloadsButton")).IsEnabled,"Update progress and operation guard");
            typeof(SettingsWindow).GetMethod("RefreshUpdateProgress",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(preferences,new object?[]{null,false,false});
            preferences.Content=null;
            foreach (var theme in new[]{"Dark","Light"})
            {
                ApplyPalette(theme, null, (preferences, preferenceRoot));
                Ensure(themeOptions.Count(r=>r.IsChecked==true)==1 &&
                    (string)themeOptions.Single(r=>r.IsChecked==true).Tag==theme, "Theme tile selection or live theme refresh");
                foreach (var size in new[]{new Size(360,330),new Size(530,540),new Size(590,600),new Size(700,650)})
                {
                    preferenceRoot.Measure(size); preferenceRoot.Arrange(new Rect(new Point(),size)); preferenceRoot.UpdateLayout();
                    // Scrollbar visibility may change during arrange; allow the
                    // conditional gutter to settle before checking its margin.
                    preferenceRoot.UpdateLayout();
                    Ensure(Math.Abs(settingsScrollContent.Margin.Right-
                        (settingsScroll.ComputedVerticalScrollBarVisibility==Visibility.Visible ? 18 : 0))<0.1,
                        "Settings scrollbar spacing is not equal to the left gutter");
                    CheckButtons(preferenceRoot);
                    Ensure(preferenceRoot.ActualWidth<=size.Width && preferenceRoot.ActualHeight<=size.Height,"Settings bounds");
                    foreach (var option in themeOptions)
                    {
                        option.ApplyTemplate();
                        var mark=(ChevronPath)option.Template.FindName("SelectedMark",option);
                        var surface=(Border)option.Template.FindName("OptionSurface",option);
                        Ensure(mark.Visibility==(option.IsChecked==true?Visibility.Visible:Visibility.Collapsed),"Theme selection icon");
                        var expectedFill=(SolidColorBrush)app.Resources[option.IsChecked==true?"SelectedBrush":"Panel2Brush"];
                        Ensure(surface.Background is SolidColorBrush actualFill && actualFill.Color==expectedFill.Color,"Theme tile palette");
                    }
                    if(size.Width>=590 && size.Height>=600)
                        Ensure(settingsScroll.ScrollableHeight<=1.5,"Regular settings viewport must not require scrolling");
                }
                // The normal update status is present on first opening if a check
                // has already completed; do not test only the empty-status case.
                var statusText=language=="tr"?"Güncel sürümü kullanıyorsunuz.":"You are using the latest version.";
                typeof(SettingsWindow).GetMethod("RefreshState",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(preferences,
                    new object[]{language=="tr"?"Güncellemeleri kontrol et":"Check for updates",statusText,false,true});
                var openingSize=new Size(594,640); // nominal 610x680 minus window chrome
                preferenceRoot.Measure(openingSize); preferenceRoot.Arrange(new Rect(new Point(),openingSize)); preferenceRoot.UpdateLayout();
                preferenceRoot.UpdateLayout();
                Ensure(statusCard.Visibility==Visibility.Visible && settingsScroll.ScrollableHeight<=1.5 &&
                    settingsScroll.ComputedVerticalScrollBarVisibility!=Visibility.Visible && settingsScrollContent.Margin.Right==0,
                    "Opening settings with the normal update status should not scroll");
                var compactSize=new Size(360,330);
                preferenceRoot.Measure(compactSize); preferenceRoot.Arrange(new Rect(new Point(),compactSize)); preferenceRoot.UpdateLayout();
                Ensure(settingsScroll.ScrollableHeight>0 && settingsScroll.ComputedVerticalScrollBarVisibility==Visibility.Visible,
                    "Settings must still scroll if the display or resized window is too small");
                typeof(SettingsWindow).GetMethod("RefreshState",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(preferences,new object[]{"Update test","",false,true});
            }
            preferences.Close();
            var tools = new SystemToolsWindow();
            Ensure(tools.FontFamily.Source == inter.Source, "System tools font mismatch");
            var toolsTabs = (TabControl)tools.FindName("ToolsTabs");
            Ensure(toolsTabs.Items.Count==2,"Cancelled tools remain in UI");
            var toolsRoot = (FrameworkElement)tools.Content;
            var hardwareRows = (ItemsControl)tools.FindName("HardwareRows");
            typeof(SystemToolsWindow).GetMethod("ShowCompatibilityResults",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(tools,new[]{sample});
            Ensure(hardwareRows.Items.Count==13,"Missing hardware table rows");
            tools.Content = null;
            foreach (var theme in new[] { "Dark", "Light" })
            {
                ApplyPalette(theme, null, (tools, toolsRoot));
                foreach (var size in new[] { new Size(540,420), new Size(1100,760), new Size(1280,800) })
                for (int i=0; i<2; i++)
                {
                    toolsTabs.SelectedIndex=i;
                    toolsRoot.Measure(size);
                    toolsRoot.Arrange(new Rect(new Point(),size));
                    toolsRoot.UpdateLayout();
                    CheckTabs(toolsTabs); CheckButtons(toolsRoot);
                    Ensure(toolsRoot.ActualWidth<=size.Width && toolsRoot.ActualHeight<=size.Height, "System tools bounds");
                    if(i==1)
                    {
                        var matrixScroll=(ScrollViewer)tools.FindName("HardwareScroll");
                        toolsRoot.UpdateLayout();
                        Ensure(matrixScroll.ScrollableWidth > 0 == (size.Width == 540), "Comparison horizontal viewport should only scroll when narrow");
                        var paths = Visuals<ChevronPath>(hardwareRows).ToList();
                        Ensure(paths.Count >= 13*3, "Missing comparison status indicators");
                        foreach(var status in new[]{"Pass","Fail","Review"})
                        {
                            var expectedBrush = (SolidColorBrush)app.Resources["Check"+status+"Brush"];
                            Ensure(paths.Any(p => p.Stroke is SolidColorBrush brush && brush.Color==expectedBrush.Color),
                                "Missing "+status+" hardware status in "+theme);
                        }
                        Ensure(Visuals<TextBlock>(hardwareRows).Any(t=>t.Text=="4 GB" &&
                            t.Foreground is SolidColorBrush brush &&
                            brush.Color==((SolidColorBrush)app.Resources["CheckFailBrush"]).Color),
                            "Failed RAM minimum not highlighted");
                    }
                }
            }
            tools.Close();
        }
        langProperty.GetSetMethod(true)!.Invoke(null,new[]{initialLanguage});
        Console.WriteLine("PASS: tool button and tab borders, hardware icons and minimums, both themes and UI languages.");
        var about = new AboutWindow();
        Ensure(about.FontFamily.Source == inter.Source, "About window is not using Inter");
        foreach (var name in new[] { "UupStudio", "Tunvek", "DnsHub", "DriverBackup" })
        {
            Ensure(((TextBlock)about.FindName(name + "Description")).Text.Length > 20, "Missing program description: " + name);
            Ensure(((System.Windows.Documents.Hyperlink)about.FindName(name + "Link")).NavigateUri.Host == "bunyaminkaya.com", "Program link changed");
        }
        var aboutRoot = (FrameworkElement)about.Content;
        about.Content=null;
        foreach(var size in new[]{new Size(360,260),new Size(720,680),new Size(1000,800)})
        {
            aboutRoot.Measure(size); aboutRoot.Arrange(new Rect(new Point(),size)); aboutRoot.UpdateLayout();
            CheckButtons(aboutRoot);
        }
        about.Close();
        // Dynamically created Office save button uses the same implicit style.
        var officeButton = new Button { Content="Kaydet ve seçilen Office seçeneklerini uygula" };
        officeButton.Measure(new Size(220,300));
        officeButton.Arrange(new Rect(new Point(),officeButton.DesiredSize));
        officeButton.UpdateLayout();
        CheckSurface(officeButton,"ButtonSurface","ButtonContent");
        Console.WriteLine("PASS: packaged Inter with Turkish glyphs, speed text, shared vector chevron, both tab states/themes, About descriptions.");
        // Drive the real queue pump with gated fake resolvers. No network or disk download is made.
        TestQueue(window, manager, assembly, Ensure);
        manager.Close();
        Console.WriteLine("PASS: download manager XAML constructed and arranged without active downloads.");
        app.Shutdown();
    }
    private static void TestQueue(MainWindow owner, Window manager, Assembly assembly, Action<bool,string> ensure)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var jobs = (System.Collections.IList)typeof(DownloadManagerWindow).GetField("_jobs", flags)!.GetValue(manager)!;
        var describe=typeof(DownloadManagerWindow).GetMethod("DescribeDownloadFailure",BindingFlags.Static|BindingFlags.NonPublic)!;
        string Explain(Exception ex)=>(string)describe.Invoke(null,new object[]{ex})!;
        var langIsEn=typeof(App).GetProperty("Language",BindingFlags.Static|BindingFlags.NonPublic)!.GetValue(null)?.ToString()=="en";
        ensure(Explain(new System.IO.IOException("test",unchecked((int)0x80070070))).Contains(langIsEn?"disk":"Disk"),"Missing disk diagnostic");
        ensure(Explain(new System.IO.IOException("https://example.com/?secret=never-disclose",unchecked((int)0x80070020))).Contains(langIsEn?"another":"başka"),"Missing lock diagnostic");
        ensure(!Explain(new System.IO.IOException("https://example.com/?secret=never-disclose")).Contains("never-disclose"),"Diagnostic leaked raw exception");
        var jobType = assembly.GetType("WindowsISODownloader.ManagedJob", true)!;
        var selectionType = assembly.GetType("WindowsISODownloader.ManagedSelection", true)!;
        var state = jobType.GetProperty("State", flags)!;
        var pump = typeof(DownloadManagerWindow).GetMethod("Pump", flags)!;
        var enqueue = typeof(DownloadManagerWindow).GetMethod("EnqueueCaptured", flags)!;
        typeof(MainWindow).GetField("_downloadManager", flags)!.SetValue(owner, manager);
        var mainPause = (Button)owner.FindName("CancelButton");
        var mainDownload = (Button)owner.FindName("DownloadButton");
        var mainStatus = (TextBlock)owner.FindName("StatusText");
        var mainShortcut = (Button)owner.FindName("DownloadsShortcutButton");
        var mainVersion = (ComboBox)owner.FindName("VersionCombo");
        if (mainVersion.SelectedItem == null)
        {
            mainVersion.Items.Add(new ComboBoxItem { Content="25H2", Tag="Latest" });
            mainVersion.SelectedIndex=mainVersion.Items.Count-1;
        }
        var lang = typeof(App).GetProperty("Language", BindingFlags.Static|BindingFlags.NonPublic)!.GetValue(null)?.ToString();
        bool en = lang == "en";
        var stop = typeof(DownloadManagerWindow).GetMethod("StopForExit", flags)!;
        var queue = (System.Windows.Controls.ListBox)manager.FindName("QueueList");
        var oldContext = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(new System.Windows.Threading.DispatcherSynchronizationContext(manager.Dispatcher));
        var gates = Enumerable.Range(0, 3).Select(_ => new TaskCompletionSource<Uri>(TaskCreationOptions.RunContinuationsAsynchronously)).ToArray();
        int[] calls = new int[3];
        object Add(int i)
        {
            Func<CancellationToken, Task<Uri>> resolve = token => { calls[i]++; return gates[i].Task.WaitAsync(token); };
            object selection = Activator.CreateInstance(selectionType, flags, null, new object[]{i==1?"Windows 10":"Windows 11",i==1?"22H2":"25H2","x64","Turkish",resolve}, null)!;
            string target = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wid-queue-" + Guid.NewGuid().ToString("N") + ".iso");
            return enqueue.Invoke(manager, new object[]{selection,target,0L,false})!;
        }
        string State(object job) => state.GetValue(job)!.ToString()!;
        void Wait(Func<bool> condition, string reason)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            while (!condition() && watch.Elapsed < TimeSpan.FromSeconds(5))
            {
                manager.Dispatcher.Invoke(new Action(() => {}), System.Windows.Threading.DispatcherPriority.Background);
                Thread.Sleep(10);
            }
            ensure(condition(), reason);
        }
        try
        {
            var one = Add(0); var two = Add(1); var three = Add(2);
            pump.Invoke(manager, null);
            ensure(State(one)=="Running" && State(two)=="Running" && State(three)=="Queued" && calls.SequenceEqual(new[]{1,1,0}),
                "Queue exceeded 2 active jobs or did not start in order");
            ensure(mainDownload.IsEnabled && ((ComboBox)owner.FindName("ProductCombo")).IsEnabled &&
                ((ComboBox)owner.FindName("ArchitectureCombo")).IsEnabled && mainShortcut.Content.ToString()!.Contains("(3)"),
                "Main screen cannot select or add another ISO while jobs are active");
            queue.SelectedItem=one;
            ensure(mainPause.IsEnabled && mainPause.Content.ToString()==(en?"Pause":"Duraklat"), "Main pause action missing");
            mainPause.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Wait(()=>State(one)=="Paused" && State(two)=="Running" && State(three)=="Running", "Pause did not release slot for third job");
            ensure(calls.SequenceEqual(new[]{1,1,1}), "Queued job resolved prematurely or twice");
            ensure(mainPause.IsEnabled && mainPause.Content.ToString()==(en?"Resume":"Devam et") &&
                mainStatus.Text.Contains(en?"Paused":"Duraklatıldı"), "Main pause was displayed as cancellation or disabled resume");
            ensure(((Button)manager.FindName("PauseButton")).Content.ToString()==(en?"Resume":"Devam et"), "Manager did not share pause/resume state");
            var denialType = assembly.GetType("WindowsISODownloader.MicrosoftLinkRejectedException", true)!;
            var rejection = (Exception)Activator.CreateInstance(denialType, flags, null, new object?[]{"Sentinel", null}, null)!;
            ensure(Explain(rejection).Contains("Sentinel"), "Missing provider refusal diagnostic");
            gates[1].SetException(rejection);
            Wait(()=>State(two)=="Failed", "Failed resolver did not mark job failed");
            queue.SelectedItem=two;
            ensure(((Button)manager.FindName("OfficialPageButton")).Visibility == Visibility.Visible, "Official page action missing after denial");
            queue.SelectedItem=one;
            mainPause.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Wait(()=>State(one)=="Running", "Paused job did not resume");
            ensure(calls.SequenceEqual(new[]{2,1,1}), "Resume must resolve a fresh link");
            ensure(mainPause.Content.ToString()==(en?"Pause":"Duraklat"), "Resumed job did not restore Pause caption");
            queue.SelectedItem=three;
            ((Button)manager.FindName("PauseButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Wait(()=>State(three)=="Paused", "Manager same-button pause failed");
            ((Button)manager.FindName("PauseButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Wait(()=>State(three)=="Running", "Manager same-button resume failed");
            queue.SelectedItem=two;
            ((Button)manager.FindName("RemoveButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            ensure(jobs.Count==2 && !jobs.Contains(two), "Failed job could not be removed");
        }
        finally
        {
            stop.Invoke(manager,null);
            Wait(()=>jobs.Cast<object>().All(j=>State(j) is not ("Running" or "Stopping")), "Queue did not cancel all active jobs during exit");
            SynchronizationContext.SetSynchronizationContext(oldContext);
        }
        Console.WriteLine("PASS: shared main/manager queue, direct second-download availability, same-button pause/resume, two slots, wait order, failure, remove, exit cancellation.");
    }

}
