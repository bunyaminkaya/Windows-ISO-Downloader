# 3.6.18 — Sentinel ve regresyon testi düzeltmesi / doğrulama durumu

- Önceki tanı paketinin Windows .NET 8 derlemesi: kullanıcı raporunda 0 uyarı, 0 hata.
- D: sürücüsü NTFS, 290,95 GiB boş alan; daha önce Windows 10 ISO aktarımı tamamlandı ve SHA-256 hesaplandı.
- Sağlayıcı bağlantı yanıtı (kullanıcı tarafından doğrulandı): Sentinel marked this request as rejected. Bu yanıt dosya aktarımı başlamadan alındı.
- Son düzeltme: ret sınıflandırması, tekrarların durdurulması, oturum içi 10 dakika bekleme, bağlantı çözümlemelerinin sıraya alınması ve resmi indirme sayfası düğmesi.
- 12 Python kaynak/yapı test grubu: başarılı (YAPISAL-TEST-SONUCU-3.6.18.txt). Yeni yapısal kontroller sağlayıcı reddi akışını da kapsar.
- Kullanıcının son Windows raporunda WPF derlemesi ve kurulum dosyalarının 61 dosyalık hazırlama testi başarılı. ISO seçim, aktarım güvenliği, sürdürme, geçmiş, donanım eşikleri, WIM ve 530 Office/CLI/ürün/güncelleme kontrolü başarılı. Test, eski Fido arşivleme kontrolünde durdu.
- Kök neden: test güncel gömülü Fido dosyasını, sabit eski sürüm SHA-256 listesinde bekliyordu. Test artık bilinen eski dosyanın doğrulanmış ve değişmez örneğini kullanır. Üretim arşivleme listesi, güncelleme güvenliği, açık anahtar ve uygulama kaynak kodu değiştirilmedi. Değiştirilmiş dosya, commit öncesi koruma, birebir arşiv ve tekrarlı temizlik kontrolleri eklendi.
- Düzenlenen C# regresyonlarının ve yerel WPF duman testinin Windows üzerinde yeniden çalıştırılması bekleniyor. Python kurulu değilse kaynak testleri atlanabilir; hazırlama ortamında tüm 12 kaynak testi tekrar başarılı oldu.
- Kullanıcının ekran görüntüsünde Windows 10 ve Windows 11 eşzamanlı aktarımı başladı ve bağımsız ilerleme/hız gösterildi. İki ISO’nun tamamlanması, duraklatma/sürdürme ve fiziksel ARM64 testi ayrıca doğrulanacak.
- Güncelleme imzası ve paket yayını yapılmadı. Genel 3.6.17 değiştirilmedi.

## Son Windows testi (31 Aralık 2026)

- Kullanıcının son raporunda derleme, 61 kaynak dosyası, 42 katalog kontrolü, 1190 DPI/yerleşim kontrolü, RSA/yedek/geri alma, eski Fido arşivleme ve 240 gerçek WPF sınır kontrolü dahil çalıştırılan tüm teknik testler başarılı.
- Windows 10 ve 11 aynı anda indirildi; kullanıcı ARM64 dışında sorun olmadığını bildirdi. Son çalıştırmada isteğe bağlı canlı bağlantı ve ISO bağlama testleri atlandı; Python bulunmadığı için statik testler yerelde atlandı, hazırlama ortamında başarılı.
- Fiziksel ARM64 cihaz testi yapılamadı. ARM64 paketinin derleme ve yapısal denetimi yayın iş akışında yapılacaktır; bu fiziksel cihaz testi yerine geçmez.
- 3.6.18 otomatik güncelleme saha testi, imzalar ve genel yayın sonrasında yapılabilir.


## Yayıncı açık anahtarı geçişi

- Windows yeniden kuruldu; eski özel anahtar bulunamadı. Kullanıcı yeni, yalnız açık RSA-3072 anahtarını sağladı. Yeni açık anahtar eskisinden farklıdır.
- İlk taslakta her iki mimari derlemesi ve CI kontrolleri başarılıydı; eski güven anahtarı taşıyan paketler imzalanmayacak, genel yayın yapılmadı.
- Yeni PFX imza betiği anahtarı geçici yükler, aynı açık anahtarı ve paketteki birebir gömülü güven kaynağını kontrol eder. Önceki 3.6.18 taslak ZIP hash'lerini reddeder.
- Kullanıcı bir defa manuel geçmelidir. Uygulamanın RSA/PKCS1 SHA-256 imza doğrulama mantığı değiştirilmedi. Yeni anahtarlı otomatik güncelleme gerçek testi bir sonraki sürümde yapılabilir; fiziksel ARM64 testi hâlâ yapılmadı.
