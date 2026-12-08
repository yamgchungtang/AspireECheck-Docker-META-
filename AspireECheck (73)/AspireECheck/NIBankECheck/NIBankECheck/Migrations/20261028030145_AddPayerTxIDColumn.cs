using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIBankECheck.Migrations
{
    /// <inheritdoc />
    public partial class AddPayerTxIDColumn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "phRorg",
                table: "SubmitReturnedDBs",
                type: "nvarchar(9)",
                maxLength: 9,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "payerTxID",
                table: "SignedDataMsgDBs",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "phRorg",
                table: "SubmitReturnedDBs");

            migrationBuilder.DropColumn(
                name: "payerTxID",
                table: "SignedDataMsgDBs");
        }
    }
}
