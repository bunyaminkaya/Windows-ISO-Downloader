# Windows ISO Downloader 3.6.1
21 Aralık 2026 — Windows ISO kataloğu güncellemesi

## Değişiklikler
- Windows 11 **26H2 (Build 26300.9457)** için x64 ve ARM64 Microsoft ISO seçenekleri eklendi. Fido 1.72 kaynak kataloğundaki güncel ürün kimlikleri (3813 ve 3816) yerel, güvenlik düzeltmeleri korunmuş Fido 1.72-WID.3 sürümüne aktarıldı.
- Windows 11 **25H2 v2 (Build 26200.8037)** seçeneği korunuyor. 21 Aralık 2026 denetiminde x64 ve ARM64 Türkçe bağlantıları Microsoft’tan alınabildi. Her eski ISO’nun gelecekte erişilebilir kalacağı garanti edilmez.
- Windows 10 **22H2 (ISO Build 19045.2965)** için x64 yanında x86 (32 bit) seçimi eklendi. 32 bit ISO, x86 işletim sistemi içindir; dağıtılan uygulama EXE’sinin x64/ARM64 mimarisi ayrı bir konudur.
- Güncel Microsoft ISO sayfaları dinamik olarak okunmaya devam eder. ISO adında 26H2 yazmasa bile Microsoft’un 26300 yapı ailesini içeren yeni dosya adları tanınır. Yanlış sürüm, ürün, mimari veya güvenilmeyen adres reddedilir.
- CLI’da Windows 10 x86 desteklenir; `--release 26H2`, `--release 25H2` ve `--release 22H2` kullanılabilir.
- Windows 10 22H2 genel desteği 14 Ekim 2025 tarihinde sona ermiştir. ESU kapsamındaki aylık güncellemeler (ör. 19045.7943) yeni bir özellik sürümü veya ISO demek değildir.
- Windows 11 26H1 belirli yeni cihazlar için olan ayrı sürümdür; güncel herkese açık ISO sayfaları 26H2 sunduğu için 26H1 için sahte/arşiv ISO seçeneği oluşturulmadı.
- Mevcut .NET 8 altyapısı son güvenlik yaması 8.0.34 ile yayımlandı. .NET 8 desteği sona erdiğinden .NET 10 LTS göçü ayrı bir uyumluluk çalışması olarak önerilir.
- Diğer ürünler, tasarım, dil ve tema seçenekleri, devam edilebilir indirme, hash, Office ve Server işlevleri korundu.

## Kaynaklar (21 Aralık 2026)
- https://www.microsoft.com/en-us/software-download/windows11
- https://www.microsoft.com/en-us/software-download/windows11arm64
- https://www.microsoft.com/en-us/software-download/windows10ISO
- https://learn.microsoft.com/en-us/windows/release-health/windows11-release-information
- https://learn.microsoft.com/en-us/windows/release-health/release-information/
- https://github.com/pbatard/Fido/blob/v1.72/Fido.ps1
- https://builds.dotnet.microsoft.com/dotnet/release-metadata/8.0/releases.json

## Kullanım
Paketin tamamını yeni bir klasöre çıkarın. EXE, Fido.ps1 ve FIDO-LICENSE.txt aynı klasörde kalmalıdır. Fido kopyasını eski program dosyasıyla karıştırmayın; gömülü betik bütünlük denetimi değişikliği reddeder.
