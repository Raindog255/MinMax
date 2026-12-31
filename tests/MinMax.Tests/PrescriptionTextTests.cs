using MinMax.Application;

namespace MinMax.Tests;

public sealed class PrescriptionTextTests
{
    [Theory]
    [InlineData("8", 8, null, null)]
    [InlineData("8-12", null, 8, 12)]
    [InlineData(" 12 – 8 ", null, 8, 12)]
    [InlineData("8 to 10", null, 8, 10)]
    [InlineData("8-8", 8, null, null)]
    [InlineData("8+", null, 8, null)]
    [InlineData("", null, null, null)]
    public void TryParseReps_reads_counts_and_ranges(string text, int? reps, int? min, int? max)
    {
        Assert.True(PrescriptionText.TryParseReps(text, out var result));
        Assert.Equal((reps, min, max), result);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("8-")]
    [InlineData("9999")]
    public void TryParseReps_rejects_nonsense(string text) =>
        Assert.False(PrescriptionText.TryParseReps(text, out _));

    [Theory]
    [InlineData(8, null, null)]
    [InlineData(null, 8, 12)]
    [InlineData(null, 8, null)]
    public void Reps_round_trips(int? reps, int? min, int? max)
    {
        Assert.True(PrescriptionText.TryParseReps(PrescriptionText.Reps(reps, min, max), out var result));
        Assert.Equal((reps, min, max), result);
    }

    [Theory]
    [InlineData("90", 90)]
    [InlineData("90s", 90)]
    [InlineData("1:30", 90)]
    [InlineData("2m", 120)]
    [InlineData("1.5 min", 90)]
    [InlineData("1,5 min", 90)]
    [InlineData("", null)]
    public void TryParseRest_reads_common_forms(string text, int? expected)
    {
        Assert.True(PrescriptionText.TryParseRest(text, out var seconds));
        Assert.Equal(expected, seconds);
    }

    [Theory]
    [InlineData("1:75")]
    [InlineData("99 min")]
    [InlineData("soon")]
    public void TryParseRest_rejects_nonsense(string text) =>
        Assert.False(PrescriptionText.TryParseRest(text, out _));

    [Fact]
    public void TryParseNumber_accepts_comma_and_enforces_limits()
    {
        Assert.True(PrescriptionText.TryParseNumber("72,5", 0, 100, out var value));
        Assert.Equal(72.5m, value);
        Assert.False(PrescriptionText.TryParseNumber("101", 0, 100, out _));
        Assert.False(PrescriptionText.TryParseNumber("-1", 0, 100, out _));
    }
}
