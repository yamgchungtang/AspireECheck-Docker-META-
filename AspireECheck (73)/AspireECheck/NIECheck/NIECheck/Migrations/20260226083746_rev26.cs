using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIECheck.Migrations
{
    /// <inheritdoc />
    public partial class rev26 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "txNo",
                table: "SignedDataMsgDBs",
                type: "nvarchar(36)",
                maxLength: 36,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(36)",
                oldMaxLength: 36);

            migrationBuilder.AddColumn<string>(
                name: "seqNo",
                table: "SignedDataMsgDBs",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "seqNo",
                table: "SignedDataMsgDBs");

            migrationBuilder.AlterColumn<string>(
                name: "txNo",
                table: "SignedDataMsgDBs",
                type: "nvarchar(36)",
                maxLength: 36,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(36)",
                oldMaxLength: 36,
                oldNullable: true);
        }
    }
}
