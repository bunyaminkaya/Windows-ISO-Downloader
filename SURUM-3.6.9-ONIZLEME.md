# Windows ISO Downloader 3.6.9 — MC3072 derleme düzeltmesi

v3.6.8 Windows kurulumunda bildirilen `SystemToolsWindow.xaml(94,26): MC3072: FontWeight` hatası giderilmiştir.

`Grid` kontrolünün doğrudan `FontWeight` özelliği yoktur. Var olan normal yazı ağırlığı korunarak WPF'nin `TextElement.FontWeight="Normal"` bağlı özelliği kullanılmıştır.

- Uyumluluk tablosu, kesilmeleri önlemeye yönelik sekme/düğme değişiklikleri, Inter ve tema renkleri aynen korunur.
- Tüm XAML kaynaklarında metin özelliklerini doğrudan desteklemeyen panel/şekil elemanlarına `FontWeight`, `FontFamily`, `FontSize`, `FontStyle`, `FontStretch`, `Foreground` yazılması için ek statik regresyon denetimi.
- Önceki kaynak, manifest ve kurulum scripti değişmedi (XAML satır düzeltmesi ve sürüm numarası dışında uygulama kodu aynı).
- Tüm yerel statik regresyon testleri geçti. Bu Linux ortamında Windows WPF/.NET SDK bulunmadığı için gerçek Windows derlemesi gerçekleştirilmedi.

Eski programı kapatın, ZIP'i yeni bir klasöre ayıklayın ve `WindowsISODownloader\\Kurulum.cmd` çalıştırın.

WPF referansı: https://learn.microsoft.com/dotnet/api/system.windows.documents.textelement.fontweight
