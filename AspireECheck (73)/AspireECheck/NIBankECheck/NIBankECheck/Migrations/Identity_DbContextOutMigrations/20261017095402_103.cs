using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIBankECheck.Migrations.Identity_DbContextOutMigrations
{
    /// <inheritdoc />
    public partial class _103 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "payeeOnly",
                table: "EndorsementExtendedDBs",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "payeeOnly",
                table: "EndorsementDBs",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "payeeOnly",
                table: "EndorsementExtendedDBs");

            migrationBuilder.DropColumn(
                name: "payeeOnly",
                table: "EndorsementDBs");
        }
    }
}
