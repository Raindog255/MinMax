namespace MinMax.Application.Contracts;

public sealed record RegimenSummaryDto(
    Guid Id,
    string Name,
    string? Description,
    bool IsActive,
    int DayCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record RegimenDetailDto(
    Guid Id,
    string Name,
    string? Description,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<RegimenDayDto> Days);

public sealed record RegimenDayDto(
    Guid Id,
    Guid RegimenId,
    int SortOrder,
    string Name,
    string? Notes,
    IReadOnlyList<RegimenExerciseDto> Exercises);

public sealed record RegimenExerciseDto(
    Guid Id,
    Guid RegimenDayId,
    Guid ExerciseId,
    string ExerciseName,
    int SortOrder,
    int TargetSets,
    int? TargetReps,
    int? TargetRepsMin,
    int? TargetRepsMax,
    decimal? TargetWeight,
    decimal? TargetRpe,
    decimal? TargetPercent1Rm,
    int? RestSeconds,
    string? Notes,
    string ExerciseKind = ExerciseKinds.Strength,
    int? TargetDurationSeconds = null,
    decimal? TargetDistanceMeters = null,
    bool IsWarmup = false);

public sealed record CreateRegimenRequest(
    string Name,
    string? Description,
    bool IsActive = true);

public sealed record UpdateRegimenRequest(
    string Name,
    string? Description,
    bool IsActive);

public sealed record CreateRegimenDayRequest(
    string Name,
    string? Notes);

public sealed record UpdateRegimenDayRequest(
    string Name,
    string? Notes);

public sealed record ReorderDaysRequest(IReadOnlyList<Guid> DayIds);

/// <param name="IsWarmup">Puts it in the day's warmup. Weight, RPE, %1RM, distance and rest are dropped there.</param>
public sealed record CreateRegimenExerciseRequest(
    Guid ExerciseId,
    int TargetSets,
    int? TargetReps,
    int? TargetRepsMin,
    int? TargetRepsMax,
    decimal? TargetWeight,
    decimal? TargetRpe,
    decimal? TargetPercent1Rm,
    int? RestSeconds,
    string? Notes,
    int? TargetDurationSeconds = null,
    decimal? TargetDistanceMeters = null,
    bool IsWarmup = false);

public sealed record UpdateRegimenExerciseRequest(
    Guid ExerciseId,
    int TargetSets,
    int? TargetReps,
    int? TargetRepsMin,
    int? TargetRepsMax,
    decimal? TargetWeight,
    decimal? TargetRpe,
    decimal? TargetPercent1Rm,
    int? RestSeconds,
    string? Notes,
    int? TargetDurationSeconds = null,
    decimal? TargetDistanceMeters = null);

public sealed record ReorderExercisesRequest(IReadOnlyList<Guid> ExerciseIds);
