# Windows ISO Downloader 3.6.2 — doğrulama raporu
21 Aralık 2026

- .NET SDK 8.0.428 ile Windows x64 ve ARM64 self-contained tek EXE üretildi. Uygulama sürümü 3.6.2.0, PE mimarileri 0x8664 / 0xAA64 ve 8.0.34 çalışma zamanı doğrulandı.
- Fido.ps1, Windows ürün kataloğu, indirme, Office ve SHA-256 hesaplama kodu 3.6.1 ile aynı bırakıldı. Gömülü Fido, paketle gönderilen dosyayla birebir eşleşiyor.
- 45 pencere genişliği/sınır değer kontrolü; XAML yapı testi (ana ScrollViewer, ana Viewbox'ın kaldırılması, eylemlerin WrapPanel ile akışı, 44 DIP hash kutuları ve düğmesi, olaylar).
- Eski ve yeni XAML karşılaştırmasında önceki bütün adlandırılmış kontroller, Click/SelectionChanged olayları ve ürün seçeneklerinin sıralaması korundu.
- C# regresyon testleri: 37 indirme, 13 devam/yeniden deneme, 488 ek kontrol, 29 medya doğrulama ve 45 yerleşim kontrolü geçti. Server ISO/VHD seçimi kontrolü de geçti.
- 37 Fido, 4 SDK sağlık, Office kurulum betiği taklit ve 6 Python bağlantı sağlığı testi geçti. XAML, resx ve csproj XML yapısı geçerli.
- Önceki 3.6.1 ISO canlı doğrulama raporu DOGRULAMA-RAPORU-3.6.1.md olarak korunmuştur; bu sürümde canlı ISO sorguları yeniden yapılmadı.
- Gerçek Windows üstünde pencerenin büyütülmesi, farklı DPI ekranlar ve SHA-256 kartının görsel çizimi doğrulanamadı; Linux çapraz derleme ve yapısal testler gerçek Windows görsel testi yerine geçmez. EXE dosyaları Authenticode ile imzalanmadı.
- Mevcut .NET 8 hedefi değiştirilmedi; 8.0.34 .NET 8'in son güvenlik yamasıdır ve .NET 8 desteği sona ermiştir.
