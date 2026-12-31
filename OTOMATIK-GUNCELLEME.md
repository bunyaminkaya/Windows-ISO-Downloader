> **Güncel v3.6.18:** Yeni PFX anahtarına bir defalık manuel geçiş aşağıda açıklanır.

> **v3.6.16:** Tek EXE ve geçiş paketi kuralları için [TEK-EXE-GECIS.md](TEK-EXE-GECIS.md) belgesine bakın. Aşağıdaki dört dosyalı akış 3.6.15 ile geriye uyumludur.

# Windows ISO Downloader — güvenli otomatik güncelleme (3.6.12)

## Kullanıcı açısından

1. Ayarlar → Güncellemeleri kontrol et. Yeni kararlı sürüm bulunursa **Yeni sürümü indir ve yükle** görünür.
2. Yeniden başlatmayı onaylayın. Paket indirilirken yüzde ve iptal düğmesi gösterilir.
3. Uygun mimari, tam dosya boyutu, SHA-256 ve yayıncı imzası doğrulanır. Doğrulama başarısızsa hiçbir kurulu dosya değiştirilmez.
4. Ayrı çalışan, mevcut uygulamanın doğrulanmış yerel kopyası ana uygulamanın kapanmasını bekler. Uygulamaya ait dört sabit dosyanın yedeğini ve hash kayıtlarını oluşturur. Yeni dosyaları aynı diskte tek tek atomik olarak değiştirir (EXE en son).
5. Yeni sürüm açılıp ilk pencereyi çizdiğinde ve Fido kaynağı gömülü kopyayla eşleştiğinde sağlıklı başlangıç bildirir. Yeni sürüm başarısız olursa güncelleme işlemi eski dosyaları geri yükler ve uygulamayı tekrar açar. Başarılı işlemde yedek korunur.

Kullanıcının ISO dosyaları, %LOCALAPPDATA%\WID içindeki tema/dil, seçimler ve indirme geçmişi değiştirilmez. Aktif işlemler varken güncelleme başlamaz. Bellekteki duraklatılmış indirme sırası uygulama kapanınca yeniden eklenebilir; yarım dosyalar silinmez. İptal, son devir başlamadan önce mümkündür. Yönetici izni istenmez; normal kullanıcıyla yazılabilir yerel NTFS klasöründe özgün EXE adını kullanın. Ağ sürücüleri, sembolik bağlantılar/junction'lar ve yönetici olarak çalıştırılan uygulama için otomatik kurulum yapılmaz.

## Yayıncı güveni — bir defalık kurulum

**GitHub'dan HTTPS ile ZIP ve SHA-256 almak, tek başına yayıncı kriptografik doğrulaması değildir.** Bu nedenle iki güvenli desteklenen yöntem vardır:

- Mevcut ve yeni EXE, Windows Authenticode ile geçerli aynı sertifikaya (aynı thumbprint) sahipse otomatik güncellenebilir. Sertifika rotasyonu bu eşleşmeyi değiştirebilir.
- İmzasız CI EXE'leri için önerilen yöntem, ayrı RSA-3072 yayın imzası ve uygulamanın içine gömülen sabit bir açık anahtardır. SHA-256 her iki yöntemde de zorunludur.

## v3.6.18 — yayıncı anahtarı geçişi

Önceki özel anahtar Windows yeniden kurulduğunda kayboldu. Yeni RSA-3072 anahtar, parola korumalı AES256_SHA256 PFX ve ayrı yedek ile oluşturuldu. Eski 3.6.17 ve önceki uygulamalar yeni anahtarı kabul etmez; kullanıcılar 3.6.18'e resmi GitHub yayınından normal ZIP ile bir defa manuel geçer. Güvenlik kapısı değiştirilmez. Eski anahtarın kaybı nedeniyle kesintisiz otomatik rotasyon mümkün değildir.

### Yayıncı için

1. WindowsISODownloader/UpdateTrust.json dosyasını sonraki sürümlerde aynen koruyun. Bu yalnız açık anahtardır.
2. Özel dosya varsayılan olarak %LOCALAPPDATA%\BunyaminKaya\WID-YayinAnahtari\WID-Update-v2.pfx adresindedir. Parolayı ayrı ve güvenli saklayın. Bir kopyayı çevrimdışı fiziksel diskte saklayın. PFX/parola GitHub, kaynak ZIP veya ChatGPT'ye yüklenmez.
3. Windows yeniden kurulduğunda yedek PFX'i kullanın. YAYIN-ANAHTARI-OLUSTUR.ps1 tarihsel adına rağmen yalnız mevcut anahtarı doğrular, yeni anahtar oluşturmaz.
4. GitHub CI tamamlanınca **yeni taslak** üzerinden dört ZIP ve SHA256SUMS.txt dosyasını IMZALANACAK-PAKETLER klasörüne indirin. Eski 3.6.18 taslağı reddedilir.
5. FINAL-PAKETLERI-IMZALA.cmd çalıştırın; EVET ve PFX parolasını girin. PFX yalnız geçici olarak belleğe yüklenir. Betik açık anahtarı, paket SHA-256, EXE sürümü, mimarisi, gömülü açık anahtarı ve imzayı doğrular. Dört adet .zip.sig oluşur.
6. ZIP dosyalarını değiştirmeden imzaları aynı taslak sürümüne yükleyin; imzalar açık anahtarla doğrulanmadan genel yayın açmayın.

Açık anahtar yapılandırılmışsa yanlış/eksik imza kabul edilmez; Authenticode yöntemine sessiz geri dönüş yoktur. İmza biçimi ve güvenli yedek/geri alma akışı değişmemiştir. PFX sertifikası EXE Authenticode imzası değildir.

## Olağanüstü durum / yedek

Güncelleme sırasında güç kesilirse, Windows ISO Downloader.exe'nin bulunduğu klasördeki `.wid-update-<kimlik>/backup` ve `journal.json` dosyaları geri dönüş için kalır. Normal başlatma başarısızlığında geri alma otomatik yapılır; elektrik kesintisi veya çalışan süreç zorla sonlandırılırsa tüm dosyaların otomatik geri dönmesi garanti edilmez. Programı ve güncelleyiciyi kapattıktan sonra güvenilir kaynak paketindeki `GERI-YUKLE.ps1 -UpdateStage '<ilgili klasörün tam yolu>'` ile hash kontrollerinden geçen önceki dosyaları geri yükleyin. Betik yalnız dört uygulama dosyasına dokunur. Yedekler güvenliğiniz için otomatik silinmez.

## Doğrulama

Statik kaynak, kaynak-kopyalama ve yerleşim testleri çalıştırılmıştır. Gerçek Windows derlemesi, PowerShell anahtar işlemi, imzalı iki sürüm arasında canlı indirme, ilk açılış, geri alma ve x64/ARM64 koşulları genel yayından önce doğrulanmalıdır. C# test projesinde RSA, değiştirilmiş paket, yol taşması, tam ve kısmi dosya işlemi geri dönüş testleri eklenmiştir.
