using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DeathStar.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEntraUserSyncState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EntraUserSyncStates",
                columns: table => new
                {
                    Scope = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    DeltaLink = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    LastFullSynchronizationAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastSynchronizationAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EntraUserSyncStates", x => x.Scope);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EntraUserSyncStates");
        }
    }
}
