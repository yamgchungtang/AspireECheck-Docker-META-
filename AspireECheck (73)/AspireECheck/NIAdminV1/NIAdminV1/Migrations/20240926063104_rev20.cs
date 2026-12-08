using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIAdminV1.Migrations
{
    /// <inheritdoc />
    public partial class rev20 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ContrName",
                table: "CustomerDevices");

            migrationBuilder.DropColumn(
                name: "Installer",
                table: "CustomerDevices");

            migrationBuilder.DropColumn(
                name: "RegMaintContractId",
                table: "CustomerDevices");

            migrationBuilder.AlterColumn<string>(
                name: "ModelNo",
                table: "DeviceNameClasses",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<string>(
                name: "DeviceName",
                table: "DeviceNameClasses",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<string>(
                name: "ModelNo",
                table: "CustomerDevices",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "DeviceName",
                table: "CustomerDevices",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CDateTime",
                table: "CustomerDevices",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CID",
                table: "CustomerDevices",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CNAME",
                table: "CustomerDevices",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CUserID",
                table: "CustomerDevices",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "MDateTime",
                table: "CustomerDevices",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MUserID",
                table: "CustomerDevices",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CDateTime",
                table: "CustomerDevices");

            migrationBuilder.DropColumn(
                name: "CID",
                table: "CustomerDevices");

            migrationBuilder.DropColumn(
                name: "CNAME",
                table: "CustomerDevices");

            migrationBuilder.DropColumn(
                name: "CUserID",
                table: "CustomerDevices");

            migrationBuilder.DropColumn(
                name: "MDateTime",
                table: "CustomerDevices");

            migrationBuilder.DropColumn(
                name: "MUserID",
                table: "CustomerDevices");

            migrationBuilder.AlterColumn<string>(
                name: "ModelNo",
                table: "DeviceNameClasses",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldMaxLength: 450);

            migrationBuilder.AlterColumn<string>(
                name: "DeviceName",
                table: "DeviceNameClasses",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldMaxLength: 450);

            migrationBuilder.AlterColumn<string>(
                name: "ModelNo",
                table: "CustomerDevices",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldMaxLength: 450);

            migrationBuilder.AlterColumn<string>(
                name: "DeviceName",
                table: "CustomerDevices",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldMaxLength: 450);

            migrationBuilder.AddColumn<string>(
                name: "ContrName",
                table: "CustomerDevices",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Installer",
                table: "CustomerDevices",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "RegMaintContractId",
                table: "CustomerDevices",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);
        }
    }
}
