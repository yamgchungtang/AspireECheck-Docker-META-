using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIECheck.Migrations
{
    /// <inheritdoc />
    public partial class rev21 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "userSigValue",
                table: "CheckInfoDBs",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(344)",
                oldMaxLength: 344);

            migrationBuilder.AlterColumn<string>(
                name: "endrserSigValue",
                table: "CheckInfoDBs",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(344)",
                oldMaxLength: 344);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "userSigValue",
                table: "CheckInfoDBs",
                type: "nvarchar(344)",
                maxLength: 344,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "endrserSigValue",
                table: "CheckInfoDBs",
                type: "nvarchar(344)",
                maxLength: 344,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");
        }
    }
}
