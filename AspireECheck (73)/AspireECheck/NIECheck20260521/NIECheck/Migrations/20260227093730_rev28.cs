using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIECheck.Migrations
{
    /// <inheritdoc />
    public partial class rev28 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CheckInfoDB_prsnClrgD",
                table: "CheckInfoDBs");

            migrationBuilder.DropPrimaryKey(
                name: "PK_PaidFTPRecordDB",
                table: "PaidFTPRecordDB");

            migrationBuilder.DropIndex(
                name: "IX_PaidFTPRecordDB_PaidFTPRecordDate",
                table: "PaidFTPRecordDB");

            migrationBuilder.DropIndex(
                name: "IX_PaidFTPRecordDB_payingBkCod",
                table: "PaidFTPRecordDB");

            migrationBuilder.RenameTable(
                name: "PaidFTPRecordDB",
                newName: "PaidFTPRecordDBs");

            migrationBuilder.AddPrimaryKey(
                name: "PK_PaidFTPRecordDBs",
                table: "PaidFTPRecordDBs",
                column: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_PaidFTPRecordDBs",
                table: "PaidFTPRecordDBs");

            migrationBuilder.RenameTable(
                name: "PaidFTPRecordDBs",
                newName: "PaidFTPRecordDB");

            migrationBuilder.AddPrimaryKey(
                name: "PK_PaidFTPRecordDB",
                table: "PaidFTPRecordDB",
                column: "Id");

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
    }
}
