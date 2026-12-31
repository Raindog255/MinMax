using MinMax.Application;

namespace MinMax.Tests;

public sealed class RegimenNamingTests
{
    [Theory]
    [InlineData("Push A", "Push B")]
    [InlineData("Day 1", "Day 2")]
    [InlineData("Legs", "Legs 2")]
    [InlineData("LEGS", "LEGS 2")]
    public void CopyName_continues_the_series(string name, string expected) =>
        Assert.Equal(expected, RegimenNaming.CopyName(name, [name]));

    [Fact]
    public void CopyName_skips_names_already_used()
    {
        Assert.Equal("Push C", RegimenNaming.CopyName("Push A", ["Push A", "push b"]));
        Assert.Equal("Legs 3", RegimenNaming.CopyName("Legs", ["Legs", "Legs 2"]));
    }

    [Fact]
    public void CopyName_falls_back_to_numbers_after_the_last_letter() =>
        Assert.Equal("Push Y 2", RegimenNaming.CopyName("Push Y", ["Push Y", "Push Z"]));
}
