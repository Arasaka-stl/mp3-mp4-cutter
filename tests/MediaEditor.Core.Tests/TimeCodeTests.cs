using MediaEditor.Core;

namespace MediaEditor.Core.Tests;

public class TimeCodeTests
{
    [Theory]
    [InlineData("00:01:30.000", 90_000)]
    [InlineData("1:30", 90_000)]
    [InlineData("90", 90_000)]
    [InlineData("12.5", 12_500)]
    [InlineData("12,5", 12_500)]
    [InlineData("01:02:03.250", 3_723_250)]
    public void TryParse_accepts_common_forms(string text, int ms)
    {
        Assert.True(TimeCode.TryParse(text, out var v));
        Assert.Equal(TimeSpan.FromMilliseconds(ms), v);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("-5")]
    [InlineData("1:75")]
    [InlineData("1:2:3:4")]
    public void TryParse_rejects_bad_input(string text) => Assert.False(TimeCode.TryParse(text, out _));

    [Fact]
    public void Format_is_hh_mm_ss_fff() =>
        Assert.Equal("00:01:30.500", TimeCode.Format(TimeSpan.FromMilliseconds(90_500)));
}
