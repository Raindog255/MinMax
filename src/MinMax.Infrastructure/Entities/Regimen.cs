namespace MinMax.Infrastructure.Entities;

public sealed class Regimen
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<RegimenDay> Days { get; set; } = new List<RegimenDay>();
}
