using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MinMax.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class TimedAndCardioExercises : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "DistanceMeters",
                table: "session_sets",
                type: "numeric(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DurationSeconds",
                table: "session_sets",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "HeartRate",
                table: "session_sets",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TargetDistanceMeters",
                table: "regimen_exercises",
                type: "numeric(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TargetDurationSeconds",
                table: "regimen_exercises",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Kind",
                table: "exercises",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "strength");

            migrationBuilder.InsertData(
                table: "app_settings",
                columns: new[] { "Key", "Value" },
                values: new object[] { "distance_unit", "mi" });

            // Exercises whose own notes ask for time, and ones that can't be anything but cardio. Everything else stays
            // weight and reps, and the type can be changed in the exercise editor.
            migrationBuilder.Sql(
                """
                UPDATE exercises SET "Kind" = 'timed' WHERE "Notes" ILIKE 'log as duration%';
                UPDATE exercises SET "Kind" = 'cardio'
                WHERE lower("Name") IN ('exercise bike', 'stationary bike', 'treadmill', 'rowing machine', 'elliptical');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "app_settings",
                keyColumn: "Key",
                keyValue: "distance_unit");

            migrationBuilder.DropColumn(
                name: "DistanceMeters",
                table: "session_sets");

            migrationBuilder.DropColumn(
                name: "DurationSeconds",
                table: "session_sets");

            migrationBuilder.DropColumn(
                name: "HeartRate",
                table: "session_sets");

            migrationBuilder.DropColumn(
                name: "TargetDistanceMeters",
                table: "regimen_exercises");

            migrationBuilder.DropColumn(
                name: "TargetDurationSeconds",
                table: "regimen_exercises");

            migrationBuilder.DropColumn(
                name: "Kind",
                table: "exercises");
        }
    }
}
