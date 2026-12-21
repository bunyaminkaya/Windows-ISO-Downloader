# Windows ISO Downloader 3.6.3 — pencere ve DPI düzeltmesi
21 Aralık 2026

- Pencere içeriği tek bir orantılı WPF yüzeyi olarak yerleştirilir. Genişlik kullanılabilir alana uyarlanır; yükseklik yetersizse bütün yüzey aynı oranda küçülür. Ana kaydırma çubuğu ve genişliğe bağlı satır değişimleri kaldırıldı.
- Başlık, ürün seçimleri, ilerleme, indirme sonrası SHA-256 kartı, site bandı ve alt düğmeler tek akışta kalır. Alt düğmeler site bandını takip eder; büyütülen pencerede araya esneyen boş satır girmez.
- Açılır seçim listeleri ve ürün bilgisi ipucu pencerenin boyutu, konumu, durumu veya DPI değişirken kapatılır. İpucu ve menüler uygulamanın açık/koyu temasını kullanır; ipucu genişliği sınırlıdır.
- PerMonitorV2 DPI bildirimi eklendi. Kullanıcı normal yeniden boyutlandırma veya taşıma yaptığında pencere ölçüleri geri yazılmaz. Asgari pencere boyutu 720 × 450 DIP olup çalışma alanına göre sınırlandırılır.
- Küçük pencerelerde bütün içerik görünür kalsın diye metinlerin ve düğmelerin de küçülmesi bilinçli bir tercihtir. Büyük pencerelerde içerik doğal boyutunun üzerinde büyütülmez.
- Mevcut ISO kataloğu, Fido, indirme/devam, Office, CLI, doğrulama ve güncelleme işlevleri bu sürümde değiştirilmedi.

Doğrulama: 1.190 matematiksel yerleşim kontrolü, XAML yapısal testleri, mevcut işlev testleri ve iki mimari için derleme tamamlandı. Gerçek Windows WPF sınır testi kaynakta ve Windows CI iş akışında bulunur; bu Linux ortamında yalnızca derlenebildi, çalıştırılamadı. Ayrıntılar DOGRULAMA-RAPORU.md dosyasındadır.
