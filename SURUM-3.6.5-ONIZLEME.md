# Windows ISO Downloader v3.6.5 — Aşama 1 / Paket 1

> Tarihsel kayıt: 3.6.10 ile ISO arşivi ve kurulum USB özellikleri iptal edilmiştir. Güncel kapsam için GELISTIRME-PLANI-GUNCEL.md dosyasına bakın.

**Tarih:** 29 Aralık 2026  
**Temel:** v3.6.4 kaynak arşivi (23 ana ürün).  
**Durum:** Kaynak önizlemesi; final EXE veya GitHub sürümü değildir.

## Neler değişti?

- İndirme yöneticisi: Ana ekranda Windows 10/11 seçilir; yeni yönetici penceresinden sıra oluşturulur. Aynı anda en fazla iki ISO işi etkin olabilir; her işin ayrı ilerleme, hız, duraklatma, yeniden deneme ve devam işlevi vardır. Sürüm, mimari ve dil sıraya girerken sabitlenir. İş tamamlanana kadar hedef dosyanın üzerine yazılmaz; .part uzantılı ara dosya kullanılır. Liste 100 işle sınırlıdır. Sıradan kaldırmak dosyayı silmez. Sıra uygulama kapandığında kalıcı olarak saklanmaz.
- İndirme geçmişi: Başarılı tek dosya GUI indirmelerinde ve yöneticide ürün, gerçek Windows sürümü, mimari, dil, tarih, yol, bayt ve hesaplanan SHA-256 değeri kaydedilir. Kayıtlar yerel AppData/WID/download-history.json içinde tutulur, en yeni 500 kayıt saklanır. Klasör açma ve kayıtları temizleme vardır; temizleme dosyaları silmez. Ana pencere indirmesinden sonra açık olan geçmiş listesi Yenile ile güncellenebilir. SHA-256 hesaplanması, tek başına yayıncı doğrulaması değildir.
- Akıllı bağlantı yenileme: Windows 10/11 GUI indirmelerinde ve yöneticide 401/403/410 yanıtlarında en fazla bir yeni bağlantı çözümleme. Yeni URL aynı HTTPS dosya yolunu ve izin verilen kaynağı göstermelidir. Farklı dosya yolu kabul edilmez. Yarım dosyaya yalnızca mevcut güçlü ETag ve doğru Content-Range ile ek yapılır. Bilinen bütünlük denetimleri korunur; uygun doğrulayıcı yoksa baştan indirme gerekebilir.
- Hız sınırı: İndirme yöneticisinde yeni iş başına 1, 5, 10, 25 MiB/s veya sınırsız seçeneği. İki etkin işte sınırlar toplanabilir; uygulama genelinde ortak bant genişliği sınırı değildir. Normal tek indirme ve CLI bu yeni ayarı kullanmaz.
- Dinamik sürüm kataloğu: Eski Microsoft/Fido altyapısı korunur. Seçili Windows 10/11 ürününün resmi sayfası 15 dakikada bir boşta iken kontrol edilir; manuel yenileme mevcut önbelleği geçersiz kılar. Geç veya eski katalog yanıtı yeni seçimi ezemez. Sürüm indirme başında sabitlenir. Yeni sürümler yalnızca kaynak ve dosya adı doğrulamaları desteklediğinde kabul edilir. Yeni, tanınmayan build adlandırmaları ayrıca doğrulanmalıdır. Çevrimdışı kalıcı katalog ve tüm ürünleri arka planda yenileme henüz yoktur.
- Otomatik güncelleme güvenlik hazırlığı: Mevcut ve aday EXE'nin geçerli Authenticode imzası ve aynı imzalayan sertifika parmak izi aranır (önceden yalnızca konu adı karşılaştırılıyordu). İmzalanmamış paket otomatik kurulmaz; kendini değiştirme, açılış kontrolü ve geri alma henüz uygulanmadı. İmzalama sertifikası ve paket bütünlüğü tasarımı tamamlanmalı.
- Ek güvenlik: Aynı kısmi dosyada eşzamanlı yazmayı engellemek için işlem kilidi; geçmiş kaydında atomik dosya değişimi. CLI için XAML StartupUri kaldırıldı ve GUI penceresi yalnızca GUI açılış yolunda açıkça oluşturulur. Native CLI testine süreç tutamacı eklendi.

## 11 maddelik aşama 1 takibi

| Özellik | Durum |
|---|---|
| Otomatik güncelleme | Güvenlik hazırlığı; otomatik kurulum, doğrulanmış yayıncı ve rollback bekliyor |
| Dinamik sürüm kataloğu | İlk kod eklendi; resmi kaynakla canlı Windows testi bekliyor |
| İndirme yöneticisi | Windows 10/11 için ilk kod eklendi; yerel Windows testi ve diğer ürünlerin sıra desteği bekliyor |
| İndirme geçmişi | Tek dosyalı GUI indirmelerinde ilk kod eklendi; CLI/çok dosyalı paket kayıtları bekliyor |
| ISO analiz aracı | Sonraki paket |
| Akıllı bağlantı yenileme | Windows 10/11 GUI için ilk kod eklendi; canlı Windows testi bekliyor |
| Bilgisayar uyumluluk kontrolü | Sonraki paket |
| Çok bağlantılı indirme | Sonraki paket; tek dosya için Range parçalama ve doğrulama |
| Hız sınırlama | Yöneticide iş başına ilk kod eklendi; global toplam sınır sonraki paket |
| ISO arşiv yöneticisi | Sonraki paket |
| Önyüklenebilir USB hazırlama | Sonraki paket; disk seçimi, iki aşamalı onay, yanlış diski koruma ve gerçek donanım testi gerekli |

## Doğrulama

Çalıştırıldı ve geçti:
- Scripts/test_stage1.py: XAML ayrıştırma, kontrol/olay bağlantıları, sıra ve güvenlik yapısı.
- Scripts/test_about_links.py: Hakkında bağlantıları.
- Scripts/test_responsive_xaml.py: önceki uyarlanabilir ana pencere geometrisi için statik kontroller.
- Scripts/test_link_health.py: 6 bağlantı kontrol kodu testi (sahte veri, canlı ISO indirmesi değil).
- v3.6.4 ile karşılaştırıldı: ürün kataloğu kaynakları, Fido ve yerleşimin temel yapısı değişmedi.

Hazırlandı, ancak ÇALIŞTIRILAMADI:
- Tests/Stage1Tests.cs: sahte HTTP ile tek seferlik URL yenileme, aynı URL yolu ve güçlü ETag, hız sınırlama, geçmiş saklama ve bozuk JSON'u koruma.
- Tests/ViewportWpfSmoke: yeni yönetici XAML'inin oluşturulması ve farklı pencere boyutları. 
- Diğer C# testleri ve Windows PowerShell/CLI/WPF testleri.
- x64 ve ARM64 self-contained EXE üretimi.

Neden: çalışma ortamında .NET SDK veya Windows WPF çalışma ortamı bulunmuyor. Kaynak kodun derlendiği ve Windows üzerinde çalıştığı henüz doğrulanmış değildir. Önceki sürümle birlikte gelen test kanıtları yalnızca önceki sürümlere aittir.

## Test ve derleme

.NET 8 SDK ve Windows ortamında, kaynak kök dizininde:

```powershell
python Scripts/test_stage1.py
dotnet run --project Tests/CatalogTests.csproj -c Release
dotnet run --project Tests/ViewportWpfSmoke/ViewportWpfSmoke.csproj -c Release
dotnet publish WindowsISODownloader/WindowsISODownloader.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish-x64
dotnet publish WindowsISODownloader/WindowsISODownloader.csproj -c Release -r win-arm64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish-arm64
```

Her dağıtım klasörüne kaynak WindowsISODownloader klasöründen Fido.ps1 ve FIDO-LICENSE.txt eklenmelidir. GitHub Actions mevcut iş akışına yeni kontroller eklendi. Derleme başarıyla tamamlanmadan yayımlamayın. Gerçek indirme, duraklatma, yeniden başlatma, hız sınırı, 403 yenileme, farklı ekran ölçüleri ve normal indirme/yönetici geçişi Windows üzerinde de test edilmelidir.

**Aşama 2 tasarımı ve Aşama 3 genişletilmiş ürün kataloğu yapılmadı.**


## Kurulum düzeltmesi

CS1926 manifest kopyalama hatası giderildi; ayrıntılar ve doğrulama durumu KURULUM-DUZELTMESI.md dosyasındadır.
