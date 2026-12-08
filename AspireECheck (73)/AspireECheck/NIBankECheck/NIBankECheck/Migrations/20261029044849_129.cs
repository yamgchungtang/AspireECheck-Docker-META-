using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIBankECheck.Migrations
{
    /// <inheritdoc />
    public partial class _129 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Ec06ExchangeZoneDetails_ExchangeZoneCode",
                table: "Ec06ExchangeZoneDetails");

            migrationBuilder.CreateIndex(
                name: "IX_Ec06ExchangeZoneDetails_ExchangeZoneCode_ExchangeZoneName",
                table: "Ec06ExchangeZoneDetails",
                columns: new[] { "ExchangeZoneCode", "ExchangeZoneName" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Ec06ExchangeZoneDetails_ExchangeZoneCode_ExchangeZoneName",
                table: "Ec06ExchangeZoneDetails");

            migrationBuilder.CreateIndex(
                name: "IX_Ec06ExchangeZoneDetails_ExchangeZoneCode",
                table: "Ec06ExchangeZoneDetails",
                column: "ExchangeZoneCode",
                unique: true);
        }
    }
}
