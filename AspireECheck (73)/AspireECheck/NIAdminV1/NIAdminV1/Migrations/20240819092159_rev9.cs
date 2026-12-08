using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIAdminV1.Migrations
{
    /// <inheritdoc />
    public partial class rev9 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RegRptForms");

            migrationBuilder.DropColumn(
                name: "CAMOUNT",
                table: "RegMaintRpts");

            migrationBuilder.DropColumn(
                name: "CDate",
                table: "RegMaintRpts");

            migrationBuilder.DropColumn(
                name: "CNAME",
                table: "RegMaintRpts");

            migrationBuilder.DropColumn(
                name: "CNo",
                table: "RegMaintRpts");

            migrationBuilder.DropColumn(
                name: "CTYPE",
                table: "RegMaintRpts");

            migrationBuilder.DropColumn(
                name: "CUNIT",
                table: "RegMaintRpts");

            migrationBuilder.DropColumn(
                name: "CUNIT",
                table: "RegMaintContracts");

            migrationBuilder.AlterColumn<string>(
                name: "MaintID",
                table: "RegMaintRpts",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SerialNo",
                table: "RegMaintRpts",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<long>(
                name: "whoId",
                table: "RegMaintRpts",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "CNAME",
                table: "RegMaintContracts",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "CanCombine",
                table: "RegMaintContracts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "MonthlyMaint",
                table: "RegMaintContracts",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ContractType",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    code = table.Column<int>(type: "int", nullable: false),
                    description = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContractType", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CustomerDevices",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DeviceName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SerialNumber = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ModelNo = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    InstallDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Installer = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    MachineNo = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CustomerId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerDevices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerDevices_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "DeviceNameClasses",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DeviceName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ModelNo = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeviceNameClasses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ContractTypeRegMaintContract",
                columns: table => new
                {
                    ContractTypesId = table.Column<long>(type: "bigint", nullable: false),
                    RegMaintContractsId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContractTypeRegMaintContract", x => new { x.ContractTypesId, x.RegMaintContractsId });
                    table.ForeignKey(
                        name: "FK_ContractTypeRegMaintContract_ContractType_ContractTypesId",
                        column: x => x.ContractTypesId,
                        principalTable: "ContractType",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ContractTypeRegMaintContract_RegMaintContracts_RegMaintContractsId",
                        column: x => x.RegMaintContractsId,
                        principalTable: "RegMaintContracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RegMaintRpts_whoId",
                table: "RegMaintRpts",
                column: "whoId");

            migrationBuilder.CreateIndex(
                name: "IX_ContractTypeRegMaintContract_RegMaintContractsId",
                table: "ContractTypeRegMaintContract",
                column: "RegMaintContractsId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerDevices_CustomerId",
                table: "CustomerDevices",
                column: "CustomerId");

            migrationBuilder.AddForeignKey(
                name: "FK_RegMaintRpts_Customers_whoId",
                table: "RegMaintRpts",
                column: "whoId",
                principalTable: "Customers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RegMaintRpts_Customers_whoId",
                table: "RegMaintRpts");

            migrationBuilder.DropTable(
                name: "ContractTypeRegMaintContract");

            migrationBuilder.DropTable(
                name: "CustomerDevices");

            migrationBuilder.DropTable(
                name: "DeviceNameClasses");

            migrationBuilder.DropTable(
                name: "ContractType");

            migrationBuilder.DropIndex(
                name: "IX_RegMaintRpts_whoId",
                table: "RegMaintRpts");

            migrationBuilder.DropColumn(
                name: "SerialNo",
                table: "RegMaintRpts");

            migrationBuilder.DropColumn(
                name: "whoId",
                table: "RegMaintRpts");

            migrationBuilder.DropColumn(
                name: "CNAME",
                table: "RegMaintContracts");

            migrationBuilder.DropColumn(
                name: "CanCombine",
                table: "RegMaintContracts");

            migrationBuilder.DropColumn(
                name: "MonthlyMaint",
                table: "RegMaintContracts");

            migrationBuilder.AlterColumn<string>(
                name: "MaintID",
                table: "RegMaintRpts",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CAMOUNT",
                table: "RegMaintRpts",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CDate",
                table: "RegMaintRpts",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "CNAME",
                table: "RegMaintRpts",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CNo",
                table: "RegMaintRpts",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CTYPE",
                table: "RegMaintRpts",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CUNIT",
                table: "RegMaintRpts",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CUNIT",
                table: "RegMaintContracts",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RegRptForms",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CNAME = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    CTYPE = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    CUNIT = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    FormLink = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    FormMemo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    FormNo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FormType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegRptForms", x => x.Id);
                });
        }
    }
}
