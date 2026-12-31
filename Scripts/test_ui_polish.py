"""Shared button/tab template and compatibility table structure/contrast checks."""
from pathlib import Path
import xml.etree.ElementTree as ET
import re

root=Path(__file__).resolve().parents[1]/"WindowsISODownloader"
w="{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"
x="{http://schemas.microsoft.com/winfx/2006/xaml}"
app=ET.parse(root/"App.xaml").getroot()
styles={e.get("TargetType"):e for e in app.findall(w+"Application.Resources/"+w+"Style") if not e.get(x+"Key")}
def setters(style):return {e.get("Property"):e.get("Value") for e in style.findall(w+"Setter")}
button=setters(styles["Button"])
assert button["MinHeight"]=="38" and "Height" not in button
assert button["HorizontalContentAlignment"]==button["VerticalContentAlignment"]=="Center"
assert button["UseLayoutRounding"]==button["SnapsToDevicePixels"]=="True"
assert any(t.get("TextWrapping")=="Wrap" for t in styles["Button"].iter(w+"TextBlock"))
assert any(p.get(x+"Name")=="ButtonContent" for p in styles["Button"].iter(w+"ContentPresenter"))
tab=setters(styles["TabItem"])
assert "FontWeight" not in tab and tab["Margin"]=="0,0,8,6"
assert any(p.get("IsItemsHost")=="True" for p in styles["TabControl"].iter(w+"WrapPanel"))
assert not list(styles["TabControl"].iter(w+"TabPanel"))
assert any(p.get("TextElement.FontWeight")=="Normal" for p in styles["TabControl"].iter(w+"ContentPresenter"))
# Inspect every declared Button and local style. Only the hash-compare button may use fixed 44 height.
# Grid and other non-Control layout/shape elements do not expose direct text
# properties. WPF accepts TextElement.FontWeight etc. as attached properties.
non_text_elements = {"Grid", "StackPanel", "WrapPanel", "DockPanel", "Canvas", "UniformGrid",
    "TabPanel", "Border", "Viewbox", "ContentPresenter", "ItemsPresenter", "Path",
    "Rectangle", "Ellipse", "Image", "ScrollContentPresenter"}
direct_text_properties = {"FontFamily", "FontWeight", "FontSize", "FontStyle", "FontStretch", "Foreground"}
for file in root.glob("*.xaml"):
    xml=ET.parse(file).getroot()
    for element in xml.iter():
        local=element.tag.rsplit("}",1)[-1]
        if local in non_text_elements:
            incorrect=direct_text_properties.intersection(element.attrib)
            assert not incorrect,(file.name,local,incorrect)
        if local=="Style" and element.get("TargetType") in non_text_elements:
            for setter in element.iter(w+"Setter"):
                assert setter.get("Property") not in direct_text_properties,(file.name,element.get("TargetType"),setter.attrib)
# Guard the exact reported MC3072 regression, maintaining inherited normal weight.
compatibility_tab=next(e for e in ET.parse(root/"SystemToolsWindow.xaml").iter(w+"TabItem")
    if e.get(x+"Name")=="CompatibilityTab")
assert compatibility_tab.find(w+"Grid").get("TextElement.FontWeight")=="Normal"

count=0
for file in root.glob("*.xaml"):
    xml=ET.parse(file).getroot()
    if xml.tag==w+"Window":
        assert xml.get("UseLayoutRounding")=="True",file
    for el in xml.iter(w+"Button"):
        count+=1
        assert not el.get("Width") and not el.get("Height"), (file.name,el.get(x+"Name"))
    for el in xml.iter(w+"Style"):
        if el.get("TargetType")=="Button" and el.get(x+"Key") not in (None,"HashCompareStyle"):
            assert "Height" not in setters(el), (file.name,el.get(x+"Key"))
assert "new Button" in (root/"MainWindow.OfficeOptions.cs").read_text(encoding="utf-8-sig")
tools=ET.parse(root/"SystemToolsWindow.xaml").getroot()
named={el.get(x+"Name"):el for el in tools.iter() if el.get(x+"Name")}
assert "CompatibilityOutput" not in named
assert named["HardwareRows"].tag==w+"ItemsControl"
for name in ("HardwareNameHeader","HardwareValueHeader","Windows10Header","Windows11Header","WindowsServerHeader","CompatibilitySummary"):
    assert name in named,name
headers=named["HardwareNameHeader"]
rows=named["HardwareRows"]
assert {e.get("Text") for e in rows.iter(w+"TextBlock")} >= {"{Binding Name}","{Binding Current}"}
assert {e.get("Content") for e in rows.iter(w+"ContentControl")} == {"{Binding Windows10}","{Binding Windows11}","{Binding WindowsServer}"}
cell = next(e for e in tools.iter(w+"DataTemplate") if e.get(x+"Key")=="HardwareResultCell")
assert any(el.get("Text")=="{Binding Minimum}" for el in cell.iter(w+"TextBlock"))
assert any(el.get("AutomationProperties.Name")=="{Binding StatusText}" for el in cell.iter(w+"Border"))
assert named["HardwareScroll"].get("HorizontalScrollBarVisibility")=="Auto"
assert named["HardwareScroll"].get("VerticalScrollBarVisibility")=="Auto"
assert named["CompatibilityResults"].get("MinWidth")=="850"
headers_grid=next(e for e in tools.iter(w+"Grid") if any(c.get(x+"Name")=="Windows10Header" for c in e))
row_grid=next(e for e in rows.iter(w+"Grid") if any(c.get("Content")=="{Binding Windows10}" for c in e))
def widths(grid): return [c.get("Width") for c in grid.find(w+"Grid.ColumnDefinitions")]
assert len(widths(headers_grid))==5 and widths(headers_grid)==widths(row_grid)
styles2={e.get(x+"Key"):e for e in tools.iter(w+"Style") if e.get(x+"Key")}
assert any(e.get("Value")=="{DynamicResource CheckFailBrush}" for e in styles2["HardwareMinimum"].iter(w+"Setter"))
assert {e.get("Value") for e in styles2["HardwareIconPath"].iter(w+"DataTrigger")}=={"Pass","Fail","NotApplicable"}
assert any(e.get("Value")=="{DynamicResource CheckReviewBrush}" for e in styles2["HardwareIconPath"].iter(w+"Setter"))
# Minimum and status palettes must remain legible in both themes.
theme=(root/"App.xaml.cs").read_text(encoding="utf-8-sig")
pairs={k:(d,l) for k,d,l in re.findall(r'Set\("([^"]+)", dark \? "(#[0-9A-Fa-f]{6})" : "(#[0-9A-Fa-f]{6})"\)',theme)}
def lum(s):
    v=[int(s[i:i+2],16)/255 for i in (1,3,5)]
    return sum((c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4)*weight for c,weight in zip(v,(.2126,.7152,.0722)))
for i,mode in enumerate(("Dark","Light")):
    a,b=sorted((lum(pairs["MutedBrush"][i]),lum(pairs["BgBrush"][i])))
    assert (b+.05)/(a+.05)>=4.5,(mode,"status bar contrast")
    for status in ("Pass","Fail","Review"):
        for bg in ("PanelBrush","Panel2Brush","Check"+status+"Fill"):
            a,b=sorted((lum(pairs["Check"+status+"Brush"][i]),lum(pairs[bg][i])))
            ratio=(b+.05)/(a+.05)
            assert ratio>=4.5,(mode,status,bg,ratio)
print(f"PASS: {count} XAML buttons, shared sizing and tab wrapping, structured requirements and contrast in both palettes.")
