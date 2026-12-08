using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIBankECheck.Migrations.Identity_DbContextOutMigrations
{
    /// <inheritdoc />
    public partial class _123 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "paidInfoFileTime",
                table: "UnsignedData10DBs",
                type: "nvarchar(14)",
                maxLength: 14,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(25)",
                oldMaxLength: 25);

            migrationBuilder.AlterColumn<string>(
                name: "paidInfoFile",
                table: "UnsignedData10DBs",
                type: "nvarchar(14)",
                maxLength: 14,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(9)",
                oldMaxLength: 9);

            migrationBuilder.AlterColumn<string>(
                name: "paidInfoFTP",
                table: "UnsignedData10DBs",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(15)",
                oldMaxLength: 15);

            migrationBuilder.AlterColumn<string>(
                name: "comment",
                table: "UnsignedData10DBs",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(80)",
                oldMaxLength: 80);

            migrationBuilder.AlterColumn<string>(
                name: "ProcessStatus",
                table: "UnsignedData10DBs",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.CreateTable(
                name: "RetrieveReturnDBs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProcessDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReceiveDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    content = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    header = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    trailer = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProcessStatus = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RetrieveReturnDBs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UnsignedData10DBProcesseds",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProcessDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    content = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProcessStatus = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    UnsignedData10DBId = table.Column<long>(type: "bigint", nullable: false),
                    rhBof = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    rhCdata = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: false),
                    rhTdate = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    rhTtime = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false),
                    rhSorg = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    rhRorg = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    rhFiller = table.Column<string>(type: "nvarchar(41)", maxLength: 41, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UnsignedData10DBProcesseds", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UnsignedData10DBProcesseds_UnsignedData10DBs_UnsignedData10DBId",
                        column: x => x.UnsignedData10DBId,
                        principalTable: "UnsignedData10DBs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RetrieveReturnDBProcesseds",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProcessDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    content = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProcessStatus = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    RetrieveReturnDBId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RetrieveReturnDBProcesseds", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RetrieveReturnDBProcesseds_RetrieveReturnDBs_RetrieveReturnDBId",
                        column: x => x.RetrieveReturnDBId,
                        principalTable: "RetrieveReturnDBs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RetrieveReturnDBProcesseds_RetrieveReturnDBId",
                table: "RetrieveReturnDBProcesseds",
                column: "RetrieveReturnDBId");

            migrationBuilder.CreateIndex(
                name: "IX_UnsignedData10DBProcesseds_UnsignedData10DBId",
                table: "UnsignedData10DBProcesseds",
                column: "UnsignedData10DBId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RetrieveReturnDBProcesseds");

            migrationBuilder.DropTable(
                name: "UnsignedData10DBProcesseds");

            migrationBuilder.DropTable(
                name: "RetrieveReturnDBs");

            migrationBuilder.AlterColumn<string>(
                name: "paidInfoFileTime",
                table: "UnsignedData10DBs",
                type: "nvarchar(25)",
                maxLength: 25,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(14)",
                oldMaxLength: 14);

            migrationBuilder.AlterColumn<string>(
                name: "paidInfoFile",
                table: "UnsignedData10DBs",
                type: "nvarchar(9)",
                maxLength: 9,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(14)",
                oldMaxLength: 14);

            migrationBuilder.AlterColumn<string>(
                name: "paidInfoFTP",
                table: "UnsignedData10DBs",
                type: "nvarchar(15)",
                maxLength: 15,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(10)",
                oldMaxLength: 10);

            migrationBuilder.AlterColumn<string>(
                name: "comment",
                table: "UnsignedData10DBs",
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
                table: "UnsignedData10DBs",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(300)",
                oldMaxLength: 300,
                oldNullable: true);
        }
    }
}
