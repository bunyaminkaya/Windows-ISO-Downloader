# Windows ISO Downloader 3.6.8 — Düğme ve uyumluluk ekranı düzeltmesi

**Temel:** v3.6.7 Aşama 1, Paket 2 kaynak paketi.

## Kullanıcı geri bildirimine yönelik değişiklikler

- Uygulama genelinde ortak WPF düğme şablonu yeniden düzenlendi: doğal ölçü, en az 38 DIP yükseklik, metin sarma, ortalama, piksel yerleşim yuvarlama ve klavye odak rengi. Ana indirme/duraklatma, Office ve sonuç işlemlerindeki sabit düğme ölçüleri minimum ölçüye dönüştürüldü. SHA-256 karşılaştırma düğmesinin alanla eşleşen 44 DIP yüksekliği korundu.
- Dört araç sekmesi ve indirme yöneticisinin iki sekmesi aynı WrapPanel kullanır. Başlıklar pencere daraldığında sonraki satıra geçer; tam metin ve kenarlık için kendi ölçüleriyle yerleştirilir. Üstteki semibold sekme yazı kalınlığı içerikteki metinlere taşınmaz.
- Microsoft sistem iletişim kutuları işletim sistemi tarafından çizilir; uygulama içi düğme şablonları değiştirilmiştir.
- Windows 11 uyumluluk ekranındaki uzun metin çıktısı kaldırıldı: donanım, bilgisayarınız, minimum gereksinim ve durum sütunlarından oluşan tablo kullanılır. RAM, işlemci çekirdek/hız/bit, sistem diski ve boş alan, TPM, UEFI, Secure Boot, işlemci modeli, grafik/ekran ayrı satırlarda gösterilir.
- Yeşil vektör onay: ölçülen koşul karşılanıyor. Kırmızı çarpı: koşul karşılanmıyor ve minimum gereksinim kırmızı yazılır. Sarı vektör uyarı: veriye erişilemedi veya manuel doğrulama gerekli. Üstte durumların adetleri görünür. Simge ve tooltip koyu/açık tema kaynaklarını kullanır. Tablo metinleri normal ağırlıkta, başlıklar ve donanım adları yarı kalın Inter.
- TPM 2.0 mevcut fakat hazır değilse manuel kontrol gerektirir. CPU model listesi ve grafik/ekran koşulları kesin olarak doğrulanmaz; program tam Windows 11 yükseltme uygunluğu iddiasında bulunmaz. Diskteki boş alan ayrıca belirtilir; disk kapasitesi kontrolü ile karıştırılmaz. BIOS, TPM veya kayıt defteri ayarları değiştirilmez.
- Türkçe ve İngilizce değerler/başlıklar, tema, Inter fontları ve diğer araçlar korunur.

Resmî minimum gereksinimler: https://support.microsoft.com/en-us/windows/experience/compatibility/windows-11-system-requirements

## Doğrulama

- 36 XAML Button bildirimi ve programatik Office düğmesi kaynak düzeyinde incelendi. Tüm ortak tema, Inter, bağlantı, pencere, kurulum ve teknik araçların statik kontrolleri başarılı.
- Her iki tema için durum metni, tablo ve simge zeminlerinde kontrast oranı en az 4.5:1.
- C# fixture testlerinde ölçülen RAM, minimum RAM, başarısız depolama ve TPM, eksik verinin uyarı durumu ve İngilizce değerler eklendi.
- Windows WPF smoke testlerine ortak düğme ve sekme şablon ölçüleri, dört sekme, iki tema, iki dil, donanım tablo renkleri ve farklı pencere boyutları eklendi.
- Bu ortamda Windows/WPF ve .NET 8 SDK yoktur. C# derleme ve gerçek Windows çizimi/ölçekleme testleri henüz çalıştırılamadı. Bu dosya kaynak önizlemesi olarak teslim edilir, genel yayın yapılmamıştır.

## Kurulum

Eski programı kapatın, ZIP'i yeni klasöre çıkarın ve `WindowsISODownloader\\Kurulum.cmd` çalıştırın.
