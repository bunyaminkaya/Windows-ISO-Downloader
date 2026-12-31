"""Settings navigation and cancelled-feature removal; no WPF runtime required."""
from pathlib import Path
import xml.etree.ElementTree as ET
root=Path(__file__).resolve().parents[1]
src=root/"WindowsISODownloader"
x="{http://schemas.microsoft.com/winfx/2006/xaml}"
w="{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"
def names(path):
    return {el.get(x+"Name"):el for el in ET.parse(path).iter() if el.get(x+"Name")}
main=names(src/"MainWindow.xaml")
settings=names(src/"SettingsWindow.xaml")
moved=("UiLanguageCombo","ThemeOptions","UpdateButton","UpdateStatus","ManagedDownloadsButton","SystemToolsButton")
assert all(name not in main and name in settings for name in moved)
assert main["SettingsButton"].get("Click")=="SettingsButton_Click"
assert all(name in main for name in ("ProductCombo","VersionCombo","ArchitectureCombo","LanguageCombo","AboutButton"))
logic=(src/"SettingsWindow.xaml.cs").read_text(encoding="utf-8-sig")
for el in settings.values():
    for evt in ("Click","SelectionChanged","Checked"):
        if el.get(evt): assert "void "+el.get(evt)+"(" in logic
assert "App.SetLanguage(language)" in logic and "App.SetTheme(theme)" in logic
assert "Close();\n        _owner.OpenManagedDownloads();" in logic and "Close();\n        _owner.OpenSystemTools();" in logic
assert [el.get("Tag") for el in settings["ThemeOptions"].iter(w+"RadioButton")]==["Light","Dark","System"]
assert all(el.get("GroupName")=="Appearance" and el.get("Checked")=="ThemeOption_Checked" for el in settings["ThemeOptions"].iter(w+"RadioButton"))
assert all(name in settings for name in ("LightThemeLabel","DarkThemeLabel","SystemThemeLabel","UpdateTitle","UpdateDescription","ManagedDownloadsTitle","ManagedDownloadsDescription","SystemToolsTitle","SystemToolsDescription","UpdateStatusCard"))
assert ET.parse(src/"SettingsWindow.xaml").getroot().get("Height")=="680"
assert "initialWidth: 610, initialHeight: 680" in logic
assert settings["SettingsScroll"].get("VerticalScrollBarVisibility")=="Auto"
assert settings["SettingsScroll"].get("HorizontalScrollBarVisibility")=="Disabled"
assert "ThemeCombo" not in settings and list(settings["SettingsScroll"].iter(w+"ComboBox"))==[settings["UiLanguageCombo"]]
assert "UpdateTitle.Text = updateCaption" in logic and "\n        UpdateButton.Content =" not in logic
assert "App.ThemeChanged += RefreshThemeSelection" in logic and "App.ThemeChanged -= RefreshThemeSelection" in logic
assert "AutomationProperties.SetName" in logic and "App.ThemeMode != theme" in logic
assert main["AboutButton"].get("Click")=="AboutButton_Click"
assert main["AboutButton"].get("Style")==main["SettingsButton"].get("Style")
assert "DeveloperStatusBar" in main and "SiteBanner" not in main
content=settings["SettingsScrollContent"]
assert content in list(settings["SettingsScroll"])
margin_style=content.find(w+"StackPanel.Style/"+w+"Style")
assert any(s.get("Property")=="Margin" and s.get("Value")=="0" for s in margin_style.findall(w+"Setter"))
trigger=next(margin_style.iter(w+"DataTrigger"))
assert "ComputedVerticalScrollBarVisibility" in trigger.get("Binding") and trigger.get("Value")=="Visible"
assert any(s.get("Property")=="Margin" and s.get("Value")=="0,0,18,0" for s in trigger.findall(w+"Setter"))
assert "HandleUpdateRequestAsync()" in logic
updater=(src/"MainWindow.Updates.cs").read_text(encoding="utf-8-sig")
assert "UpdateButton." not in updater and "UpdateStatus.Text" not in updater
assert "SetUpdateStatus" in updater and "RefreshSettingsState" in updater and "VerifyPublisherAsync" in updater
assert "_settingsWindow?.RefreshState" in (src/"MainWindow.Settings.cs").read_text(encoding="utf-8-sig")
for file in ("UsbPreparation.cs","IsoArchive.cs"):
    assert not (src/file).exists()
    for config in (src/"Kurulum.ps1",root/"Tests/CatalogTests.csproj",root/"Tests/InstallerSourceRegression.ps1"):
        assert file not in config.read_text(encoding="utf-8-sig"),(file,config)
assert not any(name in (src/"SystemToolsWindow.xaml").read_text(encoding="utf-8-sig") for name in ("UsbTab","ArchiveTab"))
print("PASS: settings-only menus, preserved file language and navigation, update state independent of settings window, cancelled features absent from installer and sources.")
