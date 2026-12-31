# Windows ISO Downloader — yayın hazırlığı (3.6.18)

1. İlgili release dalında uygulama sürümünü ve `WindowsISODownloader/UpdateTrust.json` açık anahtarını doğrulayın. Özel PFX veya parolayı depoya koymayın.
2. GitHub Actions → Build Windows EXE → Run workflow → ilgili `release-3.6.18` dalını seçin.
3. x64 ve ARM64 derlemeleri, paket yapısı ve regresyon kontrolleri başarılı olursa otomatik olarak **yayınlanmamış taslak** oluşturulur. CI imzalamaz veya genel yayın yapmaz.
4. Taslaktaki kaynak ZIP'i ayrı klasöre çıkarın; dört ZIP ve SHA256SUMS.txt dosyasını `IMZALANACAK-PAKETLER` altına koyun. Eski taslağın paketlerini kullanmayın.
5. `FINAL-PAKETLERI-IMZALA.cmd` dosyasını Windows'ta çalıştırın; SHA-256 kontrollerini inceleyip EVET yazın ve yeni yerel PFX parolanızı girin. Özel PFX dosyası ve parola bilgisayarınızda kalır.
6. Oluşan dört .zip.sig dosyasını aynı taslağa yükleyin. Her imzayı açık anahtarla ve aynı değişmemiş ZIP özetiyle doğrulayın. Sonra yayınlayın.

Genel kullanıcılar yalnızca normal mimari ZIP'ini indirip içindeki tek EXE'yi çıkarır. .NET SDK kurulumu gerekmez. 3.6.17 ve daha eski sürümlerden yeni yayıncı anahtarına bir defaya mahsus manuel geçiş gerekir; eski imza güvenliği devre dışı bırakılmaz.

Bkz. `OTOMATIK-GUNCELLEME.md` ve `SURUM-3.6.18.md`. 
