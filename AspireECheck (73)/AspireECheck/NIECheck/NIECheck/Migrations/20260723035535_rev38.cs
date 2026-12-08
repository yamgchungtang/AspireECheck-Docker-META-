using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIECheck.Migrations
{
    /// <inheritdoc />
    public partial class rev38 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "txNo",
                table: "SignedDataMsgDBs");

            migrationBuilder.AddColumn<int>(
                name: "ResponseStatusCode",
                table: "SignedDataMsgDBs",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "bizDate",
                table: "SignedDataMsgDBs",
                type: "nvarchar(8)",
                maxLength: 8,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "checkStatus",
                table: "SignedDataMsgDBs",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "objectName",
                table: "SignedDataMsgDBs",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "rCode",
                table: "SignedDataMsgDBs",
                type: "nvarchar(4)",
                maxLength: 4,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "rCodeDesc",
                table: "SignedDataMsgDBs",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "txDateTime",
                table: "SignedDataMsgDBs",
                type: "nvarchar(14)",
                maxLength: 14,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "DailySeqCounters",
                columns: table => new
                {
                    BizDate = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    LastValue = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DailySeqCounters", x => x.BizDate);
                });

            migrationBuilder.CreateTable(
                name: "DiscntInfo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserUnsignedDataId = table.Column<long>(type: "bigint", nullable: false),
                    discntBkCod = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    discntAcctNo = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    discntID = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DiscntInfo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DiscntInfo_UserUnsignedData_UserUnsignedDataId",
                        column: x => x.UserUnsignedDataId,
                        principalTable: "UserUnsignedData",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TxListItem",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SignedDataMsgDBId = table.Column<long>(type: "bigint", nullable: false),
                    prsnClrgD = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    txTransType = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    txDate = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    issueBkCod = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    issueAcctInfo = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    acceptBkCod = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    acceptAcctInfo = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    acceptNo = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    acceptIdNo = table.Column<string>(type: "nvarchar(1078)", maxLength: 1078, nullable: false),
                    issueTxResult = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    acceptTxResult = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    memoList = table.Column<string>(type: "nvarchar(235)", maxLength: 235, nullable: false),
                    comment = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    checkNo = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    checkD = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    checkType = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    payingBkCod = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    drwrAcctNo = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TxListItem", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TxListItem_SignedDataMsgDBs_SignedDataMsgDBId",
                        column: x => x.SignedDataMsgDBId,
                        principalTable: "SignedDataMsgDBs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DiscntInfo_UserUnsignedDataId",
                table: "DiscntInfo",
                column: "UserUnsignedDataId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TxListItem_SignedDataMsgDBId",
                table: "TxListItem",
                column: "SignedDataMsgDBId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DailySeqCounters");

            migrationBuilder.DropTable(
                name: "DiscntInfo");

            migrationBuilder.DropTable(
                name: "TxListItem");

            migrationBuilder.DropColumn(
                name: "ResponseStatusCode",
                table: "SignedDataMsgDBs");

            migrationBuilder.DropColumn(
                name: "bizDate",
                table: "SignedDataMsgDBs");

            migrationBuilder.DropColumn(
                name: "checkStatus",
                table: "SignedDataMsgDBs");

            migrationBuilder.DropColumn(
                name: "objectName",
                table: "SignedDataMsgDBs");

            migrationBuilder.DropColumn(
                name: "rCode",
                table: "SignedDataMsgDBs");

            migrationBuilder.DropColumn(
                name: "rCodeDesc",
                table: "SignedDataMsgDBs");

            migrationBuilder.DropColumn(
                name: "txDateTime",
                table: "SignedDataMsgDBs");

            migrationBuilder.AddColumn<string>(
                name: "txNo",
                table: "SignedDataMsgDBs",
                type: "nvarchar(36)",
                maxLength: 36,
                nullable: true);
        }
    }
}
