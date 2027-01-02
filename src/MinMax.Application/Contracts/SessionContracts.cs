namespace MinMax.Application.Contracts;

/// <summary>A workout in a list. Every count and total leaves warmup sets out.</summary>
public sealed record SessionSummaryDto(
    Guid Id,
    Guid? RegimenDayId,
    string? RegimenDayName,
    Guid? RegimenId,
    string? RegimenName,
    Guid? CreatedByUserId,
    DateTimeOffset StartedAt,
    DateTimeOffset? CompletedAt,
    string Status,
    int SetCount,
    int CompletedSetCount,
    int SkippedSetCount = 0,
    decimal Volume = 0,
    int CardioSeconds = 0,
    decimal CardioMeters = 0);

public sealed record SessionDetailDto(
    Guid Id,
    Guid? RegimenDayId,
    string? RegimenDayName,
    Guid? RegimenId,
    string? RegimenName,
    Guid? CreatedByUserId,
    DateTimeOffset StartedAt,
    DateTimeOffset? CompletedAt,
    string Status,
    string? Notes,
    IReadOnlyList<SessionSetDto> Sets);

public sealed record SessionSetDto(
    Guid Id,
    Guid SessionId,
    Guid ExerciseId,
    string ExerciseName,
    Guid? RegimenExerciseId,
    int SetIndex,
    int? Reps,
    decimal? Weight,
    decimal? Rpe,
    decimal? Percent1Rm,
    bool Completed,
    bool Skipped,
    int? RestTakenSeconds,
    int? PrescribedRestSeconds,
    int? TargetReps,
    int? TargetRepsMin,
    int? TargetRepsMax,
    decimal? TargetWeight,
    decimal? TargetRpe,
    decimal? TargetPercent1Rm,
    DateTimeOffset LoggedAt,
    string? PrescriptionNotes = null,
    string ExerciseKind = ExerciseKinds.Strength,
    int? DurationSeconds = null,
    decimal? DistanceMeters = null,
    int? HeartRate = null,
    int? TargetDurationSeconds = null,
    decimal? TargetDistanceMeters = null,
    bool IsWarmup = false);

public sealed record StartSessionRequest(Guid RegimenDayId, string? Notes);

public sealed record UpdateSessionSetRequest(
    int? Reps,
    decimal? Weight,
    decimal? Rpe,
    decimal? Percent1Rm,
    bool Completed,
    bool Skipped,
    int? RestTakenSeconds,
    int? DurationSeconds = null,
    decimal? DistanceMeters = null,
    int? HeartRate = null);

public sealed record CompleteSessionRequest(string? Notes);

public sealed record ExerciseLastPerformanceDto(
    Guid ExerciseId,
    string ExerciseName,
    DateTimeOffset? LastLoggedAt,
    IReadOnlyList<SessionSetDto> LastSets);
