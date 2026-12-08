using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIBankECheck.Migrations.Identity_DbContextOutMigrations
{
    /// <inheritdoc />
    public partial class _125 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "paidInfoFTP",
                table: "UnsignedData10DBs",
                type: "nvarchar(15)",
                maxLength: 15,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(10)",
                oldMaxLength: 10);

            migrationBuilder.AddColumn<string>(
                name: "phSorg",
                table: "RetrieveReturnDBs",
                type: "nvarchar(9)",
                maxLength: 9,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "phSorg",
                table: "RetrieveReturnDBs");

            migrationBuilder.AlterColumn<string>(
                name: "paidInfoFTP",
                table: "UnsignedData10DBs",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(15)",
                oldMaxLength: 15);
        }
    }
}
