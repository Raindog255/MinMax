namespace MinMax.Infrastructure.Entities;

public sealed class RegimenDay
{
    public Guid Id { get; set; }

    public Guid RegimenId { get; set; }

    public Regimen Regimen { get; set; } = null!;

    public int SortOrder { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Notes { get; set; }

    public ICollection<RegimenExercise> Exercises { get; set; } = new List<RegimenExercise>();

    public ICollection<Session> Sessions { get; set; } = new List<Session>();
}
