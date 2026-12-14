using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace MinMax.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SessionSetLoggingFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_session_sets_SessionId_SetIndex",
                table: "session_sets");

            migrationBuilder.AddColumn<decimal>(
                name: "Percent1Rm",
                table: "session_sets",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Rpe",
                table: "session_sets",
                type: "numeric(4,1)",
                precision: 4,
                scale: 1,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Skipped",
                table: "session_sets",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.InsertData(
                table: "app_settings",
                columns: new[] { "Key", "Value" },
                values: new object[,]
                {
                    { "flat_blank_mode", "true" },
                    { "rest_end_cue", "both" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_session_sets_SessionId_ExerciseId_SetIndex",
                table: "session_sets",
                columns: new[] { "SessionId", "ExerciseId", "SetIndex" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_session_sets_SessionId_ExerciseId_SetIndex",
                table: "session_sets");

            migrationBuilder.DeleteData(
                table: "app_settings",
                keyColumn: "Key",
                keyValue: "flat_blank_mode");

            migrationBuilder.DeleteData(
                table: "app_settings",
                keyColumn: "Key",
                keyValue: "rest_end_cue");

            migrationBuilder.DropColumn(
                name: "Percent1Rm",
                table: "session_sets");

            migrationBuilder.DropColumn(
                name: "Rpe",
                table: "session_sets");

            migrationBuilder.DropColumn(
                name: "Skipped",
                table: "session_sets");

            migrationBuilder.CreateIndex(
                name: "IX_session_sets_SessionId_SetIndex",
                table: "session_sets",
                columns: new[] { "SessionId", "SetIndex" });
        }
    }
}
