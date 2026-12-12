# Durum

## Yapıldı
- FişCebi .NET MAUI (Android) prototipi: fiş listesi, fiş ekleme (fotoğraf ya da galeri), aylık özet.
- Yapay zekâ: Claude ile fiş okuma ve aylık yorum. Anahtar yoksa demo modu çalışır.
- Emülatörde uçtan uca denendi: liste, galeriden fiş seçme, formun dolması, özet ekranı.

## Kalan
- Gerçek API anahtarı: `src/ReceiptPocket/Resources/Raw/ai.env` dosyasına `ANTHROPIC_API_KEY=...` (git'e girmez).
- Design system ve onaylı ekran tasarımları yarım kaldı (teslim süresi yüzünden atlandı).

## Derleme notu
- JDK 21 yok; Android Studio'nun JDK 25'i ile `-p:LatestSupportedJavaVersion=25.0.99` kullanılıyor.
- Android SDK'da `platforms/android-36`, `android-37.0` klasörüne symlink.

```bash
dotnet build -f net10.0-android -t:Install "-p:JavaSdkDirectory=/Applications/Android Studio.app/Contents/jbr/Contents/Home" "-p:AndroidSdkDirectory=$HOME/Library/Android/sdk" -p:LatestSupportedJavaVersion=25.0.99
```

## Sırada
- Tanıtım videosu, Drive'a yükleme, WhatsApp grubunda paylaşım.
