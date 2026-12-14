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
    int CompletedSets);

public sealed record ExerciseTrendPointDto(
    Guid SessionId,
    DateTimeOffset Date,
    decimal? MaxWeight,
    decimal? AvgWeight,
    int TotalReps,
    int CompletedSets,
    decimal Volume);

public sealed record ProgressExerciseOptionDto(
    Guid Id,
    string Name,
    string? MuscleGroup);
