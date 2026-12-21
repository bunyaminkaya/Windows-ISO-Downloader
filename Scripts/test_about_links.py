"""Offline validation of the About window's exact, localized program links."""
from pathlib import Path
import xml.etree.ElementTree as ET
root=Path(__file__).resolve().parents[1]/"WindowsISODownloader"
ns={"w":"http://schemas.microsoft.com/winfx/2006/xaml/presentation","x":"http://schemas.microsoft.com/winfx/2006/xaml"}
xname="{"+ns["x"]+"}Name"
xaml=ET.parse(root/"AboutWindow.xaml").getroot()
links={
 "DriverBackup":("https://bunyaminkaya.com/double-driver-surucu-yedekleme/","Windows Sürücü Yedekleme Programı"),
 "DnsHub":("https://bunyaminkaya.com/dns-hub-programi/","DNS Hub Programı: Windows’ta DNS Testi ve Değiştirme"),
 "UupStudio":("https://bunyaminkaya.com/uup-studio-windows-iso/","UUP Studio ile Windows ISO Hazırlamak Artık Çok Daha Kolay!"),
 "Tunvek":("https://bunyaminkaya.com/tunvek-ucretsiz-vpn/","Tunvek Ücretsiz VPN: Engellenen Sitelere Erişmenin Pratik Yolu"),
}
def resources(file):
 return {d.attrib["name"]:d.findtext("value") for d in ET.parse(root/file).getroot().findall("data")}
tr=resources("Strings.resx"); en=resources("Strings.en.resx")
code=(root/"AboutWindow.xaml.cs").read_text()
hyperlinks=xaml.findall(".//w:Hyperlink",ns)
for name,(url,title) in links.items():
 match=[link for link in hyperlinks if link.get(xname)==name+"Link"]
 assert len(match)==1 and match[0].get("NavigateUri")==url
 assert match[0].get("RequestNavigate")=="Link_RequestNavigate"
 run=match[0].find("w:Run",ns)
 assert run is not None and run.get(xname)==name+"Title" and run.get("Text")==title
 assert tr["About"+name]==title and en["About"+name] and en["About"+name]!=title
 assert f'{name}Title.Text = App.T("About{name}")' in code
assert tr["AboutOtherPrograms"]=="Diğer programlarımız" and en["AboutOtherPrograms"]=="Our other programs"
assert {l.get("NavigateUri") for l in hyperlinks}==set(v[0] for v in links.values())|{
 "mailto:bunyaminkaya@gmail.com","https://bunyaminkaya.com/","https://www.youtube.com/@benbunyaminkaya","https://www.reddit.com/user/bunyaminkaya/"}
assert "UseShellExecute = true" in code and "e.Uri.AbsoluteUri" in code
assert "AdaptiveWindow.Attach(this" in code and "centerOwner: true" in code
scroll=xaml.find(".//w:ScrollViewer",ns)
assert scroll is not None and scroll.get("HorizontalScrollBarVisibility")=="Disabled"
assert not any(b.get(xname)=="CloseButton" for b in scroll.iter())
assert xaml.find(".//w:Button",ns).get(xname)=="CloseButton"
assert "DynamicResource Accent2Brush" in (root/"AboutWindow.xaml").read_text()
print("PASS: exact four program URLs/titles, Turkish/English resources, old contact links, theme and dialog structure.")
