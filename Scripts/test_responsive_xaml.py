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
assert len(rows) == 6 and all(e.get("Height") == "Auto" for e in rows)
assert named["FooterGrid"].get("Grid.Row") == "5"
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
manifest = (root / "WindowsISODownloader/app.manifest").read_text()
assert "PerMonitorV2,PerMonitor" in manifest
print("PASS: uniform viewport, adjacent footer, no page scrollbar, hash alignment and themed popup/tooltip, per-monitor DPI.")
