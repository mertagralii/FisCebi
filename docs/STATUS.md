# Durum

## Yapıldı
- FişCebi .NET MAUI (Android) uygulaması, onaylı "C. Net" tasarımıyla yeniden yazıldı (XAML yok, tamamen C#).
- Ana sayfa: koyu yeşil bakiye kartı, hızlı işlemler, son fişler (tutarlar sağa hizalı sabit sütunda).
- Fiş tarama: tarama ekranı, okuma adımları, yapay zekâ kontrol formu, "fiş okunamadı" ekranı, elle ekleme.
- Fiş detayı, düzenleme ve alttan açılan silme onayı.
- Aylık özet: halka grafik, geçen ayla karşılaştırma, yapay zekâ yorumu (ay bazında önbellek), kategori çubukları.
- Ortak hesap: etkinlik oluşturma, fiş ekleme (ödeyen seçilir), yapay zekânın kişisel kalem önerisi, kalem paylaşım penceresi, "kim kime ne gönderecek" sonucu (kuruş bazlı hesap).
- Ayarlar: ad, yapay zekâ durumu, örnek verileri yeniden yükleme.
- Emülatörde bütün ekranlar tasarımla karşılaştırıldı; gerçek Claude ile fiş okuma ve ortak hesaba fiş ekleme denendi.
- Onaylı tasarımlar: `docs/design/screens.html` (tarayıcıda açılır).
- Gerçek API anahtarı `src/ReceiptPocket/Resources/Raw/ai.env` dosyasında (`ANTHROPIC_API_KEY`, git'e girmez).

## Kalan
- Gövde yazı tipi Android sistem fontu; IBM Plex Sans indirilmedi (isteğe bağlı, indirme onayı gerekir). Tutarlar IBM Plex Mono ile.
- Tarama ekranında canlı kamera önizlemesi yok; deklanşör sistem kamerasını açıyor. Flaş düğmesi yok.

## Derleme notu
- JDK 21 yok; Android Studio'nun JDK 25'i ile `-p:LatestSupportedJavaVersion=25.0.99` kullanılıyor.
- Android SDK'da `platforms/android-36`, `android-37.0` klasörüne symlink.
- Örnek veri sürümü değişince (`AppState.CurrentSeedVersion`) emülatördeki veriler sıfırlanır.

```bash
dotnet build -f net10.0-android -t:Install "-p:JavaSdkDirectory=/Applications/Android Studio.app/Contents/jbr/Contents/Home" "-p:AndroidSdkDirectory=$HOME/Library/Android/sdk" -p:LatestSupportedJavaVersion=25.0.99
```

## Sırada
- Tanıtım videosu, Drive'a yükleme, WhatsApp grubunda paylaşım.
