using MinMax.Infrastructure.Entities;

namespace MinMax.Infrastructure;

/// <summary>Stable seeded muscle taxonomy for heatmap + exercise mapping.</summary>
public static class MuscleGroupSeeds
{
    public static readonly DateTimeOffset SeededAt = new(2026, 12, 14, 0, 0, 0, TimeSpan.Zero);

    public static readonly Guid ChestId = Guid.Parse("a1000000-0000-4000-8000-000000000001");
    public static readonly Guid FrontDeltsId = Guid.Parse("a1000000-0000-4000-8000-000000000002");
    public static readonly Guid SideDeltsId = Guid.Parse("a1000000-0000-4000-8000-000000000003");
    public static readonly Guid RearDeltsId = Guid.Parse("a1000000-0000-4000-8000-000000000004");
    public static readonly Guid BicepsId = Guid.Parse("a1000000-0000-4000-8000-000000000005");
    public static readonly Guid TricepsId = Guid.Parse("a1000000-0000-4000-8000-000000000006");
    public static readonly Guid ForearmsId = Guid.Parse("a1000000-0000-4000-8000-000000000007");
    public static readonly Guid AbsId = Guid.Parse("a1000000-0000-4000-8000-000000000008");
    public static readonly Guid ObliquesId = Guid.Parse("a1000000-0000-4000-8000-000000000009");
    public static readonly Guid TrapsId = Guid.Parse("a1000000-0000-4000-8000-00000000000a");
    public static readonly Guid LatsId = Guid.Parse("a1000000-0000-4000-8000-00000000000b");
    public static readonly Guid UpperBackId = Guid.Parse("a1000000-0000-4000-8000-00000000000c");
    public static readonly Guid LowerBackId = Guid.Parse("a1000000-0000-4000-8000-00000000000d");
    public static readonly Guid GlutesId = Guid.Parse("a1000000-0000-4000-8000-00000000000e");
    public static readonly Guid QuadsId = Guid.Parse("a1000000-0000-4000-8000-00000000000f");
    public static readonly Guid HamstringsId = Guid.Parse("a1000000-0000-4000-8000-000000000010");
    public static readonly Guid CalvesId = Guid.Parse("a1000000-0000-4000-8000-000000000011");
    public static readonly Guid HipFlexorsId = Guid.Parse("a1000000-0000-4000-8000-000000000012");

    public static IReadOnlyList<MuscleGroup> All { get; } =
    [
        Row(ChestId, "chest", "Chest", "front", 10, "Chest"),
        Row(FrontDeltsId, "front-delts", "Front delts", "front", 20, "Shoulders"),
        Row(SideDeltsId, "side-delts", "Side delts", "both", 30, "Shoulders"),
        Row(RearDeltsId, "rear-delts", "Rear delts", "back", 40, "Shoulders"),
        Row(BicepsId, "biceps", "Biceps", "front", 50, "Arms"),
        Row(TricepsId, "triceps", "Triceps", "back", 60, "Arms"),
        Row(ForearmsId, "forearms", "Forearms", "both", 70, "Arms"),
        Row(AbsId, "abs", "Abs", "front", 80, "Core"),
        Row(ObliquesId, "obliques", "Obliques", "front", 90, "Core"),
        Row(TrapsId, "traps", "Traps", "back", 100, "Back"),
        Row(LatsId, "lats", "Lats", "back", 110, "Back"),
        Row(UpperBackId, "upper-back", "Upper back", "back", 120, "Back"),
        Row(LowerBackId, "lower-back", "Lower back", "back", 130, "Back"),
        Row(GlutesId, "glutes", "Glutes", "back", 140, "Legs"),
        Row(QuadsId, "quads", "Quads", "front", 150, "Legs"),
        Row(HamstringsId, "hamstrings", "Hamstrings", "back", 160, "Legs"),
        Row(CalvesId, "calves", "Calves", "both", 170, "Legs"),
        Row(HipFlexorsId, "hip-flexors", "Hip flexors", "front", 180, "Legs")
    ];

    private static MuscleGroup Row(
        Guid id,
        string slug,
        string name,
        string bodyView,
        int sortOrder,
        string coarseBucket) =>
        new()
        {
            Id = id,
            Slug = slug,
            Name = name,
            BodyView = bodyView,
            SortOrder = sortOrder,
            CoarseBucket = coarseBucket,
            CreatedAt = SeededAt
        };
}
