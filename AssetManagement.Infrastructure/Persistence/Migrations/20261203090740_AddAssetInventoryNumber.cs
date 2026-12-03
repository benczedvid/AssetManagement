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

            migrationBuilder.AddColumn<int>(
                name: "InventoryNumber",
                table: "Assets",
                type: "int",
                nullable: true);

            // SQL Server compiles a batch before it runs it, so a statement that uses the column
            // added above fails with "Invalid column name" when it runs in the same batch.
            // Everything that references the column is therefore executed as a separate batch through EXEC.
            // Existing assets are numbered in creation order (oldest = 1), then the sequence continues
            // after the highest assigned number, and finally the column becomes NOT NULL with the sequence default.
            migrationBuilder.Sql(
                """
                EXEC(N'
                    WITH NumberedAssets AS
                    (
                        SELECT InventoryNumber,
                            ROW_NUMBER() OVER (ORDER BY CreatedAtUtc, Id) AS RowNumber
                        FROM dbo.Assets
                    )
                    UPDATE NumberedAssets SET InventoryNumber = RowNumber;

                    DECLARE @NextInventoryNumber int = (SELECT ISNULL(MAX(InventoryNumber), 0) + 1 FROM dbo.Assets);
                    DECLARE @RestartSql nvarchar(200) =
                        N''ALTER SEQUENCE dbo.AssetInventoryNumbers RESTART WITH '' + CAST(@NextInventoryNumber AS nvarchar(20)) + N'';'';
                    EXEC(@RestartSql);

                    ALTER TABLE dbo.Assets ALTER COLUMN InventoryNumber int NOT NULL;
                    ALTER TABLE dbo.Assets ADD CONSTRAINT DF_Assets_InventoryNumber DEFAULT (NEXT VALUE FOR dbo.AssetInventoryNumbers) FOR InventoryNumber;
                    CREATE UNIQUE INDEX UX_Assets_InventoryNumber ON dbo.Assets (InventoryNumber);
                ');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Assets_InventoryNumber",
                table: "Assets");

            // The default constraint must be removed before the column can be dropped.
            migrationBuilder.Sql("ALTER TABLE dbo.Assets DROP CONSTRAINT DF_Assets_InventoryNumber;");

            migrationBuilder.DropColumn(
                name: "InventoryNumber",
                table: "Assets");

            migrationBuilder.DropSequence(
                name: "AssetInventoryNumbers",
                schema: "dbo");
        }
    }
}
