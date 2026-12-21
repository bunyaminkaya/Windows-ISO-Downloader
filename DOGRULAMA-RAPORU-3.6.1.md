# Windows ISO Downloader 3.6.1 — doğrulama raporu
21 Aralık 2026

## Tamamlanan kontroller
- Microsoft genel indirme sayfaları canlı okundu: Windows 11 26H2 x64 ürün kimliği 3813, ARM64 3816; Windows 10 22H2 ürün kimliği 2618.
- Türkçe ISO için altı gerçek süreli bağlantı çözümlendi: Windows 11 26H2 x64/ARM64, 25H2 x64/ARM64 ve Windows 10 22H2 x64/x86. Altı adres de HEAD sorgusuna HTTP 200, application/octet-stream, uygun dosya adı ve pozitif dosya boyutu ile yanıt verdi. WINDOWS-ISO-DOGRULAMA-3.6.1.json sonuçları içerir; süreli URL sorgu belirteçleri pakete konulmadı.
- Fido betiğinin yalnızca test kopyasında Windows platform sürümü koşulu Linux üzerinde canlı ağ denetimi yapabilmek için taklit edildi; dağıtılan Fido'nun Windows indirme kontrolü korunmuştur. Ağ uç noktaları, ürün kimlikleri ve URL güvenlik kontrolleri değiştirilmeden çalıştırıldı.
- .NET SDK 8.0.428, Microsoft SHA-512 bildirimi ile doğrulanarak kullanıldı. Windows x64 ve ARM64 için self-contained tek EXE yayını başarıyla üretildi. Gömülü Microsoft.NETCore.App çalışma zamanı 8.0.34 (son .NET 8 güvenlik yaması), uygulama sürümü 3.6.1.0, PE mimarileri x64 0x8664 / ARM64 0xAA64 ve gömülü Fido bit düzeyinde doğrulandı. Tests/Evidence-3.6.1/pe-and-runtime.json ayrıntıları içerir.
- C# testleri: 37 indirme güvenliği, 13 devam/yeniden deneme, 488 ek kontrol, 29 Windows medya sürümü/mimarisi/ürün kimliği/dosya adı kontrolü. Ayrıca Server ISO/VHD/kaynak seçimi ve geçersiz dil/sürüm kontrolleri geçti.
- PowerShell 7.4.6: 37 Fido regresyon kontrolü; 4 SDK sağlık kontrolü ve Office kurulum betiği taklit testi geçti. Tüm PowerShell kaynakları sözdizimi kontrolünden geçti.
- Altı Python bağlantı sağlığı testi, XAML, .resx ve csproj XML kontrolleri geçti. Önceki 3.6.0 doğrulama raporu ayrı dosya olarak korunmuştur; geçmiş sonuçlar bu sürümün yeniden yapılan canlı kontrolleri olarak sunulmaz.

## Sınırlar
- Gerçek Windows üzerinde WPF açılışı, Windows PowerShell 5.1 ve native ARM64 çalışması bu Linux ortamında test edilmedi. Windows CI betikleri kaynakta yer alır.
- ISO dosyalarının tamamı indirilmedi, ISO önyükleme testi yapılmadı. HEAD doğrulaması içerik hash'i veya boot doğrulaması değildir.
- Altı test Türkçe ISO içindir; tüm dil seçenekleri ayrı ayrı canlı denenmedi. Microsoft'un bağlantı süresi ve bölgesel erişim kısıtları gelecekte değişebilir.
- EXE dosyaları Authenticode ile imzalanmadı; imza gerektiren uygulama güncelleme doğrulaması imzasız EXE ile tamamlanmaz.
- .NET 8 desteği 10 Kasım 2026'da sona erdi. Bu dar kapsamlı medya güncellemesinde mevcut uygulama hedefi korunarak son güvenlik yaması kullanıldı. Uzun vadede Microsoft tarafından desteklenen .NET 10 LTS'e geçiş ve Windows cihazlarda uyumluluk testleri önerilir.
