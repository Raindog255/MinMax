namespace MinMax.Application.Contracts;

public sealed record ProgressDto(
    IReadOnlyList<SessionVolumePointDto> SessionVolume,
    IReadOnlyList<ExerciseTrendPointDto> ExerciseTrend,
    IReadOnlyList<ProgressExerciseOptionDto> Exercises,
    Guid? SelectedExerciseId,
    DateTimeOffset? From,
    DateTimeOffset? To);

public sealed record SessionVolumePointDto(
    Guid SessionId,
    DateTimeOffset Date,
    string Label,
    decimal Volume,
    int CompletedSets,
    int CardioSeconds = 0);

public sealed record ExerciseTrendPointDto(
    Guid SessionId,
    DateTimeOffset Date,
    decimal? MaxWeight,
    decimal? AvgWeight,
    int TotalReps,
    int CompletedSets,
    decimal Volume,
    int? LongestSeconds = null,
    int TotalSeconds = 0,
    decimal DistanceMeters = 0,
    int SecondsWithDistance = 0,
    int? AvgHeartRate = null);

public sealed record ProgressExerciseOptionDto(
    Guid Id,
    string Name,
    string? MuscleGroup,
    string Kind = ExerciseKinds.Strength);

public sealed record MuscleHeatDto(
    DateTimeOffset AsOf,
    double HalfLifeHours,
    double LookbackDays,
    IReadOnlyList<MuscleHeatRegionDto> Regions);

public sealed record MuscleHeatRegionDto(
    Guid MuscleGroupId,
    string Slug,
    string Name,
    string BodyView,
    double Heat,
    double Intensity,
    IReadOnlyList<MuscleHeatContributorDto> RecentContributors);

public sealed record MuscleHeatContributorDto(
    Guid ExerciseId,
    string ExerciseName,
    double Contribution,
    DateTimeOffset LastLoggedAt);
