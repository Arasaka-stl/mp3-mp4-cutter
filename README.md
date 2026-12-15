# MP3/MP4 Düzenleyici (MP3/MP4 Cutter)

[English](#english) · [Türkçe](#türkçe)

## English

A small Windows app to cut MP3 and MP4 files, delete a section from the middle, join files,
adjust volume and fade, and extract the audio of an MP4 as MP3. FFmpeg does the work.
The user interface is in Turkish.

### Download

Ready-to-run package (no install, FFmpeg included): `MP3MP4Duzenleyici-win-x64.zip` on the
[Releases](../../releases) page. Unzip it and run `MP3MP4Duzenleyici.exe`.

### Usage

- **Cut (Kes):** Open a file or drag it onto the window. Play it and use the `Burası` ("here") buttons to set
  the start and end (or type them, e.g. `00:01:30,5`). "Bu aralığı tut" (keep this range) saves the selected part;
  "Bu aralığı sil" (delete this range) removes that part and saves the rest.
- **Join (Birleştir):** Add files, drag to reorder, then Save. All files must be MP3 or all must be MP4.
- **Extract audio (Ses çıkar):** Saves the audio of an MP4 as MP3 (192 kbps).

Fast mode does not re-encode video, so it finishes instantly with no quality loss, but MP4 cuts snap to the
nearest keyframe. "Tam hassas kesim" (precise cut) cuts at the exact second and is slower.
The source file is never overwritten.

### Build

Requirements: .NET 10 SDK (Visual Studio 2026 or the `dotnet` CLI).

1. Put `ffmpeg.exe` and `ffprobe.exe` in `src/MediaEditor.App/ffmpeg/` (details in the README in that folder).
2. Run: `dotnet run --project src/MediaEditor.App`, or open `MediaEditor.slnx` in Visual Studio and press F5.
3. Package: `dotnet publish src/MediaEditor.App -p:PublishProfile=win-x64`.
   The output is in `src/MediaEditor.App/bin/publish/win-x64/`; copy the folder anywhere and run
   `MP3MP4Duzenleyici.exe`. No install needed.

### Tests

`dotnet test` exercises the core library against real FFmpeg by generating small sample files.
If FFmpeg is not on your PATH, point the `FFMPEG_DIR` environment variable at its folder.

### License

Source code is [MIT](LICENSE) licensed. The FFmpeg bundled in the release package is GPL v3;
details and source links are in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

---

## Türkçe

MP3 ve MP4 dosyalarını kesmek, ortasından parça silmek, birleştirmek, ses seviyesini ve fade'i ayarlamak,
MP4'ün sesini MP3 olarak çıkarmak için küçük bir Windows uygulaması. İşi FFmpeg yapar.

### İndir

Hazır paket (kurulum gerekmez, FFmpeg dahil): [Releases](../../releases) sayfasındaki
`MP3MP4Duzenleyici-win-x64.zip`. Zip'i açıp `MP3MP4Duzenleyici.exe`'yi çalıştırın.

### Kullanım

- **Kes:** Dosyayı açın ya da pencereye sürükleyin. Oynatıp `Burası` düğmeleriyle başlangıç ve bitişi
  seçin (ya da elle yazın, örn. `00:01:30,5`). "Bu aralığı tut" seçili kısmı kaydeder,
  "Bu aralığı sil" o kısmı çıkarıp gerisini kaydeder.
- **Birleştir:** Dosyaları ekleyin, sırayı sürükleyerek değiştirin, Kaydet. Hepsi MP3 ya da hepsi MP4 olmalı.
- **Ses çıkar:** Bir MP4'ün sesini MP3 (192 kbps) olarak kaydeder.

Hızlı mod videoyu yeniden kodlamaz, anında biter ve kalite bozulmaz, ama MP4'te kesim en yakın anahtar kareye
denk gelir. "Tam hassas kesim" tam saniyesinde keser, daha yavaştır. Kaynak dosyanın üzerine hiçbir zaman yazılmaz.

### Derleme

Gerekenler: .NET 10 SDK (Visual Studio 2026 ya da `dotnet` komutu).

1. `src/MediaEditor.App/ffmpeg/` klasörüne `ffmpeg.exe` ve `ffprobe.exe` koyun (ayrıntı o klasördeki README'de).
2. Çalıştırmak için: `dotnet run --project src/MediaEditor.App` ya da Visual Studio'da `MediaEditor.slnx`'i açıp F5.
3. Paket için: `dotnet publish src/MediaEditor.App -p:PublishProfile=win-x64`.
   Çıktı `src/MediaEditor.App/bin/publish/win-x64/` klasöründedir; klasörü istediğiniz yere kopyalayıp
   `MP3MP4Duzenleyici.exe`'yi çalıştırın. Kurulum gerekmez.

### Testler

`dotnet test` çekirdek kütüphaneyi gerçek FFmpeg ile, küçük örnek dosyalar üretip dener.
FFmpeg PATH'te değilse `FFMPEG_DIR` ortam değişkeniyle klasörünü gösterin.

### Lisans

Kaynak kodu [MIT](LICENSE) lisanslıdır. Hazır paketteki FFmpeg GPL v3 lisanslıdır;
ayrıntılar ve kaynak kodu bağlantıları [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) dosyasında.
