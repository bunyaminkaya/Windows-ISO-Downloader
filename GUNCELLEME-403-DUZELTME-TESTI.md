# Windows ISO Downloader 3.6.18 — güncelleme kontrolü düzeltmesi (TEST)
Sürüm numarası ve mevcut yayıncı açık anahtarı değişmedi.
GitHub REST API'sinin 403 / rate limit exceeded hatası için normal GitHub
Latest yönlendirmesi kullanılıyor. Yeni sürüm bulunduğunda kesin mimari,
SHA-256, boyut ve RSA-3072 imzası doğrulanıyor. 403/429 alınırsa hatalı
"güncel sürüm" sonucu gösterilmiyor. Eski kurulumları veya GitHub paketlerini
değiştirmeyen test kaynağıdır; final değildir.

## Windows yerel test
ZIP'in tamamını ayrı bir klasöre çıkarın. Klasörde PowerShell açın ve:
```powershell
.\TEKNIK-TESTLERI-CALISTIR.cmd -VerifyUpdateLinks
```
Canlı kontrol yayımlanmış v3.6.18'in hem x64 hem ARM64 imzalı paketinin
metadata ve imzasını doğrular. Daha eski bir sürümü yalnızca test verisi
olarak kullanır; gerçek sürüm yükseltmesi veya ZIP kurulumu yapmaz.
Test tamamlanınca aynı klasörde WID-3.6.18-TEST-SONUCU.log oluşur.
Test EXE'si WindowsISODownloader\bin\Release\net8.0-windows klasöründedir.
Uygulamayı ayrı test klasöründen açın, Ayarlar > Güncellemeleri kontrol et.
Yayımdaki son sürüm aynı olduğu için Güncel sürümü kullanıyorsunuz mesajı beklenir.
Test sürümü kendi kendini aynı versiyonla değiştirmez.
Yayımlanan eski 3.6.18 EXE'si, düzeltme sonradan yayımlansa da elle
değiştirilmelidir. 3.6.17 ve öncesinde eski yayıncı anahtarı ayrı bir
güven zinciri olduğu için otomatik geçiş yapılamaz.

Windows SDK (.NET 8) ve Windows üzerinde derleme/regresyon sonuçları beklenir.
GitHub yayını değişmeden önce test onayı ve yeni ZIP'lere mevcut yeni
yayıncı anahtarı ile yeniden imza oluşturulması gerekir.
