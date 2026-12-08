using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIBankECheck.Migrations
{
    /// <inheritdoc />
    public partial class _124 : Migration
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

            migrationBuilder.CreateTable(
                name: "SubmitReturnedDBs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProcessDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReceiveDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    content = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    header = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    trailer = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProcessStatus = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubmitReturnedDBs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UnsignedData8DBProcesseds",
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
                    table.PrimaryKey("PK_UnsignedData8DBProcesseds", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UnsignedData8DBProcesseds_UnsignedData8DBs_UnsignedData8DBId",
                        column: x => x.UnsignedData8DBId,
                        principalTable: "UnsignedData8DBs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SubmitReturnedDBProcesseds",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProcessDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    content = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProcessStatus = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SubmitReturnedDBId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubmitReturnedDBProcesseds", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SubmitReturnedDBProcesseds_SubmitReturnedDBs_SubmitReturnedDBId",
                        column: x => x.SubmitReturnedDBId,
                        principalTable: "SubmitReturnedDBs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SubmitReturnedDBProcesseds_SubmitReturnedDBId",
                table: "SubmitReturnedDBProcesseds",
                column: "SubmitReturnedDBId");

            migrationBuilder.CreateIndex(
                name: "IX_UnsignedData8DBProcesseds_UnsignedData8DBId",
                table: "UnsignedData8DBProcesseds",
                column: "UnsignedData8DBId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SubmitReturnedDBProcesseds");

            migrationBuilder.DropTable(
                name: "UnsignedData8DBProcesseds");

            migrationBuilder.DropTable(
                name: "SubmitReturnedDBs");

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
        }
    }
}
