using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIECheck.Migrations
{
    /// <inheritdoc />
    public partial class rev32 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "userSigValue",
                table: "CheckInfoDBs",
                type: "nvarchar(344)",
                maxLength: 344,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "endrserSigValue",
                table: "CheckInfoDBs",
                type: "nvarchar(344)",
                maxLength: 344,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "bankSigValue",
                table: "CheckInfoDBs",
                type: "nvarchar(344)",
                maxLength: 344,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "userSigValue",
                table: "CheckInfoDBs",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(344)",
                oldMaxLength: 344);

            migrationBuilder.AlterColumn<string>(
                name: "endrserSigValue",
                table: "CheckInfoDBs",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(344)",
                oldMaxLength: 344);

            migrationBuilder.AlterColumn<string>(
                name: "bankSigValue",
                table: "CheckInfoDBs",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(344)",
                oldMaxLength: 344);
        }
    }
}
