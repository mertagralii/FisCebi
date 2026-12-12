# Durum

## Yapıldı
- FişCebi .NET MAUI (Android) uygulaması, onaylı "C. Net" tasarımıyla yeniden yazıldı (XAML yok, tamamen C#).
- Ana sayfa: koyu yeşil bakiye kartı, hızlı işlemler, son fişler (tutarlar sağa hizalı sabit sütunda).
- Fiş tarama: tarama ekranı, okuma adımları, yapay zekâ kontrol formu, "fiş okunamadı" ekranı, elle ekleme.
- Fiş detayı, düzenleme ve alttan açılan silme onayı.
- Aylık özet: halka grafik, geçen ayla karşılaştırma, yapay zekâ yorumu (ay bazında önbellek), kategori çubukları.
- Ortak hesap: etkinlik oluşturma, fiş ekleme (ödeyen seçilir), yapay zekânın kişisel kalem önerisi, kalem paylaşım penceresi, "kim kime ne gönderecek" sonucu (kuruş bazlı hesap).
- Ayarlar: ad, görünüm (Açık / Koyu / Sistem), yapay zekâ modeli (Haiku / Sonnet / Opus), düşünme eforu (Düşük / Orta / Yüksek), bu ayın kullanımı (istek, token, tahmini $ ve özelliğe göre dağılım), örnek verileri yeniden yükleme.
- Koyu tema: bütün ekranlar `Theme.IsDark`'a göre renk alıyor; tema değişince ana sayfa yeniden kuruluyor.
- Fiş arşivi: taranan fişin fotoğrafı `AppDataDirectory/photos` altında saklanıyor; fotoğrafı olmayan fişler kalemlerden "kâğıt fiş" olarak çiziliyor. Özette "Bu ayın fişleri" şeridi, kategoriye dokununca filtreli arşiv, büyütülebilir ve kaydırılabilir fotoğraf görüntüleyici.
- Asistan: ana sayfadaki "Asistan" ve üstteki parıltı düğmesiyle açılıyor. Fişlerle ilgili soruları cevaplıyor, ilgili fişleri kart olarak gösteriyor; fiş ekleme, düzeltme ve silme önerilerini onay kartıyla sunuyor (onaysız kayıt yok). Sohbetten fotoğraf çekip fiş okutma ve Android ses tanımayla konuşma var.
- Claude istekleri tek istemciden geçiyor (`Services/ClaudeClient.cs`): seçili model ve efor, Sonnet/Opus'ta reddetme durumunda sunucu taraflı yedek model, kullanım kaydı.
- Emülatörde bütün ekranlar tasarımla karşılaştırıldı; gerçek Claude ile fiş okuma ve ortak hesaba fiş ekleme denendi.
- Onaylı tasarımlar: `docs/design/screens.html` ve `docs/design/screens-v2.html` (asistan, arşiv, ayarlar, koyu tema; tarayıcıda açılır).
- Gerçek API anahtarı `src/ReceiptPocket/Resources/Raw/ai.env` dosyasında (`ANTHROPIC_API_KEY`, git'e girmez).

- Tanıtım videosu hazırlandı: `FisCebi_tanitim.mp4` (dikey 1080x1920, yaklaşık 5,5 dk, git'e girmez). Ham çekim `IMG_3891.MOV` Whisper ile yazıya döküldü, tekrarlar ve duraklamalar kesildi, ses temizlendi; uygulama emülatörde bölüm bölüm kaydedildi ve konuşmaya göre yakınlaştırma, dokunma efekti ve altyazıyla kurgulandı (HyperFrames).

## Kalan
- Sesli giriş emülatörde mikrofon olmadığı için yalnızca arayüz ve hata durumu olarak denendi; gerçek telefonda denenmeli.
- Kullanım tutarı tahminidir (model fiyatı x token); faturadaki tutarla birebir aynı olmayabilir.
- Asistan sohbeti sayfa kapanınca saklanmıyor.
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
- Videoyu izleyip düzeltme isteklerini iletmek (istenirse fon müziği eklenebilir).
- Drive'a yükleme, WhatsApp grubunda paylaşım.
