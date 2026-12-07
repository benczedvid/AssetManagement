using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManagement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAssetCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AssetModelId",
                table: "Assets",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Manufacturers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Manufacturers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AssetModels",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ManufacturerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssetType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssetModels", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssetModels_Manufacturers_ManufacturerId",
                        column: x => x.ManufacturerId,
                        principalTable: "Manufacturers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Assets_AssetModelId",
                table: "Assets",
                column: "AssetModelId");

            migrationBuilder.CreateIndex(
                name: "IX_AssetModels_AssetType_ManufacturerId",
                table: "AssetModels",
                columns: new[] { "AssetType", "ManufacturerId" });

            migrationBuilder.CreateIndex(
                name: "UX_AssetModels_ManufacturerId_Name",
                table: "AssetModels",
                columns: new[] { "ManufacturerId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Manufacturers_Name",
                table: "Manufacturers",
                column: "Name",
                unique: true);

            if (migrationBuilder.ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer")
            {
                FillCatalogFromExistingAssets(migrationBuilder);
            }

            migrationBuilder.AddForeignKey(
                name: "FK_Assets_AssetModels_AssetModelId",
                table: "Assets",
                column: "AssetModelId",
                principalTable: "AssetModels",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <summary>
        /// Builds the catalog from the manufacturer and model texts of the existing assets and links each asset to its model.
        /// </summary>
        /// <remarks>
        /// Names are trimmed, repeated whitespace is collapsed, and spellings that differ only in letter case are
        /// merged; the most frequent spelling wins. A model name that appears in several categories of the same
        /// manufacturer gets the most frequent category; assets of the other category stay without a model
        /// (AssetModelId is null) and have to be sorted out by hand. Other differences (for example "HP" and
        /// "Hewlett-Packard") are not merged: review them with Persistence/Scripts/asset-catalog-review.sql
        /// before running the migration.
        /// </remarks>
        private static void FillCatalogFromExistingAssets(MigrationBuilder migrationBuilder)
        {
            var manufacturer = Normalize("a.Manufacturer");
            var model = Normalize("a.Model");

            migrationBuilder.Sql($"""
                WITH Spellings AS (
                    SELECT {manufacturer} COLLATE Latin1_General_BIN2 AS Name, COUNT(*) AS Cnt
                    FROM Assets a
                    WHERE {manufacturer} <> N''
                    GROUP BY {manufacturer} COLLATE Latin1_General_BIN2
                ),
                Ranked AS (
                    SELECT Name, ROW_NUMBER() OVER (PARTITION BY UPPER(Name) ORDER BY Cnt DESC, Name) AS Rn
                    FROM Spellings
                )
                INSERT INTO Manufacturers (Id, Name, IsActive)
                SELECT NEWID(), Name, 1 FROM Ranked WHERE Rn = 1;
                """);

            migrationBuilder.Sql($"""
                WITH Spellings AS (
                    SELECT m.Id AS ManufacturerId, {model} COLLATE Latin1_General_BIN2 AS Name, a.AssetType, COUNT(*) AS Cnt
                    FROM Assets a
                    JOIN Manufacturers m ON UPPER(m.Name) = UPPER({manufacturer})
                    WHERE {model} <> N''
                    GROUP BY m.Id, {model} COLLATE Latin1_General_BIN2, a.AssetType
                ),
                Ranked AS (
                    SELECT ManufacturerId, Name, AssetType,
                           ROW_NUMBER() OVER (PARTITION BY ManufacturerId, UPPER(Name) ORDER BY Cnt DESC, Name) AS Rn
                    FROM Spellings
                )
                INSERT INTO AssetModels (Id, ManufacturerId, AssetType, Name, IsActive)
                SELECT NEWID(), ManufacturerId, AssetType, Name, 1 FROM Ranked WHERE Rn = 1;
                """);

            migrationBuilder.Sql($"""
                UPDATE a
                SET a.AssetModelId = am.Id, a.Manufacturer = m.Name, a.Model = am.Name
                FROM Assets a
                JOIN Manufacturers m ON UPPER(m.Name) = UPPER({manufacturer})
                JOIN AssetModels am ON am.ManufacturerId = m.Id
                    AND UPPER(am.Name) = UPPER({model})
                    AND am.AssetType = a.AssetType;
                """);
        }

        /// <summary>
        /// Trims the column, turns tabs into spaces and collapses repeated spaces into one.
        /// </summary>
        private static string Normalize(string column)
        {
            return $"LTRIM(RTRIM(REPLACE(REPLACE(REPLACE(REPLACE({column}, CHAR(9), N' '), N' ', NCHAR(17) + NCHAR(18)), NCHAR(18) + NCHAR(17), N''), NCHAR(17) + NCHAR(18), N' ')))";
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Assets_AssetModels_AssetModelId",
                table: "Assets");

            migrationBuilder.DropTable(
                name: "AssetModels");

            migrationBuilder.DropTable(
                name: "Manufacturers");

            migrationBuilder.DropIndex(
                name: "IX_Assets_AssetModelId",
                table: "Assets");

            migrationBuilder.DropColumn(
                name: "AssetModelId",
                table: "Assets");
        }
    }
}
