using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EMall.Data.Migrations
{
    /// <inheritdoc />
    public partial class PopulateProductStockQuantities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Random quantity between 50 and 100 inclusive.
            migrationBuilder.Sql(
                "UPDATE Products SET StockQuantity = 50 + (ABS(CONVERT(bigint, CHECKSUM(NEWID()))) % 51);"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Preserve inventory values rather than overwrite them during rollback.
        }
    }
}
