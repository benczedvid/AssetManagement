using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManagement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAssetMdmDevices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AssetMdmDevices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Provider = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    DeviceId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    DeviceName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    OperatingSystem = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    LinkedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastRingRequestedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastRingRequestedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LastRingRequestedByUserName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    LastRingOutcome = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    LastRingMessage = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssetMdmDevices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssetMdmDevices_Assets_AssetId",
                        column: x => x.AssetId,
                        principalTable: "Assets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssetMdmDevices_AssetId_Provider",
                table: "AssetMdmDevices",
                columns: new[] { "AssetId", "Provider" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AssetMdmDevices");
        }
    }
}
