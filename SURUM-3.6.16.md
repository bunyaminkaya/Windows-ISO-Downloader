# Windows ISO Downloader v3.6.16

- Normal x64 ve ARM64 ZIP paketleri yalnızca Windows ISO Downloader.exe içerir.
- Fido, Inter ve lisans metinleri EXE içinde gömülüdür. Hakkında → Lisanslar ve kaynak kod bölümünden lisansları okuyabilirsiniz.
- Fido, kullanıcının yerel AppData dizinindeki sürüm ve SHA-256 ile ayrılmış önbelleğe güvenli biçimde çıkarılır; değiştirilmiş betik çalıştırılmaz.
- Programın önceki güven zinciri korunur. v3.6.15 için dört dosyalı -IMZALI.zip geçiş paketleri bulunur. Yeni sürüm normal tek EXE paketini tercih eder.
- Başarılı güncelleme sonrasında yalnızca hash değeri bilinen eski dağıtım dosyaları kurtarma arşivine taşınır; ISO dosyaları ve değiştirilmiş belgeler korunur. Geri alma yedeği gizli .wid-update-* klasöründe kalır.

**İndirme:** Yeni kurulumlarda mimarinize uygun normal Windows-ISO-Downloader-win-x64.zip veya Windows-ISO-Downloader-win-arm64.zip kullanın. -IMZALI.zip dosyaları v3.6.15 güncelleyicisinin geçiş paketleridir. İki normal ve iki geçiş ZIP'i ayrı RSA imzaları ile doğrulanır. Authenticode EXE imzası değildir. İlk güven zincirine geçmek için v3.6.15 manuel kurulmuş olmalıdır.

**Test:** Genel yayından önce Windows derleme, paket içeriği, imzalar ve eski sürümden geçiş doğrulanmalıdır. ARM64 cihaz testi ayrıca gerekir.
