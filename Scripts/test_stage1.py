"""Source/structure checks only. Run CatalogTests and native WPF tests for behavior."""
from pathlib import Path
import xml.etree.ElementTree as ET

root = Path(__file__).resolve().parents[1]
src = root / "WindowsISODownloader"
x = "{http://schemas.microsoft.com/winfx/2006/xaml}"
w = "{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"
main = ET.parse(src / "MainWindow.xaml")
settings = ET.parse(src / "SettingsWindow.xaml")
button = next(e for e in settings.iter() if e.get(x + "Name") == "ManagedDownloadsButton")
assert button.get("Click") == "ManagedDownloadsButton_Click"
assert not any(e.get(x + "Name") == "ManagedDownloadsButton" for e in main.iter())
manager = ET.parse(src / "DownloadManagerWindow.xaml")
logic = (src / "DownloadManagerWindow.xaml.cs").read_text(encoding="utf-8-sig")
for e in manager.iter():
    if e.get("Click"):
        assert f"void {e.get('Click')}(" in logic, e.get("Click")
assert len(list(manager.iter(w + "TabItem"))) == 2
assert any(e.get("Value") == "{Binding Percent, Mode=OneWay}" for e in manager.iter(w + "ProgressBar"))
assert "ManagedJobState.Running or ManagedJobState.Stopping) < 2" in logic
assert "File.Move(partial, job.Target, false)" in logic
assert "refreshUrl: selection.Resolve" in logic
assert "bytesPerSecond: job.BytesPerSecond" in logic
assert "StartupUri" not in ET.parse(src / "App.xaml").getroot().attrib
assert "var window=new MainWindow();" in (src / "App.xaml.cs").read_text(encoding="utf-8-sig") and "window.Show();" in (src / "App.xaml.cs").read_text(encoding="utf-8-sig")
assert "$a.SignerCertificate.Thumbprint -ne $b.SignerCertificate.Thumbprint" in (src / "UpdatePackage.cs").read_text(encoding="utf-8-sig")
for p in src.glob("*.cs"):
    assert not any(ord(c) < 32 and c not in "\r\n\t" for c in p.read_text(encoding="utf-8-sig")), p
for p in list(src.glob("*.xaml")) + list(src.glob("*.csproj")) + list(src.glob("*.resx")):
    ET.parse(p)
assert 'SelectedProduct() is ("Windows 11" or "Windows 10")' in (src / "MainWindow.xaml.cs").read_text(encoding="utf-8-sig")
assert "TestQueue(window, manager, assembly, Ensure)" in (root / "Tests/ViewportWpfSmoke/Program.cs").read_text(encoding="utf-8-sig")
assert "Stage1Tests.RunAsync" in (root / "Tests/Program.cs").read_text(encoding="utf-8-sig")
print("PASS: manager handlers, queue constraints, history integration, CLI startup, updater trust gate, XML/control characters.")
