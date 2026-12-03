using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DeathStar.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAssetInventoryNumber : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "dbo");

            migrationBuilder.CreateSequence<int>(
                name: "AssetInventoryNumbers",
                schema: "dbo");

            // Existing assets are numbered retroactively in creation order (oldest = 1),
            // then the sequence continues from the next free number.
            migrationBuilder.AddColumn<int>(
                name: "InventoryNumber",
                table: "Assets",
                type: "int",
                nullable: true);

            migrationBuilder.Sql(
                """
                WITH NumberedAssets AS
                (
                    SELECT InventoryNumber,
                           ROW_NUMBER() OVER (ORDER BY CreatedAtUtc, Id) AS RowNumber
                    FROM dbo.Assets
                )
                UPDATE NumberedAssets
                SET InventoryNumber = RowNumber;
                """);

            migrationBuilder.Sql(
                """
                DECLARE @NextInventoryNumber int = (SELECT ISNULL(MAX(InventoryNumber), 0) + 1 FROM dbo.Assets);
                DECLARE @RestartSequenceSql nvarchar(200) =
                    N'ALTER SEQUENCE dbo.AssetInventoryNumbers RESTART WITH ' + CAST(@NextInventoryNumber AS nvarchar(20)) + N';';
                EXEC sp_executesql @RestartSequenceSql;
                """);

            migrationBuilder.AlterColumn<int>(
                name: "InventoryNumber",
                table: "Assets",
                type: "int",
                nullable: false,
                defaultValueSql: "NEXT VALUE FOR dbo.AssetInventoryNumbers",
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "UX_Assets_InventoryNumber",
                table: "Assets",
                column: "InventoryNumber",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Assets_InventoryNumber",
                table: "Assets");

            migrationBuilder.DropColumn(
                name: "InventoryNumber",
                table: "Assets");

            migrationBuilder.DropSequence(
                name: "AssetInventoryNumbers",
                schema: "dbo");
        }
    }
}
