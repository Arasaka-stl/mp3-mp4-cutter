# MP3/MP4 Düzenleyici (MP3/MP4 Cutter)

**English:** A small Windows app to cut MP3 and MP4 files, delete a section from the middle, join files,
adjust volume and fade, and extract the audio of an MP4 as MP3. FFmpeg does the work.
Download the ready-to-run package (no install, FFmpeg included) from [Releases](../../releases):
`MP3MP4Duzenleyici-win-x64.zip`. The UI is in Turkish. Source code is [MIT](LICENSE) licensed;
the bundled FFmpeg is GPL v3, see [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
Build: .NET 10 SDK, put `ffmpeg.exe` and `ffprobe.exe` in `src/MediaEditor.App/ffmpeg/`,
then `dotnet run --project src/MediaEditor.App`. Tests: `dotnet test`.

---

**Türkçe:**
MP3 ve MP4 dosyalarını kesmek, ortasından parça silmek, birleştirmek, ses seviyesini ve fade'i ayarlamak,
MP4'ün sesini MP3 olarak çıkarmak için küçük bir Windows uygulaması. İşi FFmpeg yapar.

## İndir

Hazır paket (kurulum gerekmez, FFmpeg dahil): [Releases](../../releases) sayfasındaki
`MP3MP4Duzenleyici-win-x64.zip`. Zip'i açıp `MP3MP4Duzenleyici.exe`'yi çalıştırın.

## Kullanım

- **Kes:** Dosyayı açın ya da pencereye sürükleyin. Oynatıp `Burası` düğmeleriyle başlangıç ve bitişi
  seçin (ya da elle yazın, örn. `00:01:30,5`). "Bu aralığı tut" seçili kısmı kaydeder,
  "Bu aralığı sil" o kısmı çıkarıp gerisini kaydeder.
- **Birleştir:** Dosyaları ekleyin, sırayı sürükleyerek değiştirin, Kaydet. Hepsi MP3 ya da hepsi MP4 olmalı.
- **Ses çıkar:** Bir MP4'ün sesini MP3 (192 kbps) olarak kaydeder.

Hızlı mod videoyu yeniden kodlamaz, anında biter ve kalite bozulmaz, ama MP4'te kesim en yakın anahtar kareye
denk gelir. "Tam hassas kesim" tam saniyesinde keser, daha yavaştır. Kaynak dosyanın üzerine hiçbir zaman yazılmaz.

## Derleme

Gerekenler: .NET 10 SDK (Visual Studio 2026 ya da `dotnet` komutu).

1. `src/MediaEditor.App/ffmpeg/` klasörüne `ffmpeg.exe` ve `ffprobe.exe` koyun (ayrıntı o klasördeki README'de).
2. Çalıştırmak için: `dotnet run --project src/MediaEditor.App` ya da Visual Studio'da `MediaEditor.slnx`'i açıp F5.
3. Paket için: `dotnet publish src/MediaEditor.App -p:PublishProfile=win-x64`.
   Çıktı `src/MediaEditor.App/bin/publish/win-x64/` klasöründedir; klasörü istediğiniz yere kopyalayıp
   `MP3MP4Duzenleyici.exe`'yi çalıştırın. Kurulum gerekmez.

## Testler

`dotnet test` çekirdek kütüphaneyi gerçek FFmpeg ile, küçük örnek dosyalar üretip dener.
FFmpeg PATH'te değilse `FFMPEG_DIR` ortam değişkeniyle klasörünü gösterin.

## Lisans

Kaynak kodu [MIT](LICENSE) lisanslıdır. Hazır paketteki FFmpeg GPL v3 lisanslıdır;
ayrıntılar ve kaynak kodu bağlantıları [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) dosyasında.
