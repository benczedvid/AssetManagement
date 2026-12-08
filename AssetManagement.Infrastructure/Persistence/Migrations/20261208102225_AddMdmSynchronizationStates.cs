using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManagement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMdmSynchronizationStates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MdmSynchronizationStates",
                columns: table => new
                {
                    Provider = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    LastRunAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastRunSucceeded = table.Column<bool>(type: "bit", nullable: true),
                    LastRunStartedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    LastErrorMessage = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    LastSuccessfulRunAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeviceCount = table.Column<int>(type: "int", nullable: false),
                    LinkedAssetCount = table.Column<int>(type: "int", nullable: false),
                    UnlinkedAssetCount = table.Column<int>(type: "int", nullable: false),
                    UpdatedAssetCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MdmSynchronizationStates", x => x.Provider);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MdmSynchronizationStates");
        }
    }
}
