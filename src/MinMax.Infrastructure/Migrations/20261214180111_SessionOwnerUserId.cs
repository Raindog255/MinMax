using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MinMax.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SessionOwnerUserId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CreatedByUserId",
                table: "sessions",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_sessions_CreatedByUserId_Status",
                table: "sessions",
                columns: new[] { "CreatedByUserId", "Status" });

            migrationBuilder.AddForeignKey(
                name: "FK_sessions_users_CreatedByUserId",
                table: "sessions",
                column: "CreatedByUserId",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_sessions_users_CreatedByUserId",
                table: "sessions");

            migrationBuilder.DropIndex(
                name: "IX_sessions_CreatedByUserId_Status",
                table: "sessions");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                table: "sessions");
        }
    }
}
