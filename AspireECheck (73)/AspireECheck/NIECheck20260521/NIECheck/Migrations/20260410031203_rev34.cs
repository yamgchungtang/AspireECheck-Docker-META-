using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIECheck.Migrations
{
    /// <inheritdoc />
    public partial class rev34 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Bidders",
                table: "BondDBs");

            migrationBuilder.RenameColumn(
                name: "BiddersAccount",
                table: "BondDBs",
                newName: "TenderingAcct");

            migrationBuilder.AlterColumn<string>(
                name: "checkstatus3",
                table: "CheckInfoDBs",
                type: "nvarchar(2)",
                maxLength: 2,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(10)",
                oldMaxLength: 10,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "txType4_1",
                table: "CheckInfoDBs",
                type: "nvarchar(2)",
                maxLength: 2,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "TenderName",
                table: "BondDBs",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "TenderingBK",
                table: "BondDBs",
                type: "nvarchar(7)",
                maxLength: 7,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "TenderingName",
                table: "BondDBs",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "txType4_1",
                table: "CheckInfoDBs");

            migrationBuilder.DropColumn(
                name: "TenderName",
                table: "BondDBs");

            migrationBuilder.DropColumn(
                name: "TenderingBK",
                table: "BondDBs");

            migrationBuilder.DropColumn(
                name: "TenderingName",
                table: "BondDBs");

            migrationBuilder.RenameColumn(
                name: "TenderingAcct",
                table: "BondDBs",
                newName: "BiddersAccount");

            migrationBuilder.AlterColumn<string>(
                name: "checkstatus3",
                table: "CheckInfoDBs",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(2)",
                oldMaxLength: 2,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Bidders",
                table: "BondDBs",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");
        }
    }
}
