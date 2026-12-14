using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MinMax.Infrastructure;

public sealed class WorkoutDbContextFactory : IDesignTimeDbContextFactory<WorkoutDbContext>
{
    public WorkoutDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("MINMAX_CONNECTION")
            ?? "Host=localhost;Port=5433;Database=workout;Username=mote;Password=mote";

        var options = new DbContextOptionsBuilder<WorkoutDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new WorkoutDbContext(options);
    }
}
