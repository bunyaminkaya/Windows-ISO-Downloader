# Windows ISO Downloader 3.6.10 — Ayarlar menüsü

- Ana pencerenin sağ üstünde yeni Ayarlar düğmesi. Arayüz dili ve tema seçimleri, güncelleme kontrolü, indirme yöneticisi ve geçmiş, ISO ve sistem araçları bu pencerededir.
- Dil ve tema değişiklikleri önceki ayar depolama sistemiyle otomatik kaydedilir. Açık, koyu ve mevcut sistem teması korunur. ISO dosya dili ana ekranda kalır.
- Güncelleme bildirimi Ayarlar düğmesinde görünür; güncelleme durumu pencere kapatılsa da korunur. Mevcut doğrulama ve resmi yayın sayfası akışı korunmuştur; otomatik kurulum henüz eklenmemiştir.
- USB hazırlama ve ISO arşivi sekmeleri, ilgili uygulama kodları ve kurulum/test bağımlılıkları çıkarıldı. ISO analiz aracı ve Windows 11 uyumluluk tablosu korunur.
- Arayüzde önceki Inter, temalar, esnek yerleşim ve MC3072 düzeltmesi korunur.
- Teknik yol haritası 11 yerine 9 maddeden oluşur. Ürün katalog genişlemesi ayrı aşama olarak devam eder.
- Statik kaynak ve kurulum girdisi testleri yerelde çalıştırıldı. Bu ortamdaki Windows WPF/.NET SDK eksikliği nedeniyle gerçek Windows derlemesi ve çalışma zamanı testi yapılmadı. Windows CI için yeni menü ve WPF boyut regresyonları eklendi.

Eski programı kapatın, ZIP'i yeni ve boş klasöre çıkartın, WindowsISODownloader/Kurulum.cmd çalıştırın.
