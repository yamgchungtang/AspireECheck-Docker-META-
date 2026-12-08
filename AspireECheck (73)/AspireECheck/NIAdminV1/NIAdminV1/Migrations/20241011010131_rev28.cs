using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIAdminV1.Migrations
{
    /// <inheritdoc />
    public partial class rev28 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RegMaintRpts_Customers_CustomerId",
                table: "RegMaintRpts");

            migrationBuilder.DropIndex(
                name: "IX_RegMaintRpts_CustomerId",
                table: "RegMaintRpts");

            migrationBuilder.AlterColumn<string>(
                name: "description",
                table: "ContractTypes",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CDateTime",
                table: "ContractTypes",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CUserID",
                table: "ContractTypes",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "MDateTime",
                table: "ContractTypes",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MUserID",
                table: "ContractTypes",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CDateTime",
                table: "ContractTypes");

            migrationBuilder.DropColumn(
                name: "CUserID",
                table: "ContractTypes");

            migrationBuilder.DropColumn(
                name: "MDateTime",
                table: "ContractTypes");

            migrationBuilder.DropColumn(
                name: "MUserID",
                table: "ContractTypes");

            migrationBuilder.AlterColumn<string>(
                name: "description",
                table: "ContractTypes",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldMaxLength: 450);

            migrationBuilder.CreateIndex(
                name: "IX_RegMaintRpts_CustomerId",
                table: "RegMaintRpts",
                column: "CustomerId");

            migrationBuilder.AddForeignKey(
                name: "FK_RegMaintRpts_Customers_CustomerId",
                table: "RegMaintRpts",
                column: "CustomerId",
                principalTable: "Customers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
