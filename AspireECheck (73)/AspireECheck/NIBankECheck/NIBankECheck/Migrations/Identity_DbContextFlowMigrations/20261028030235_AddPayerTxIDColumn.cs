using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIBankECheck.Migrations.Identity_DbContextFlowMigrations
{
    /// <inheritdoc />
    public partial class AddPayerTxIDColumn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "prsnClrgFileTime",
                table: "UnsignedData8DBs",
                type: "nvarchar(14)",
                maxLength: 14,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(25)",
                oldMaxLength: 25);

            migrationBuilder.AlterColumn<string>(
                name: "prsnClrgFile",
                table: "UnsignedData8DBs",
                type: "nvarchar(14)",
                maxLength: 14,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(17)",
                oldMaxLength: 17);

            migrationBuilder.AlterColumn<string>(
                name: "comment",
                table: "UnsignedData8DBs",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(80)",
                oldMaxLength: 80);

            migrationBuilder.AlterColumn<string>(
                name: "ProcessStatus",
                table: "UnsignedData8DBs",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "payerTxID",
                table: "SignedDataMsgDBs",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "returnBank",
                table: "ReturnInfo",
                type: "nvarchar(9)",
                maxLength: 9,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(9)",
                oldMaxLength: 9);

            migrationBuilder.AlterColumn<string>(
                name: "returnAcct",
                table: "ReturnInfo",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(16)",
                oldMaxLength: 16);

            migrationBuilder.AddColumn<bool>(
                name: "payeeOnly",
                table: "EndorsementHistory",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "UnsignedData8DBProcessed",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProcessDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    content = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProcessStatus = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    UnsignedData8DBId = table.Column<long>(type: "bigint", nullable: false),
                    prsnClrgConfN = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false),
                    prsnClrgConfTotal = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: false),
                    prsnClrgD = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    prsnClrgBkCod = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    prsnClrgConfR = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: false),
                    prsnClrgConfTime = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: false),
                    comment = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UnsignedData8DBProcessed", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UnsignedData8DBProcessed_UnsignedData8DBs_UnsignedData8DBId",
                        column: x => x.UnsignedData8DBId,
                        principalTable: "UnsignedData8DBs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UnsignedData8DBProcessed_UnsignedData8DBId",
                table: "UnsignedData8DBProcessed",
                column: "UnsignedData8DBId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UnsignedData8DBProcessed");

            migrationBuilder.DropColumn(
                name: "payerTxID",
                table: "SignedDataMsgDBs");

            migrationBuilder.DropColumn(
                name: "payeeOnly",
                table: "EndorsementHistory");

            migrationBuilder.AlterColumn<string>(
                name: "prsnClrgFileTime",
                table: "UnsignedData8DBs",
                type: "nvarchar(25)",
                maxLength: 25,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(14)",
                oldMaxLength: 14);

            migrationBuilder.AlterColumn<string>(
                name: "prsnClrgFile",
                table: "UnsignedData8DBs",
                type: "nvarchar(17)",
                maxLength: 17,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(14)",
                oldMaxLength: 14);

            migrationBuilder.AlterColumn<string>(
                name: "comment",
                table: "UnsignedData8DBs",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(80)",
                oldMaxLength: 80,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ProcessStatus",
                table: "UnsignedData8DBs",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(300)",
                oldMaxLength: 300,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "returnBank",
                table: "ReturnInfo",
                type: "nvarchar(9)",
                maxLength: 9,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(9)",
                oldMaxLength: 9,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "returnAcct",
                table: "ReturnInfo",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(16)",
                oldMaxLength: 16,
                oldNullable: true);
        }
    }
}
