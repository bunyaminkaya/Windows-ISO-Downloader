# Windows ISO Downloader 3.6.2
21 Aralık 2026 — Pencere ve SHA-256 görünümü düzeltmesi

- Ana penceredeki sabit 1200 birim genişlikli, sadece küçülen Viewbox kaldırıldı. Form, ilerleme, sonuç kartı ve site bandı kullanılabilir pencere genişliğine uyum sağlar.
- Tam ekran ve normal pencere aynı doğal yazı tipi ölçülerini korur. Pencere daraldığında başlık, ayarlar, seçim alanları, sonuç eylemleri, site bandı ve alt menü taşmadan yeniden yerleşir. Pencere kısa olduğunda dikey kaydırma kullanılabilir.
- Görüntü alanına sığma işlemi yatay ve dikey eksenleri birbirinden bağımsız sınırlar. Kısa ekran nedeniyle pencere gereksiz yere daraltılmaz.
- SHA-256 hesaplanan ve beklenen değer kutuları iki eşit 44 DIP yüksekliğinde, iç boşluklu, yuvarlak köşeli, tema uyumlu alan olarak güncellendi.
- Karşılaştır düğmesi geniş pencerede beklenen değerle aynı yükseklik ve hizada; dar pencerede alt sıraya geçer. Hash metni sabit genişlikli Consolas ile gösterilir; tek satır desteklenir, dar alanda metin seçilebilir ve yatay olarak kaydırılabilir. Klavye odağının sınırı tema vurgusuyla görünür.
- Uzun ürün/sürüm seçimi metni ok simgesiyle çakışmaz; yer olmadığında kısaltılır ve tam metin araç ipucundan görülebilir.
- Windows 11 26H2/25H2, Windows 10 22H2, tüm ürün seçimleri, diller, renkler, mevcut indirme motoru, SHA-256 hesaplama/karşılaştırma, Fido, CLI, Office ve diğer işlevler korunmuştur.

## Doğrulama
Her iki Windows mimarisi için self-contained EXE derlenmiştir. 45 duyarlı yerleşim/sınır testi, XAML yapı testi ve mevcut regresyon testleri geçti. Linux ortamında gerçek WPF pencere çizimi, Windows DPI veya dijital imza testi yapılmadı. Önceki ISO sunucu denetim kayıtları 3.6.1 sürümüne aittir; bu arayüz sürümünde canlı ISO bağlantıları yeniden denenmedi.
