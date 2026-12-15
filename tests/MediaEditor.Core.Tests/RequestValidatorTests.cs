using MediaEditor.Core;
using static MediaEditor.Core.Tests.Fakes;

namespace MediaEditor.Core.Tests;

public class RequestValidatorTests
{
    private static CutRequest Cut(double start, double end, CutMode mode = CutMode.Keep, AudioOptions? audio = null,
        MediaInfo? input = null, string output = "/v/out.mp4") =>
        new(input ?? Mp4(), output, S(start), S(end), mode, false, audio ?? new());

    [Fact] public void Valid_cut_is_null() => Assert.Null(RequestValidator.Validate(Cut(1, 5)));

    [Theory]
    [InlineData(5, 5)]
    [InlineData(6, 5)]
    [InlineData(-1, 5)]
    public void Start_must_be_before_end(double s, double e) =>
        Assert.Equal("Başlangıç, bitişten önce olmalı.", RequestValidator.Validate(Cut(s, e)));

    [Fact] public void End_past_duration() =>
        Assert.Equal("Bitiş, dosyanın süresini aşıyor.", RequestValidator.Validate(Cut(1, 10.2)));

    [Fact] public void End_within_tolerance_is_ok() => Assert.Null(RequestValidator.Validate(Cut(1, 10.04)));

    [Theory]
    [InlineData(-21)]
    [InlineData(20.5)]
    public void Volume_out_of_range(double db) =>
        Assert.Equal("Ses seviyesi -20 ile +20 dB arasında olmalı.", RequestValidator.Validate(Cut(1, 5, audio: new(db))));

    [Fact] public void Fades_longer_than_output() =>
        Assert.Equal("Fade süreleri, çıkacak dosyadan uzun olamaz.", RequestValidator.Validate(Cut(1, 5, audio: new(0, 2, 2.5))));

    [Fact] public void Fades_measured_against_remaining_length_in_delete_mode() =>
        Assert.Equal("Fade süreleri, çıkacak dosyadan uzun olamaz.",
            RequestValidator.Validate(Cut(1, 8, CutMode.Delete, new(0, 2, 2))));

    [Fact] public void Negative_fade_is_rejected() =>
        Assert.Equal("Fade süreleri, çıkacak dosyadan uzun olamaz.", RequestValidator.Validate(Cut(1, 5, audio: new(0, -1, 0))));

    [Fact] public void Audio_options_ignored_without_audio_track() =>
        Assert.Null(RequestValidator.Validate(Cut(1, 2, audio: new(0, 5, 5), input: Mp4(audio: false))));

    [Fact] public void Deleting_everything_is_rejected() =>
        Assert.Equal("Dosyanın tamamı silinemez.", RequestValidator.Validate(Cut(0, 10, CutMode.Delete)));

    [Fact] public void Output_same_as_input_case_insensitive() =>
        Assert.Equal("Çıktı dosyası kaynak dosyayla aynı olamaz.",
            RequestValidator.Validate(Cut(1, 5, input: Mp4("/v/Tatil.mp4"), output: "/v/tatil.MP4")));

    [Fact] public void Join_needs_two() =>
        Assert.Equal("Birleştirmek için en az iki dosya ekleyin.",
            RequestValidator.Validate(new JoinRequest([Mp4()], "/v/o.mp4", new())));

    [Fact] public void Join_rejects_mixed_kinds() =>
        Assert.Equal("MP3 ve MP4 dosyaları birlikte birleştirilemez.",
            RequestValidator.Validate(new JoinRequest([Mp4(), Mp3()], "/v/o.mp4", new())));

    [Fact] public void Join_output_same_as_an_input() =>
        Assert.Equal("Çıktı dosyası kaynak dosyayla aynı olamaz.",
            RequestValidator.Validate(new JoinRequest([Mp4("/v/a.mp4"), Mp4("/v/b.mp4")], "/v/B.mp4", new())));

    [Fact] public void Join_valid() =>
        Assert.Null(RequestValidator.Validate(new JoinRequest([Mp4("/v/a.mp4"), Mp4("/v/b.mp4")], "/v/o.mp4", new(0, 3, 3))));

    [Fact] public void Extract_without_audio() =>
        Assert.Equal("Bu dosyada ses yok.",
            RequestValidator.Validate(new ExtractRequest(Mp4(audio: false), "/v/o.mp3", null, null)));

    [Fact] public void Extract_from_mp3_is_rejected() =>
        Assert.Equal("Ses çıkarmak için bir MP4 dosyası seçin.",
            RequestValidator.Validate(new ExtractRequest(Mp3(), "/v/o.mp3", null, null)));

    [Fact] public void Extract_checks_range() =>
        Assert.Equal("Başlangıç, bitişten önce olmalı.",
            RequestValidator.Validate(new ExtractRequest(Mp4(), "/v/o.mp3", S(5), S(2))));

    [Fact] public void Extract_valid_whole_file() =>
        Assert.Null(RequestValidator.Validate(new ExtractRequest(Mp4(), "/v/o.mp3", null, null)));
}
