using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIECheck.Migrations
{
    /// <inheritdoc />
    public partial class rev27 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PaidFTPRecordDB",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PaidFTPRecordDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    payeeBkCod = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    blank1 = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    checkNo = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    payingBkCod = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    blank2 = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                    drwrAcctNo = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    backup = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: false),
                    checkType = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    amt = table.Column<int>(type: "int", nullable: false),
                    exDate = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    machineCode = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    reserve = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaidFTPRecordDB", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CheckInfoDB_prsnClrgD",
                table: "CheckInfoDBs",
                column: "prsnClrgD");

            migrationBuilder.CreateIndex(
                name: "IX_PaidFTPRecordDB_PaidFTPRecordDate",
                table: "PaidFTPRecordDB",
                column: "PaidFTPRecordDate");

            migrationBuilder.CreateIndex(
                name: "IX_PaidFTPRecordDB_payingBkCod",
                table: "PaidFTPRecordDB",
                column: "payingBkCod");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PaidFTPRecordDB");

            migrationBuilder.DropIndex(
                name: "IX_CheckInfoDB_prsnClrgD",
                table: "CheckInfoDBs");
        }
    }
}
