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

Varsayılan kaynakta açık anahtar bilgisi boştur; özel anahtar pakette yoktur. İmzasız paketin otomatik kurulması için aşağıdaki yayıncı adımlarını bir defa uygulayın. Daha önce yayımlanan 3.6.11 ve önceki sürümler yeni otomatik kurulum kodunu içermediğinden ilk 3.6.12 kurulumu elle yapılmalıdır.

### Bünyamin Kaya — imzasız GitHub CI paketleri için

1. Kaynak ZIP'in tamamını yeni bir klasöre çıkarın.
2. Kendi Windows hesabınızla PowerShell'de kök klasörde ` .\YAYIN-ANAHTARI-OLUSTUR.ps1 ` çalıştırın. Özel anahtar Windows kullanıcısının kriptografik anahtar deposunda oluşturulur ve dışarı aktarılmaz; kaynak içindeki `WindowsISODownloader/UpdateTrust.json` dosyasına yalnızca açık anahtar yazılır. Mevcut açık anahtarı sessizce değiştirmek yasaktır.
3. Aynı kaynakla `WindowsISODownloader/Kurulum.cmd` çalıştırıp 3.6.12'yi kurun. GitHub kaynaklarına **aynı açık anahtarlı UpdateTrust.json** dosyasını dahil edin. Bundan sonraki tüm sürümler aynı dosyayı taşımalıdır.
4. Her yeni sürümü test edip GitHub derlemesinden x64 ve ARM64 ZIP'lerini alın. Açık anahtar yapılandırılmışsa CI sürümü **taslak** olarak oluşturur; özel anahtar GitHub'a konmaz.
5. Her iki değişmemiş ZIP'i, aynı Windows profilinde örneğin:

   ```powershell
   .\YAYIN-PAKETINI-IMZALA.ps1 -ZipPath '.\Windows-ISO-Downloader-win-x64.zip' -Tag 'v3.6.13'
   .\YAYIN-PAKETINI-IMZALA.ps1 -ZipPath '.\Windows-ISO-Downloader-win-arm64.zip' -Tag 'v3.6.13'
   ```

   Her ZIP'in yanında ayrı `.zip.sig` dosyası oluşur. Gerçek hedef sürüm etiketini kullanın. Betik EXE sürümünü ve mimarisini denetler; imzalamadan önce paketi kendiniz test edin. İmzadan sonra ZIP'i değiştirmeyin.
6. GitHub taslak sürümüne her ZIP'in eşleşen `.sig` dosyasını yükleyin, ZIP ve SHA256SUMS dosyasının mevcut olduğunu doğrulayın ve sürümü yayımlayın. Kullanıcılar ilk kurulumdan sonraki sürümleri Ayarlar'dan otomatik yükleyebilir.

Açık anahtar yapılandırılmışsa eksik, yanlış veya değiştirilmiş imza kabul edilmez; Authenticode yöntemine sessiz geri dönüş yapılmaz. İmza, depo adı, sürüm etiketi, mimari, gerçek ZIP adı/boyutu ve SHA-256 değerini bağlar. Özel anahtarın bulunduğu Windows profilinin güvenli devamlılığını sağlayın. Anahtar kaybı durumunda otomatik güven zinciri devam edemez; yeni güven anahtarını taşıyan bir manuel kurulum gerekir.

## Olağanüstü durum / yedek

Güncelleme sırasında güç kesilirse, Windows ISO Downloader.exe'nin bulunduğu klasördeki `.wid-update-<kimlik>/backup` ve `journal.json` dosyaları geri dönüş için kalır. Normal başlatma başarısızlığında geri alma otomatik yapılır; elektrik kesintisi veya çalışan süreç zorla sonlandırılırsa tüm dosyaların otomatik geri dönmesi garanti edilmez. Programı ve güncelleyiciyi kapattıktan sonra güvenilir kaynak paketindeki `GERI-YUKLE.ps1 -UpdateStage '<ilgili klasörün tam yolu>'` ile hash kontrollerinden geçen önceki dosyaları geri yükleyin. Betik yalnız dört uygulama dosyasına dokunur. Yedekler güvenliğiniz için otomatik silinmez.

## Doğrulama

Statik kaynak, kaynak-kopyalama ve yerleşim testleri çalıştırılmıştır. Gerçek Windows derlemesi, PowerShell anahtar işlemi, imzalı iki sürüm arasında canlı indirme, ilk açılış, geri alma ve x64/ARM64 koşulları genel yayından önce doğrulanmalıdır. C# test projesinde RSA, değiştirilmiş paket, yol taşması, tam ve kısmi dosya işlemi geri dönüş testleri eklenmiştir.
