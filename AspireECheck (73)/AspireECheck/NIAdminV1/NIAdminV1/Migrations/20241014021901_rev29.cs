using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIAdminV1.Migrations
{
    /// <inheritdoc />
    public partial class rev29 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CRCID",
                table: "RegMaintContracts");

            migrationBuilder.DropColumn(
                name: "CRTYPE",
                table: "RegMaintContracts");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CRCID",
                table: "RegMaintContracts",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CRTYPE",
                table: "RegMaintContracts",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: false,
                defaultValue: "");
        }
    }
}
