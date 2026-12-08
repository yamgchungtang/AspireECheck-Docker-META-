using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIAdminV1.Migrations
{
    /// <inheritdoc />
    public partial class rev15 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "ContractNo",
                table: "CustomerDevices",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<string>(
                name: "ContrName",
                table: "CustomerDevices",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "RegMaintContractId",
                table: "CustomerDevices",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ContrName",
                table: "CustomerDevices");

            migrationBuilder.DropColumn(
                name: "RegMaintContractId",
                table: "CustomerDevices");

            migrationBuilder.AlterColumn<string>(
                name: "ContractNo",
                table: "CustomerDevices",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);
        }
    }
}
