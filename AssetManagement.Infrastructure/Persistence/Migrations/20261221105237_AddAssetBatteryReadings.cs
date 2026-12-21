using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManagement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAssetBatteryReadings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AssetBatteryReadings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecordedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReceivedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LevelPercent = table.Column<int>(type: "int", nullable: true),
                    ChargingState = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PowerSource = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Health = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TemperatureCelsius = table.Column<decimal>(type: "decimal(4,1)", precision: 4, scale: 1, nullable: true),
                    VoltageMillivolts = table.Column<int>(type: "int", nullable: true),
                    HealthPercent = table.Column<int>(type: "int", nullable: true),
                    CycleCount = table.Column<int>(type: "int", nullable: true),
                    CycleCountSource = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    RatedCapacityMah = table.Column<int>(type: "int", nullable: true),
                    PresentCapacityMah = table.Column<int>(type: "int", nullable: true),
                    PresentChargeMah = table.Column<int>(type: "int", nullable: true),
                    TotalCumulativeChargeMah = table.Column<int>(type: "int", nullable: true),
                    DecommissionStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    BatterySerialNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    BatteryPartNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    BatteryManufactureDate = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    DeviceManufacturer = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DeviceModel = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AgentVersion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssetBatteryReadings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssetBatteryReadings_Assets_AssetId",
                        column: x => x.AssetId,
                        principalTable: "Assets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssetBatteryReadings_AssetId_RecordedAtUtc",
                table: "AssetBatteryReadings",
                columns: new[] { "AssetId", "RecordedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AssetBatteryReadings");
        }
    }
}
