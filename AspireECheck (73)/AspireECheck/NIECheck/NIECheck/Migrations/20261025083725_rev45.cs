using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIECheck.Migrations
{
    /// <inheritdoc />
    public partial class rev45 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "checkNo",
                table: "PaidFTPRecordDBs",
                type: "nvarchar(7)",
                maxLength: 7,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(9)",
                oldMaxLength: 9);

            migrationBuilder.CreateTable(
                name: "RetrieveReturnDBs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    phSorg = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RetrieveReturnDBProcesseds");

            migrationBuilder.DropTable(
                name: "RetrieveReturnDBs");

            migrationBuilder.AlterColumn<string>(
                name: "checkNo",
                table: "PaidFTPRecordDBs",
                type: "nvarchar(9)",
                maxLength: 9,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(7)",
                oldMaxLength: 7);
        }
    }
}
