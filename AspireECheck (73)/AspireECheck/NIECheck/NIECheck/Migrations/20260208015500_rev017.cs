using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIECheck.Migrations
{
    /// <inheritdoc />
    public partial class rev017 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "discntAcctNo",
                table: "CheckInfoDBs",
                type: "nvarchar(7)",
                maxLength: 7,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "discntBkCod",
                table: "CheckInfoDBs",
                type: "nvarchar(7)",
                maxLength: 7,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "discntID",
                table: "CheckInfoDBs",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "discntAcctNo",
                table: "CheckInfoDBs");

            migrationBuilder.DropColumn(
                name: "discntBkCod",
                table: "CheckInfoDBs");

            migrationBuilder.DropColumn(
                name: "discntID",
                table: "CheckInfoDBs");
        }
    }
}
