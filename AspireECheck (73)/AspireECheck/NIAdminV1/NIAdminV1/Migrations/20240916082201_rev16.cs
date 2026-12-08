using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIAdminV1.Migrations
{
    /// <inheritdoc />
    public partial class rev16 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CID",
                table: "RegMaintContracts",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<long>(
                name: "CustomerId",
                table: "RegMaintContracts",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CID",
                table: "RegMaintContracts");

            migrationBuilder.DropColumn(
                name: "CustomerId",
                table: "RegMaintContracts");
        }
    }
}
