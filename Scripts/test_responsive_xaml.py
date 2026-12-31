"""Static WPF layout invariants. Native rendering must still be tested on Windows."""
from pathlib import Path
import xml.etree.ElementTree as ET

root = Path(__file__).resolve().parents[1]
x = "{http://schemas.microsoft.com/winfx/2006/xaml}"
w = "{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"
tree = ET.parse(root / "WindowsISODownloader/MainWindow.xaml")
named = {el.get(x + "Name"): el for el in tree.iter() if el.get(x + "Name")}
styles = {el.get(x + "Key"): el for el in tree.iter(w + "Style")}
assert named["MainViewport"].tag.endswith("ViewportFitDecorator")
assert named["MainViewport"].get("ClipToBounds") == "True"
assert "MainScroll" not in named
assert named["ContentGrid"].get("Width") is None
assert named["ContentGrid"].get("SizeChanged") is None
rows = named["ContentGrid"].find(w + "Grid.RowDefinitions")
assert len(rows) == 5 and all(e.get("Height") == "Auto" for e in rows)
assert not {"SiteBanner", "PromotionText", "VisitSiteButton", "LogoLightLetters"}.intersection(named)
shell = named["MainShell"]
assert [r.get("Height") for r in shell.find(w+"Grid.RowDefinitions")] == ["*", "Auto"]
assert named["MainViewport"] in list(shell) and named["MainViewport"].get("Grid.Row")=="0"
footer=named["DeveloperStatusBar"]
assert footer in list(shell) and footer.get("Grid.Row")=="1"
assert footer.get("Background")==tree.getroot().get("Background")=="{DynamicResource BgBrush}"
assert footer.get("BorderThickness")=="0" and footer.get("BorderBrush") is None
assert named["DeveloperStatusText"].get("Text")=="Geliştirici: Bünyamin KAYA"
assert named["DeveloperStatusText"].get("Foreground")==named["DeveloperSiteLink"].get("Foreground")=="{DynamicResource MutedBrush}"
assert named["DeveloperSiteText"].get("TextAlignment")=="Right"
assert named["DeveloperSiteLink"].get("NavigateUri")=="https://bunyaminkaya.com/"
assert named["DeveloperSiteLink"].get("RequestNavigate")=="DeveloperSiteLink_RequestNavigate"
assert named["DeveloperSiteLink"].find(w+"Run").get("Text")=="https://bunyaminkaya.com"
logic=(root/"WindowsISODownloader/MainWindow.xaml.cs").read_text(encoding="utf-8-sig")
assert "void DeveloperSiteLink_RequestNavigate(" in logic and 'ProcessStartInfo("https://bunyaminkaya.com/")' in logic
assert "LogoLightLetters" not in logic and "PromotionText" not in logic and "VisitSiteButton" not in logic
assert tree.getroot().get("Height")=="690" and "initialHeight: 690" in logic
assert "Developer: Bünyamin KAYA" in logic
header=named["HeaderActions"]
assert header.tag==w+"UniformGrid" and header.get("Rows")=="1" and header.get("Columns")=="2"
assert [el.get(x+"Name") for el in header.findall(w+"Button")]==["SettingsButton","AboutButton"]
assert named["SettingsButton"].get("Style")==named["AboutButton"].get("Style")=="{StaticResource HeaderActionStyle}"
assert named["HashValue"].get("Style") == named["ExpectedHash"].get("Style") == "{StaticResource HashFieldStyle}"
field = {el.get("Property"): el.get("Value") for el in styles["HashFieldStyle"].findall(w + "Setter")}
compare = {el.get("Property"): el.get("Value") for el in styles["HashCompareStyle"].findall(w + "Setter")}
assert field["Height"] == compare["Height"] == "44"
assert named["HashValue"].get("IsReadOnly") == "True"
assert "PART_ContentHost" in named
assert named["HashCompareButton"].get("Click") == "HashCompareButton_Click"
assert named["HashCopyButton"].get("Click") == "HashCopyButton_Click"
assert named["ResultPanel"].get("Visibility") == "Collapsed"
assert named["HashCompareButton"].get("Grid.Column") == "1"
app = ET.parse(root / "WindowsISODownloader/App.xaml")
popups = list(app.iter(w + "Popup"))
assert len(popups) == 1 and popups[0].get(x + "Name") == "PART_Popup"
assert popups[0].get("PopupAnimation") == "None"
assert not any(e.get("ToolTip") for e in app.iter(w + "TextBlock"))
assert any(e.get("TargetType") == "ToolTip" for e in app.iter(w + "Style"))
manifest = (root / "WindowsISODownloader/app.manifest").read_text(encoding="utf-8-sig")
assert "PerMonitorV2,PerMonitor" in manifest
# Palette invalidation must occur while the real XAML is connected to its Window.
smoke = (root / "Tests/ViewportWpfSmoke/Program.cs").read_text(encoding="utf-8-sig")
helper = smoke.split("void ApplyPalette(", 1)[1].split("foreach (var theme in", 1)[0]
assert helper.index("host.Content = root") < helper.index("applyTheme.Invoke") < helper.index("verifyConnected?.Invoke()") < helper.index("host.Content = null")
assert "ContextIdle" in helper and "finally" in helper
assert "SmokeApplication" not in smoke
assert "Activator.CreateInstance(typeof(App), BindingFlags.Instance | BindingFlags.NonPublic" in smoke
assert "app.GetType() != typeof(App)" in smoke and "app.Windows.Count != 0" in smoke
app_logic = (root / "WindowsISODownloader/App.xaml.cs").read_text(encoding="utf-8-sig")
assert "public App() : this(true) { }" in app_logic
assert "internal App(bool initializeRuntime) => _initializeRuntime = initializeRuntime;" in app_logic
startup = app_logic.split("protected override async void OnStartup", 1)[1]
assert startup.index("if (!_initializeRuntime) return;") < startup.index("DispatcherUnhandledException +=")
assert startup.index("if (!_initializeRuntime) return;") < startup.index("UpdateInstaller.RunWorkerAsync")
assert "The actual application palette was not activated" in smoke
assert 'windowBrush.Color == expectedBg' in smoke and 'footerBrush.Color == expectedBg' in smoke
assert "statusBar.BorderThickness == new Thickness(0)" in smoke
print("PASS: uniform viewport, paired header actions, pinned responsive developer footer, no page scrollbar, hash alignment and themed popup/tooltip, per-monitor DPI.")
