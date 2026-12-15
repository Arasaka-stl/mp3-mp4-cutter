# Üçüncü parti yazılımlar / Third-party notices

Bu projenin kaynak kodu MIT lisanslıdır (bkz. `LICENSE`). Aşağıdaki bileşenler kendi lisanslarıyla gelir.

## FFmpeg

Uygulama ses/video işlerini [FFmpeg](https://ffmpeg.org/) ile yapar. FFmpeg depoda **yoktur**;
uygulama `ffmpeg.exe` ve `ffprobe.exe` dosyalarını ayrı bir program olarak çalıştırır (kütüphane olarak bağlanmaz).

GitHub Releases'taki hazır Windows paketi, [BtbN/FFmpeg-Builds](https://github.com/BtbN/FFmpeg-Builds)
`win64-gpl` derlemesini içerir:

- Sürüm: `N-129876-gaf226e2171-20261211`
- Lisans: **GNU GPL v3 veya sonrası** (paketin `ffmpeg/LICENSE.txt` dosyası)
- Kaynak kodu: https://git.ffmpeg.org/ffmpeg.git (commit `af226e2171`),
  ayna: https://github.com/FFmpeg/FFmpeg/commit/af226e2171
- Derleme betikleri: https://github.com/BtbN/FFmpeg-Builds

FFmpeg is a trademark of Fabrice Bellard. This project is not affiliated with the FFmpeg project.

## .NET ve NuGet paketleri

| Bileşen | Lisans |
|---|---|
| .NET Runtime / WPF (hazır pakete gömülü) | MIT |
| CommunityToolkit.Mvvm | MIT |
| xUnit (yalnızca testler) | Apache-2.0 |
| Microsoft.NET.Test.Sdk, coverlet.collector (yalnızca testler) | MIT |
