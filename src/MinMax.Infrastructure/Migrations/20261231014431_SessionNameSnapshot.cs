using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MinMax.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SessionNameSnapshot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RegimenDayName",
                table: "sessions",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RegimenName",
                table: "sessions",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE sessions AS s
                SET "RegimenDayName" = d."Name", "RegimenName" = r."Name"
                FROM regimen_days AS d
                JOIN regimens AS r ON r."Id" = d."RegimenId"
                WHERE s."RegimenDayId" = d."Id";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RegimenDayName",
                table: "sessions");

            migrationBuilder.DropColumn(
                name: "RegimenName",
                table: "sessions");
        }
    }
}
