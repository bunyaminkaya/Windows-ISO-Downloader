"""Static shared theme/font invariants; native WPF tests are separate."""
from pathlib import Path
import xml.etree.ElementTree as ET
import re

root=Path(__file__).resolve().parents[1]/"WindowsISODownloader"
w="{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"
x="{http://schemas.microsoft.com/winfx/2006/xaml}"
app=ET.parse(root/"App.xaml").getroot()
styles={s.get("TargetType"):s for s in app.iter(w+"Style") if s.get(x+"Key") is None}
font=next(e for e in app.iter(w+"FontFamily") if e.get(x+"Key")=="AppFont")
assert font.text.strip()=="/Windows%20ISO%20Downloader;component/Assets/Fonts/#Inter"
for name in ("Window","TextBlock","TextBox","Button","ComboBox","ComboBoxItem","TabControl","TabItem","CheckBox","ListBox","ToolTip"):
 assert any(e.get("Property")=="FontFamily" and e.get("Value")=="{StaticResource AppFont}" for e in styles[name].findall(w+"Setter")),name
combo=styles["ComboBox"]
chevron=next(e for e in combo.iter(w+"Path") if e.get(x+"Name")=="DropDownChevron")
assert chevron.get("StrokeStartLineCap")=="Round" and chevron.get("StrokeEndLineCap")=="Round"
assert any(e.get("Angle")=="180" for e in combo.iter(w+"RotateTransform"))
assert not any(e.get("Text") in ("⌄","▼","▾") for e in combo.iter(w+"TextBlock"))
assert any(e.get("Property")=="IsChecked" and e.get("Value")=="True" for e in combo.iter(w+"Trigger"))
assert any(e.get(x+"Name")=="PART_SelectedContentHost" and e.get("ContentSource")=="SelectedContent" for e in styles["TabControl"].iter(w+"ContentPresenter"))
assert any(e.get("IsItemsHost")=="True" for e in styles["TabControl"].iter(w+"WrapPanel"))
assert any(e.get("Property")=="IsSelected" and e.get("Value")=="True" for e in styles["TabItem"].iter(w+"Trigger"))
for key in ["Foreground","Background","BorderBrush"]:
 assert any(e.get("Property")==key and "DynamicResource" in (e.get("Value") or "") for e in styles["TabItem"].findall(w+"Setter"))
manager=ET.parse(root/"DownloadManagerWindow.xaml").getroot()
limit=next(e for e in manager.iter(w+"ComboBox") if e.get(x+"Name")=="Limit")
assert limit.get("FontSize")=="14" and limit.get("Height")=="38"
assert all(e.get("FontSize")=="14" for e in limit.iter(w+"ComboBoxItem"))
assert all(e.get("ItemContainerStyle")=="{StaticResource ManagerListItemStyle}" for e in manager.iter(w+"ListBox"))
for p in root.glob("*.xaml"):
 text=p.read_text(encoding="utf-8-sig")
 assert "Segoe UI" not in text and "Consolas" not in text
 if ET.parse(p).getroot().tag==w+"Window": assert ET.parse(p).getroot().get("FontFamily")=="{StaticResource AppFont}",p
project=ET.parse(root/"WindowsISODownloader.csproj").getroot()
res={e.get("Include").replace("\\","/") for e in project.findall("./ItemGroup/Resource")}
fonts=sorted((root/"Assets/Fonts").glob("*.ttf"))
assert len(fonts)==4
assert all(p.relative_to(root).as_posix() in res for p in fonts)
assert "Assets/Fonts/OFL.txt" in res and "SIL OPEN FONT LICENSE" in (root/"Assets/Fonts/OFL.txt").read_text(encoding="utf-8-sig")
assert "WindowsISODownloader.INTER-OFL.txt" in (root/"WindowsISODownloader.csproj").read_text(encoding="utf-8-sig")
# Quantitative contrast against both existing dark/light palettes.
theme=(root/"App.xaml.cs").read_text(encoding="utf-8-sig")
pairs=dict((k,(d,l)) for k,d,l in re.findall(r'Set\("([^"]+)", dark \? "(#[0-9A-Fa-f]{6})" : "(#[0-9A-Fa-f]{6})"\)',theme))
def lum(hexcolor):
 values=[int(hexcolor[i:i+2],16)/255 for i in (1,3,5)]
 linear=[v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4 for v in values]
 return sum(v*w for v,w in zip(linear,(.2126,.7152,.0722)))
def ratio(a,b):
 hi,lo=sorted((lum(a),lum(b)),reverse=True);return (hi+.05)/(lo+.05)
for i,mode in enumerate(("dark","light")):
 for fg,bg in (("MutedBrush","Panel2Brush"),("TextBrush","SelectedBrush"),("TextBrush","HoverBrush"),("MutedBrush","PanelBrush"),("CheckPassBrush","BgBrush")):
  value=ratio(pairs[fg][i],pairs[bg][i])
  assert value>=4.5,(mode,fg,bg,value)
  print(f"{mode} {fg}/{bg}: {value:.2f}:1")
 for fg,bg in (("Accent2Brush","PanelBrush"),("Accent2Brush","SelectedBrush")):
  assert ratio(pairs[fg][i],pairs[bg][i])>=3,(mode,fg,bg)
prefs=ET.parse(root/"SettingsWindow.xaml").getroot()
desc=next(el for el in prefs.iter(w+"Style") if el.get(x+"Key")=="ToolDescription")
assert any("IsMouseOver" in (e.get("Binding") or "") and any(v.get("Property")=="Foreground" and v.get("Value")=="{DynamicResource TextBrush}" for v in e.iter(w+"Setter")) for e in desc.iter(w+"DataTrigger"))
print("PASS: embedded Inter, shared vector chevron, compact speed menu, themed tabs and queue/history item styles, settings colors.")
