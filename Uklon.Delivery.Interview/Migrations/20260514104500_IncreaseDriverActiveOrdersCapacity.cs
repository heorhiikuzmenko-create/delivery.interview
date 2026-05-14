using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Uklon.Delivery.Interview.Migrations
{
    /// <inheritdoc />
    public partial class IncreaseDriverActiveOrdersCapacity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "HasOrder",
                table: "Drivers",
                newName: "ActiveOrdersCount");

            migrationBuilder.Sql("""
                ALTER TABLE "Drivers"
                ALTER COLUMN "ActiveOrdersCount" TYPE integer
                USING CASE WHEN "ActiveOrdersCount" THEN 1 ELSE 0 END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE "Drivers"
                ALTER COLUMN "ActiveOrdersCount" TYPE boolean
                USING CASE WHEN "ActiveOrdersCount" > 0 THEN TRUE ELSE FALSE END;
                """);

            migrationBuilder.RenameColumn(
                name: "ActiveOrdersCount",
                table: "Drivers",
                newName: "HasOrder");
        }
    }
}
