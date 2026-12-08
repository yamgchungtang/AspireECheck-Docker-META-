using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIAdminV1.Migrations
{
    /// <inheritdoc />
    public partial class rev105_1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_NISoftRequestExLog_NISoftRequests_NISoftRequestId",
                table: "NISoftRequestExLog");

            migrationBuilder.DropPrimaryKey(
                name: "PK_NISoftRequestExLog",
                table: "NISoftRequestExLog");

            migrationBuilder.RenameTable(
                name: "NISoftRequestExLog",
                newName: "NISoftRequestExLogs");

            migrationBuilder.RenameIndex(
                name: "IX_NISoftRequestExLog_NISoftRequestId",
                table: "NISoftRequestExLogs",
                newName: "IX_NISoftRequestExLogs_NISoftRequestId");

            migrationBuilder.AlterColumn<string>(
                name: "ExContent",
                table: "NISoftRequestExLogs",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldMaxLength: 450,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExRemark",
                table: "NISoftRequestExLogs",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_NISoftRequestExLogs",
                table: "NISoftRequestExLogs",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_NISoftRequestExLogs_NISoftRequests_NISoftRequestId",
                table: "NISoftRequestExLogs",
                column: "NISoftRequestId",
                principalTable: "NISoftRequests",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_NISoftRequestExLogs_NISoftRequests_NISoftRequestId",
                table: "NISoftRequestExLogs");

            migrationBuilder.DropPrimaryKey(
                name: "PK_NISoftRequestExLogs",
                table: "NISoftRequestExLogs");

            migrationBuilder.DropColumn(
                name: "ExRemark",
                table: "NISoftRequestExLogs");

            migrationBuilder.RenameTable(
                name: "NISoftRequestExLogs",
                newName: "NISoftRequestExLog");

            migrationBuilder.RenameIndex(
                name: "IX_NISoftRequestExLogs_NISoftRequestId",
                table: "NISoftRequestExLog",
                newName: "IX_NISoftRequestExLog_NISoftRequestId");

            migrationBuilder.AlterColumn<string>(
                name: "ExContent",
                table: "NISoftRequestExLog",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldMaxLength: 450);

            migrationBuilder.AddPrimaryKey(
                name: "PK_NISoftRequestExLog",
                table: "NISoftRequestExLog",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_NISoftRequestExLog_NISoftRequests_NISoftRequestId",
                table: "NISoftRequestExLog",
                column: "NISoftRequestId",
                principalTable: "NISoftRequests",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
