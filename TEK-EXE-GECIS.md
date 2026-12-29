# 3.6.15 → 3.6.16 güvenli geçiş

1. Normal kullanıcı paketi (win-x64 / win-arm64 .zip): sadece özgün isimli EXE.
2. Geçiş paketi (-IMZALI.zip): aynı EXE, Fido.ps1, FIDO-LICENSE.txt ve INTER-OFL.txt. 3.6.15 güncelleyicisinin değiştirilmeyen dört dosyalı şeması bunları zorunlu tutar. Eski güncelleyici -IMZALI.zip'i öncelikli seçer; 3.6.16 normal tek EXE'yi seçer.
3. Dört ZIP ayrı imzalanır. GitHub taslağındaki dört ZIP ve SHA256SUMS.txt dosyalarını IMZALANACAK-PAKETLER klasörüne yerleştirin; FINAL-PAKETLERI-IMZALA.cmd çalıştırın. Üretim açık anahtarı değişmez. Anahtarı yeniden oluşturmayın; özel anahtar yalnız geliştiricinin Windows profilindedir.
4. 3.6.16 ilk başlangıçta AppData içindeki Fido'yu hash ile doğrular, eski işçiye aynı app-ready kanıtını gönderir. Commit görülmeden eski dosyalara dokunulmaz.
5. Commit sonrası sadece birebir bilinen 3.6.15 sürüm dosyaları işlem klasörünün legacy-files altına taşınır; yerel belgeler/ISO'lar silinmez. Eski EXE ve dört uygulama dosyasının geri alma yedeği korunur. Gizli dosyaları gösterirseniz .wid-update-* kurtarma klasörü ve kilit görünebilir.
6. Sonraki uygulama güncellemelerinde tek EXE işlemi için de yedekleme ve geri alma kullanılır. GERI-YUKLE.ps1 kaynak paketinden çağrılabilir; hem eski dört dosyalı hem tek dosyalı günlükleri destekler.

## Canlı güncelleme kabul testi
- 3.6.15'ten ayrı, yazılabilir bir NTFS klasörüne tam paketi çıkarın. Orijinal EXE ismi korunmalı; programı yönetici olarak çalıştırmayın.
- İçine rastgele bir deneme dosyası ekleyin; ayarlar, tema ve indirme geçmişini kaydedin.
- İmzalı 3.6.16 genel yayınından sonra 3.6.15'te Ayarlar > Güncellemeleri kontrol et > Yeni sürümü indir ve yükle.
- İndirme, imza, yedek, kapanma, yeniden açılma, Hakkında 3.6.16 sürüm ve Fido katalog listesi; eski dağıtım dosyalarının taşınması, kullanıcı dosyası/ayarları korunması kontrol edilir.
- Test kurulumu başarısızsa eski dosyalar geri alınmalı. Başarısız imzayı zorla geçmeyin. Gerçek fiziksel ARM64 test ve canlı geri alma testi ayrı kaydedilir.
