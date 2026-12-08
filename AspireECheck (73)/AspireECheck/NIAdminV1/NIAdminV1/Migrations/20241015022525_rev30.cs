using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIAdminV1.Migrations
{
    /// <inheritdoc />
    public partial class rev30 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CROAD",
                table: "RegMaintRpts",
                type: "nvarchar(75)",
                maxLength: 75,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CTEL",
                table: "RegMaintRpts",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CUNIT",
                table: "RegMaintRpts",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CUSER",
                table: "RegMaintRpts",
                type: "nvarchar(14)",
                maxLength: 14,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "strDate",
                table: "RegMaintRpts",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "strTime",
                table: "RegMaintRpts",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CROAD",
                table: "RegMaintRpts");

            migrationBuilder.DropColumn(
                name: "CTEL",
                table: "RegMaintRpts");

            migrationBuilder.DropColumn(
                name: "CUNIT",
                table: "RegMaintRpts");

            migrationBuilder.DropColumn(
                name: "CUSER",
                table: "RegMaintRpts");

            migrationBuilder.DropColumn(
                name: "strDate",
                table: "RegMaintRpts");

            migrationBuilder.DropColumn(
                name: "strTime",
                table: "RegMaintRpts");
        }
    }
}
