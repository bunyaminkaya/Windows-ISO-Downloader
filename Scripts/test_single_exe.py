from pathlib import Path
import argparse,hashlib,zipfile,xml.etree.ElementTree as ET
root=Path(__file__).resolve().parents[1]
src=root/'WindowsISODownloader'
def read(name):return (src/name).read_text(encoding='utf-8-sig')
p=ET.parse(src/'WindowsISODownloader.csproj')
assert p.findtext('./PropertyGroup/Version')=='3.6.17'
embedded={el.get('LogicalName') for el in p.findall('./ItemGroup/EmbeddedResource')}
assert {'WindowsISODownloader.Fido.ps1','WindowsISODownloader.FIDO-LICENSE.txt','WindowsISODownloader.INTER-OFL.txt','WindowsISODownloader.UpdateTrust.json'}<=embedded
for f in ('MainWindow.xaml.cs','MainWindow.Cli.cs','UpdateInstaller.cs'):
 assert 'RuntimeInfo.GetFidoPath()' in read(f)
assert 'File.Move(temp,path,false)' in read('RuntimeInfo.cs')
assert 'VerifyFido(path)' in read('RuntimeInfo.cs')
assert 'RuntimeInfo.ReadLicense' in read('AboutWindow.xaml.cs')
assert 'LegacyPackageCleanup.ArchiveKnownFiles' in read('UpdateInstaller.cs')
assert 'File.Move(path,dest,false)' in read('LegacyPackageCleanup.cs')
assert 'File.Delete(path)' not in read('LegacyPackageCleanup.cs')
assert 'spec.SingleExe' in read('UpdatePackage.cs')
assert 'verifiedHashes?.Count==1' in read('UpdateTransaction.cs')
assert 'Windows-ISO-Downloader-win-"+architecture+".zip"' in read('UpdateMetadata.cs')
pa=argparse.ArgumentParser();pa.add_argument('--clean',type=Path);pa.add_argument('--compat',type=Path);a=pa.parse_args()
if a.clean or a.compat:
 assert a.clean and a.compat
 with zipfile.ZipFile(a.clean) as z,zipfile.ZipFile(a.compat) as c:
  def entries(x):
   return {i.filename.replace('\\','/').split('/')[-1]:i for i in x.infolist() if not i.is_dir()}
  e,ce=entries(z),entries(c)
  exe='Windows ISO Downloader.exe'
  assert set(e)=={exe} and len(z.infolist())==1
  assert set(ce)=={exe,'Fido.ps1','FIDO-LICENSE.txt','INTER-OFL.txt'}
  assert e[exe].file_size>1000000
  assert hashlib.sha256(z.read(e[exe])).digest()==hashlib.sha256(c.read(ce[exe])).digest()
  assert z.testzip() is None and c.testzip() is None
 print('PASS clean package only EXE; compatibility package exactly four files, same exe and valid ZIP CRC')
print('PASS embedded resources, path-safe cache, license UI, single-file update and migration contracts')
