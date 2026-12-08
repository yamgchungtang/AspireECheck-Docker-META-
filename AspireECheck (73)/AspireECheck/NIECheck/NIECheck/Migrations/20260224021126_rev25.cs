using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIECheck.Migrations
{
    /// <inheritdoc />
    public partial class rev25 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "endorseDate",
                table: "EndorsementExtendedDBs");

            migrationBuilder.DropColumn(
                name: "endorseeBkCod",
                table: "EndorsementExtendedDBs");

            migrationBuilder.RenameColumn(
                name: "endorseeAcctInfo",
                table: "EndorsementExtendedDBs",
                newName: "endrseeAcctInfo");

            migrationBuilder.AddColumn<string>(
                name: "endrseIdNo",
                table: "EndorsementExtendedDBs",
                type: "nvarchar(534)",
                maxLength: 534,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "endrseeBkCod",
                table: "EndorsementExtendedDBs",
                type: "nvarchar(7)",
                maxLength: 7,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "endrseIdNo",
                table: "EndorsementDBs",
                type: "nvarchar(534)",
                maxLength: 534,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "endrseeAcctInfo",
                table: "EndorsementDBs",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "endrseeBkCod",
                table: "EndorsementDBs",
                type: "nvarchar(7)",
                maxLength: 7,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "paidstatus",
                table: "CheckInfoDBs",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "endrseIdNo",
                table: "EndorsementExtendedDBs");

            migrationBuilder.DropColumn(
                name: "endrseeBkCod",
                table: "EndorsementExtendedDBs");

            migrationBuilder.DropColumn(
                name: "endrseIdNo",
                table: "EndorsementDBs");

            migrationBuilder.DropColumn(
                name: "endrseeAcctInfo",
                table: "EndorsementDBs");

            migrationBuilder.DropColumn(
                name: "endrseeBkCod",
                table: "EndorsementDBs");

            migrationBuilder.DropColumn(
                name: "paidstatus",
                table: "CheckInfoDBs");

            migrationBuilder.RenameColumn(
                name: "endrseeAcctInfo",
                table: "EndorsementExtendedDBs",
                newName: "endorseeAcctInfo");

            migrationBuilder.AddColumn<string>(
                name: "endorseDate",
                table: "EndorsementExtendedDBs",
                type: "nvarchar(8)",
                maxLength: 8,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "endorseeBkCod",
                table: "EndorsementExtendedDBs",
                type: "nvarchar(9)",
                maxLength: 9,
                nullable: false,
                defaultValue: "");
        }
    }
}
