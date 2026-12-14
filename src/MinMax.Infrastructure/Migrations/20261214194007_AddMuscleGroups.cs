using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace MinMax.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMuscleGroups : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "muscle_groups",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    BodyView = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    CoarseBucket = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_muscle_groups", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "exercise_muscles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ExerciseId = table.Column<Guid>(type: "uuid", nullable: false),
                    MuscleGroupId = table.Column<Guid>(type: "uuid", nullable: false),
                    Role = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Activation = table.Column<decimal>(type: "numeric(4,3)", precision: 4, scale: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_exercise_muscles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_exercise_muscles_exercises_ExerciseId",
                        column: x => x.ExerciseId,
                        principalTable: "exercises",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_exercise_muscles_muscle_groups_MuscleGroupId",
                        column: x => x.MuscleGroupId,
                        principalTable: "muscle_groups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "muscle_groups",
                columns: new[] { "Id", "BodyView", "CoarseBucket", "CreatedAt", "Name", "Slug", "SortOrder" },
                values: new object[,]
                {
                    { new Guid("a1000000-0000-4000-8000-000000000001"), "front", "Chest", new DateTimeOffset(new DateTime(2026, 12, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Chest", "chest", 10 },
                    { new Guid("a1000000-0000-4000-8000-000000000002"), "front", "Shoulders", new DateTimeOffset(new DateTime(2026, 12, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Front delts", "front-delts", 20 },
                    { new Guid("a1000000-0000-4000-8000-000000000003"), "both", "Shoulders", new DateTimeOffset(new DateTime(2026, 12, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Side delts", "side-delts", 30 },
                    { new Guid("a1000000-0000-4000-8000-000000000004"), "back", "Shoulders", new DateTimeOffset(new DateTime(2026, 12, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Rear delts", "rear-delts", 40 },
                    { new Guid("a1000000-0000-4000-8000-000000000005"), "front", "Arms", new DateTimeOffset(new DateTime(2026, 12, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Biceps", "biceps", 50 },
                    { new Guid("a1000000-0000-4000-8000-000000000006"), "back", "Arms", new DateTimeOffset(new DateTime(2026, 12, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Triceps", "triceps", 60 },
                    { new Guid("a1000000-0000-4000-8000-000000000007"), "both", "Arms", new DateTimeOffset(new DateTime(2026, 12, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Forearms", "forearms", 70 },
                    { new Guid("a1000000-0000-4000-8000-000000000008"), "front", "Core", new DateTimeOffset(new DateTime(2026, 12, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Abs", "abs", 80 },
                    { new Guid("a1000000-0000-4000-8000-000000000009"), "front", "Core", new DateTimeOffset(new DateTime(2026, 12, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Obliques", "obliques", 90 },
                    { new Guid("a1000000-0000-4000-8000-00000000000a"), "back", "Back", new DateTimeOffset(new DateTime(2026, 12, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Traps", "traps", 100 },
                    { new Guid("a1000000-0000-4000-8000-00000000000b"), "back", "Back", new DateTimeOffset(new DateTime(2026, 12, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Lats", "lats", 110 },
                    { new Guid("a1000000-0000-4000-8000-00000000000c"), "back", "Back", new DateTimeOffset(new DateTime(2026, 12, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Upper back", "upper-back", 120 },
                    { new Guid("a1000000-0000-4000-8000-00000000000d"), "back", "Back", new DateTimeOffset(new DateTime(2026, 12, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Lower back", "lower-back", 130 },
                    { new Guid("a1000000-0000-4000-8000-00000000000e"), "back", "Legs", new DateTimeOffset(new DateTime(2026, 12, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Glutes", "glutes", 140 },
                    { new Guid("a1000000-0000-4000-8000-00000000000f"), "front", "Legs", new DateTimeOffset(new DateTime(2026, 12, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Quads", "quads", 150 },
                    { new Guid("a1000000-0000-4000-8000-000000000010"), "back", "Legs", new DateTimeOffset(new DateTime(2026, 12, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Hamstrings", "hamstrings", 160 },
                    { new Guid("a1000000-0000-4000-8000-000000000011"), "both", "Legs", new DateTimeOffset(new DateTime(2026, 12, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Calves", "calves", 170 },
                    { new Guid("a1000000-0000-4000-8000-000000000012"), "front", "Legs", new DateTimeOffset(new DateTime(2026, 12, 14, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Hip flexors", "hip-flexors", 180 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_exercise_muscles_ExerciseId_MuscleGroupId",
                table: "exercise_muscles",
                columns: new[] { "ExerciseId", "MuscleGroupId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_exercise_muscles_MuscleGroupId",
                table: "exercise_muscles",
                column: "MuscleGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_muscle_groups_Slug",
                table: "muscle_groups",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_muscle_groups_SortOrder",
                table: "muscle_groups",
                column: "SortOrder");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "exercise_muscles");

            migrationBuilder.DropTable(
                name: "muscle_groups");
        }
    }
}
