using MinMax.Infrastructure;

namespace MinMax.Tests;

public sealed class MuscleGroupSeedsTests
{
    [Fact]
    public void Seed_list_has_unique_slugs_and_stable_ids()
    {
        var all = MuscleGroupSeeds.All;

        Assert.Equal(18, all.Count);
        Assert.Equal(all.Count, all.Select(item => item.Slug).Distinct().Count());
        Assert.Equal(all.Count, all.Select(item => item.Id).Distinct().Count());
        Assert.Contains(all, item => item.Slug == "chest" && item.BodyView == "front");
        Assert.Contains(all, item => item.Slug == "lats" && item.CoarseBucket == "Back");
        Assert.Contains(all, item => item.Slug == "hip-flexors");
    }
}
