using MinMax.Application;

namespace MinMax.Tests;

public class PreferencesTests
{
    [Fact]
    public void Default_weight_unit_is_lb()
    {
        Assert.Equal("lb", Preferences.DefaultWeightUnit);
    }
}
