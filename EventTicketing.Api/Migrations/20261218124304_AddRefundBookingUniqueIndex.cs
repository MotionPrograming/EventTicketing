using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventTicketing.Api.Migrations
{
    public partial class AddRefundBookingUniqueIndex : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "ALTER TABLE `Refunds` DROP INDEX `IX_Refunds_BookingId`, " +
                "ADD UNIQUE INDEX `IX_Refunds_BookingId` (`BookingId`);");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "ALTER TABLE `Refunds` DROP INDEX `IX_Refunds_BookingId`, " +
                "ADD INDEX `IX_Refunds_BookingId` (`BookingId`);");
        }
    }
}
