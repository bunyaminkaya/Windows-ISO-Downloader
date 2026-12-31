# Windows ISO Downloader v3.6.17 Final

31 Aralık 2026. 3.6.16 genel yayınından türetilen kaynak. Birinci aşama teknik geliştirmeleri ve doğrulamaları.

- Ayarlar → ISO ve sistem araçları → Windows uyumluluğu: Windows 10 (22H2 x64), Windows 11 (x64/ARM64) ve Windows Server 2025 (x64) minimum donanım düzeyleri aynı tabloda.
- Mevcut değer, ayrı minimum gereksinimler, yeşil onay, kırmızı karşılamıyor, sarı kontrol gerekli ve nötr zorunlu değil durumları. Bilinmeyen değerler uyumlu kabul edilmez. İşlemci modeli, grafik, sunucuya özgü komut seti/bellek/ağ gibi ölçülmeyen gereksinimler için manuel kontrol.
- Windows 10 mimari değişikliğinde de resmi sürüm etiketi tekrar sorgulanır. Önbellek tam süre sınırında yenilenir.
- İndirme kuyruğu, kayıp bağlantı / güvenli devam, geçmiş, paralel aktarım, hız sınırı, ISO metadata ve uyumluluk matrisi için genişletilmiş regresyon testleri; gerçek Windows sorgusu ve isteğe bağlı ISO / Microsoft URL çözümleme testleri.
- 3.6.16 tek EXE paket ve mevcut RSA yayın anahtarı güven zinciri korunur.
- İptal edilmiş USB hazırlama ve ISO arşivi bu sürümde de bulunmaz.
- Ana ekran tasarımı ve yeni ürün kataloğu bu aşamada değiştirilmedi.

## Doğrulama

- Windows .NET 8 derlemesi 0 hata ve 0 uyarı, 11 kaynak testi ve 61 dosyalık kaynak hazırlama kontrolü başarılı.
- 1190 boyut/DPI ve 240 gerçek WPF öğe sınırı kontrolü; iki tema, iki dil, kuyruk durumları, hız/veri bütünlüğü ve geri alma regresyonları başarılı.
- Windows 10 x64/x86 ile Windows 11 x64/ARM64 için resmi Microsoft ISO bağlantı çözümleme testleri başarılı (ISO indirilmedi).
- Gerçek Windows donanımı sorgulandı; Windows 11 için karşılanmayan veya incelenmesi gereken sonuçlar uygulamanın test hatası sayılmaz.
- Gerçek Windows ISO'sundaki install.wim salt okunur incelendi: 6 edisyon, Build ve mimari okundu; ISO boyutu ve değişiklik zamanı değişmedi.
- Fiziksel ARM64 çalışma testi, gerçek tam ISO aktarımı ve 3.6.16 → 3.6.17 canlı otomatik güncelleme saha doğrulaması ayrıca yapılmalıdır.

## İndirme ve güvenlik

Yeni kurulumlar ve 3.6.16 kullanıcıları için normal x64/ARM64 tek EXE ZIP paketleri. Eski 3.6.15 güncelleyicisi için dört dosyalı -IMZALI.zip geçiş arşivleri korunur. Her dört ZIP, aynı RSA-3072 yayıncı anahtarıyla ayrı imzalanır; EXE Authenticode imzalı değildir. İmzalar doğrulanmadan taslak genel yayına açılmamalıdır. SHA256SUMS.txt bütünlük doğrulaması içindir, yayıncı imzasının yerine geçmez.

Ayrıntılar: DOGRULAMA-RAPORU-3.6.17.md.
