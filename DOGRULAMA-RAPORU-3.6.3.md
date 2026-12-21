# Windows ISO Downloader 3.6.3 — doğrulama raporu
21 Aralık 2026

- .NET SDK 8.0.428 ile Windows x64 ve ARM64 self-contained tek EXE üretildi. Uygulama sürümü 3.6.3.0, PE mimarileri 0x8664 / 0xAA64, PerMonitorV2 bildirimi ve 8.0.34 çalışma zamanı kontrol edildi.
- Mevcut Windows/Office/Server/diğer ürün katalogları, Fido, indirme ve doğrulama mantığı korunmuştur. Gömülü Fido paketle gönderilen dosyayla birebir eşleşmektedir.
- 1.190 saf yerleşim algoritması kontrolünde farklı pencere şekilleri, çözünürlükler, DPI ölçekleri ve içerik yükseklikleri incelendi. Bunlar gerçek ekran çizimi testleri değildir.
- XAML yapısal kontrolleri: ana kaydırmanın kaldırılması, bütün yüzeye eş ölçek, otomatik satırlar, site bandına komşu alt bölüm, eşit SHA-256 ölçüleri, temalı ipucu ve açılır liste, DPI bildirimi. Önceki olaylar ve ürün seçimleri korunmuştur.
- 37 indirme, 13 devam/yeniden deneme, 488 ek kontrol, 29 Windows medya kontrolü ve Server katalog testleri geçti.
- 37 Fido, 4 SDK sağlık, Office kurulum betiği taklit ve 6 Python bağlantı sağlığı testi geçti. XAML, resx, csproj ve manifest XML yapısı geçerlidir.
- Tests/ViewportWpfSmoke projesi gerçek WPF XAML öğelerinin ölçülerini, SHA-256 hizasını ve alt alanın yerini farklı boyutlarda denetler. Bu proje 0 uyarı, 0 hata ile derlendi ve Windows CI çalışmasına eklendi. Bu ortamda gerçek Windows WPF çizimi, etkileşimli sürükleme ve farklı DPI'lı fiziksel ekran testi yapılamadı; görsel sonuçlar henüz Windows üzerinde doğrulanmış değildir.
- Canlı ISO sorguları ve tam indirmeler bu sürümde yeniden çalıştırılmadı. Önceki doğrulamalar DOGRULAMA-RAPORU-3.6.1.md ve DOGRULAMA-RAPORU-3.6.2.md dosyalarında korunmuştur.
- Authenticode imzası eklenmedi. Mevcut .NET 8 çalışma zamanı hedefi değiştirilmedi.
