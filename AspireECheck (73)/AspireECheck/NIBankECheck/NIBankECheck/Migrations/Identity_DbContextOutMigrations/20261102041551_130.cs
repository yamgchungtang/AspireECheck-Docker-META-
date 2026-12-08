using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIBankECheck.Migrations.Identity_DbContextOutMigrations
{
    /// <inheritdoc />
    public partial class _130 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_PayeeInfo_PayeeAcctInfo",
                table: "PayeeInfo",
                column: "payeeAcctInfo");

            migrationBuilder.CreateIndex(
                name: "IX_PayeeInfo_PayeeBkCod",
                table: "PayeeInfo",
                column: "payeeBkCod");

            migrationBuilder.CreateIndex(
                name: "IX_HolderInfo_HolderAcctNo",
                table: "HolderInfo",
                column: "holderAcctNo");

            migrationBuilder.CreateIndex(
                name: "IX_HolderInfo_HolderBkCod",
                table: "HolderInfo",
                column: "holderBkCod");

            migrationBuilder.CreateIndex(
                name: "IX_EndorseeInfo_EndorseeAcctInfo",
                table: "EndorseeInfo",
                column: "endorseeAcctInfo");

            migrationBuilder.CreateIndex(
                name: "IX_EndorseeInfo_EndorseeBkCod",
                table: "EndorseeInfo",
                column: "endorseeBkCod");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PayeeInfo_PayeeAcctInfo",
                table: "PayeeInfo");

            migrationBuilder.DropIndex(
                name: "IX_PayeeInfo_PayeeBkCod",
                table: "PayeeInfo");

            migrationBuilder.DropIndex(
                name: "IX_HolderInfo_HolderAcctNo",
                table: "HolderInfo");

            migrationBuilder.DropIndex(
                name: "IX_HolderInfo_HolderBkCod",
                table: "HolderInfo");

            migrationBuilder.DropIndex(
                name: "IX_EndorseeInfo_EndorseeAcctInfo",
                table: "EndorseeInfo");

            migrationBuilder.DropIndex(
                name: "IX_EndorseeInfo_EndorseeBkCod",
                table: "EndorseeInfo");
        }
    }
}
