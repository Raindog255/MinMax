using Microsoft.EntityFrameworkCore;
using MinMax.Application;
using MinMax.Application.Contracts;
using MinMax.Infrastructure.Entities;

namespace MinMax.Infrastructure;

public sealed class WorkoutDbContext : DbContext
{
    public WorkoutDbContext(DbContextOptions<WorkoutDbContext> options)
        : base(options)
    {
    }

    public DbSet<Exercise> Exercises => Set<Exercise>();

    public DbSet<MuscleGroup> MuscleGroups => Set<MuscleGroup>();

    public DbSet<ExerciseMuscle> ExerciseMuscles => Set<ExerciseMuscle>();

    public DbSet<Regimen> Regimens => Set<Regimen>();

    public DbSet<RegimenDay> RegimenDays => Set<RegimenDay>();

    public DbSet<RegimenExercise> RegimenExercises => Set<RegimenExercise>();

    public DbSet<Session> Sessions => Set<Session>();

    public DbSet<SessionSet> SessionSets => Set<SessionSet>();

    public DbSet<AppSetting> AppSettings => Set<AppSetting>();

    public DbSet<User> Users => Set<User>();

    public DbSet<Invite> Invites => Set<Invite>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Exercise>(exercise =>
        {
            exercise.ToTable("exercises");
            exercise.HasKey(item => item.Id);
            exercise.Property(item => item.Name).HasMaxLength(200).IsRequired();
            exercise.Property(item => item.Kind).HasMaxLength(16).IsRequired().HasDefaultValue(ExerciseKinds.Strength);
            exercise.Property(item => item.Notes).HasMaxLength(2000);
            // Legacy coarse label for charts/filters; heatmap scoring uses exercise_muscles.
            exercise.Property(item => item.MuscleGroup).HasMaxLength(100);
            exercise.HasIndex(item => item.Name);
        });

        modelBuilder.Entity<MuscleGroup>(muscle =>
        {
            muscle.ToTable("muscle_groups");
            muscle.HasKey(item => item.Id);
            muscle.Property(item => item.Slug).HasMaxLength(64).IsRequired();
            muscle.Property(item => item.Name).HasMaxLength(100).IsRequired();
            muscle.Property(item => item.BodyView).HasMaxLength(16).IsRequired();
            muscle.Property(item => item.CoarseBucket).HasMaxLength(32);
            muscle.HasIndex(item => item.Slug).IsUnique();
            muscle.HasIndex(item => item.SortOrder);
            muscle.HasData(MuscleGroupSeeds.All);
        });

        modelBuilder.Entity<ExerciseMuscle>(link =>
        {
            link.ToTable("exercise_muscles");
            link.HasKey(item => item.Id);
            link.Property(item => item.Role).HasMaxLength(16).IsRequired();
            link.Property(item => item.Activation).HasPrecision(4, 3);
            link.HasIndex(item => new { item.ExerciseId, item.MuscleGroupId }).IsUnique();
            link.HasOne(item => item.Exercise)
                .WithMany(exercise => exercise.ExerciseMuscles)
                .HasForeignKey(item => item.ExerciseId)
                .OnDelete(DeleteBehavior.Cascade);
            link.HasOne(item => item.MuscleGroup)
                .WithMany(group => group.ExerciseMuscles)
                .HasForeignKey(item => item.MuscleGroupId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Regimen>(regimen =>
        {
            regimen.ToTable("regimens");
            regimen.HasKey(item => item.Id);
            regimen.Property(item => item.Name).HasMaxLength(200).IsRequired();
            regimen.Property(item => item.Description).HasMaxLength(2000);
            regimen.HasMany(item => item.Days)
                .WithOne(day => day.Regimen)
                .HasForeignKey(day => day.RegimenId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RegimenDay>(day =>
        {
            day.ToTable("regimen_days");
            day.HasKey(item => item.Id);
            day.Property(item => item.Name).HasMaxLength(200).IsRequired();
            day.Property(item => item.Notes).HasMaxLength(2000);
            day.HasIndex(item => new { item.RegimenId, item.SortOrder });
            day.HasMany(item => item.Exercises)
                .WithOne(exercise => exercise.RegimenDay)
                .HasForeignKey(exercise => exercise.RegimenDayId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RegimenExercise>(prescription =>
        {
            prescription.ToTable("regimen_exercises");
            prescription.HasKey(item => item.Id);
            prescription.Property(item => item.IsWarmup).HasDefaultValue(false);
            prescription.Property(item => item.TargetWeight).HasPrecision(8, 2);
            prescription.Property(item => item.TargetRpe).HasPrecision(4, 1);
            prescription.Property(item => item.TargetPercent1Rm).HasPrecision(5, 2);
            prescription.Property(item => item.TargetDistanceMeters).HasPrecision(10, 2);
            prescription.Property(item => item.Notes).HasMaxLength(2000);
            prescription.HasIndex(item => new { item.RegimenDayId, item.SortOrder });
            prescription.HasOne(item => item.Exercise)
                .WithMany(exercise => exercise.RegimenExercises)
                .HasForeignKey(item => item.ExerciseId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Session>(session =>
        {
            session.ToTable("sessions");
            session.HasKey(item => item.Id);
            session.Property(item => item.Status).HasMaxLength(32).IsRequired();
            session.Property(item => item.Notes).HasMaxLength(2000);
            session.Property(item => item.RegimenDayName).HasMaxLength(200);
            session.Property(item => item.RegimenName).HasMaxLength(200);
            session.HasOne(item => item.RegimenDay)
                .WithMany(day => day.Sessions)
                .HasForeignKey(item => item.RegimenDayId)
                .OnDelete(DeleteBehavior.SetNull);
            session.HasOne(item => item.CreatedByUser)
                .WithMany()
                .HasForeignKey(item => item.CreatedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
            session.HasIndex(item => new { item.CreatedByUserId, item.Status });
            session.HasMany(item => item.Sets)
                .WithOne(set => set.Session)
                .HasForeignKey(set => set.SessionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SessionSet>(set =>
        {
            set.ToTable("session_sets");
            set.HasKey(item => item.Id);
            set.Property(item => item.IsWarmup).HasDefaultValue(false);
            set.Property(item => item.Weight).HasPrecision(8, 2);
            set.Property(item => item.Rpe).HasPrecision(4, 1);
            set.Property(item => item.Percent1Rm).HasPrecision(5, 2);
            set.Property(item => item.DistanceMeters).HasPrecision(10, 2);
            set.HasIndex(item => new { item.SessionId, item.ExerciseId, item.SetIndex });
            set.HasOne(item => item.Exercise)
                .WithMany(exercise => exercise.SessionSets)
                .HasForeignKey(item => item.ExerciseId)
                .OnDelete(DeleteBehavior.Restrict);
            set.HasOne(item => item.RegimenExercise)
                .WithMany(prescription => prescription.SessionSets)
                .HasForeignKey(item => item.RegimenExerciseId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<AppSetting>(setting =>
        {
            setting.ToTable("app_settings");
            setting.HasKey(item => item.Key);
            setting.Property(item => item.Key).HasMaxLength(100);
            setting.Property(item => item.Value).HasMaxLength(200).IsRequired();
            setting.HasData(
                new AppSetting
                {
                    Key = "weight_unit",
                    Value = Preferences.DefaultWeightUnit
                },
                new AppSetting
                {
                    Key = Preferences.SettingDistanceUnit,
                    Value = Preferences.DefaultDistanceUnit
                },
                new AppSetting
                {
                    Key = "rest_end_cue",
                    Value = "both"
                },
                new AppSetting
                {
                    Key = "flat_blank_mode",
                    Value = "true"
                });
        });

        modelBuilder.Entity<User>(user =>
        {
            user.ToTable("users");
            user.HasKey(item => item.Id);
            user.Property(item => item.DisplayName).HasMaxLength(120).IsRequired();
            user.Property(item => item.AccessTokenHash).HasMaxLength(64).IsRequired();
            user.HasIndex(item => item.AccessTokenHash).IsUnique();
            user.HasIndex(item => item.DisplayName);
        });

        modelBuilder.Entity<Invite>(invite =>
        {
            invite.ToTable("invites");
            invite.HasKey(item => item.Id);
            invite.Property(item => item.Code).HasMaxLength(64).IsRequired();
            invite.Property(item => item.Note).HasMaxLength(500);
            invite.HasIndex(item => item.Code).IsUnique();
            invite.HasOne(item => item.CreatedByUser)
                .WithMany(user => user.CreatedInvites)
                .HasForeignKey(item => item.CreatedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
            invite.HasOne(item => item.RedeemedByUser)
                .WithMany(user => user.RedeemedInvites)
                .HasForeignKey(item => item.RedeemedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
