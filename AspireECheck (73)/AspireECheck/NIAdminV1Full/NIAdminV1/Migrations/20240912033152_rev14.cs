using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIAdminV1.Migrations
{
    /// <inheritdoc />
    public partial class rev14 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "MachineNo",
                table: "CustomerDevices",
                newName: "ContractNo");

            migrationBuilder.AlterColumn<string>(
                name: "Installer",
                table: "CustomerDevices",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<long>(
                name: "DeviceNameClassId",
                table: "CustomerDevices",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "CustomerDevices",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeviceNameClassId",
                table: "CustomerDevices");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "CustomerDevices");

            migrationBuilder.RenameColumn(
                name: "ContractNo",
                table: "CustomerDevices",
                newName: "MachineNo");

            migrationBuilder.AlterColumn<string>(
                name: "Installer",
                table: "CustomerDevices",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);
        }
    }
}
