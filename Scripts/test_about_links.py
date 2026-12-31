"""Offline validation of exact program descriptions and unchanged About links."""
from pathlib import Path
import xml.etree.ElementTree as ET

root=Path(__file__).resolve().parents[1]/"WindowsISODownloader"
ns={"w":"http://schemas.microsoft.com/winfx/2006/xaml/presentation","x":"http://schemas.microsoft.com/winfx/2006/xaml"}
xname="{"+ns["x"]+"}Name"
xaml=ET.parse(root/"AboutWindow.xaml").getroot()
links={
 "UupStudio":("https://bunyaminkaya.com/uup-studio-windows-iso/","UUP Studio","UUP dump üzerindeki Windows sürümlerini bulur, indirir ve ISO’ya dönüştürür."),
 "Tunvek":("https://bunyaminkaya.com/tunvek-ucretsiz-vpn/","Tunvek","Cloudflare WARP bağlantısını tek ekrandan başlatıp yönetir."),
 "DnsHub":("https://bunyaminkaya.com/dns-hub-programi/","DNS Hub","DNS sunucularının hızını test eder, seçtiğinizi tek tıkla uygular."),
 "DriverBackup":("https://bunyaminkaya.com/double-driver-surucu-yedekleme/","Sürücü Yedekleme","Windows sürücülerini klasör ya da ZIP olarak yedekler ve geri yükler."),
}
def resources(file):
 return {d.attrib["name"]:d.findtext("value") for d in ET.parse(root/file).getroot().findall("data")}
tr=resources("Strings.resx"); en=resources("Strings.en.resx")
code=(root/"AboutWindow.xaml.cs").read_text(encoding="utf-8-sig")
hyperlinks=xaml.findall(".//w:Hyperlink",ns)
named={el.get(xname):el for el in xaml.iter() if el.get(xname)}
for name,(url,title,description) in links.items():
 link=named[name+"Link"]
 assert link.get("NavigateUri")==url and link.get("RequestNavigate")=="Link_RequestNavigate"
 assert named[name+"Title"].get("Text")==title and named[name+"Description"].get("Text")==description
 run=link.find("w:Run",ns)
 assert run is not None and run.get(xname)==name+"LinkText" and run.get("Text")=="Sayfayı aç"
 assert tr["About"+name+"Short"]==title and tr["About"+name+"Description"]==description
 assert en["About"+name+"Short"] and en["About"+name+"Description"] and en["About"+name+"Description"]!=description
 assert tr["About"+name] and en["About"+name] # existing article title retained as tooltip
 assert f'{name}Title.Text = App.T("About{name}Short")' in code
 assert f'{name}Description.Text = App.T("About{name}Description")' in code
 assert f'{name}LinkText.Text = App.T("AboutOpenPage")' in code
 assert f'{name}Link.ToolTip = App.T("About{name}")' in code
assert tr["AboutOpenPage"]=="Sayfayı aç" and en["AboutOpenPage"]=="Open page"
assert tr["AboutOtherPrograms"]=="Diğer programlarımız" and en["AboutOtherPrograms"]=="Our other programs"
assert [l.get(xname) for l in hyperlinks if l.get(xname)] == [k+"Link" for k in links]
assert {l.get("NavigateUri") for l in hyperlinks}==set(v[0] for v in links.values())|{
 "mailto:bunyaminkaya@gmail.com","https://bunyaminkaya.com/","https://www.youtube.com/@benbunyaminkaya","https://www.reddit.com/user/bunyaminkaya/"}
assert "UseShellExecute = true" in code and "e.Uri.AbsoluteUri" in code
assert "AdaptiveWindow.Attach(this" in code and "centerOwner: true" in code
scroll=xaml.find(".//w:ScrollViewer",ns)
assert scroll is not None and scroll.get("HorizontalScrollBarVisibility")=="Disabled"
assert not any(b.get(xname)=="CloseButton" for b in scroll.iter())
assert any(b.get(xname)=="CloseButton" for b in xaml.findall(".//w:Button",ns))
assert any(b.get(xname)=="LicensesButton" for b in scroll.iter())
assert "DynamicResource Accent2Brush" in (root/"AboutWindow.xaml").read_text(encoding="utf-8-sig")
print("PASS: exact four screenshot descriptions, order, Open page links, TR/EN, original article and contact links.")
