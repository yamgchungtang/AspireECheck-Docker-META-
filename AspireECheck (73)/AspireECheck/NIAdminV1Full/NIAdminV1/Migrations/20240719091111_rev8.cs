using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIAdminV1.Migrations
{
    /// <inheritdoc />
    public partial class rev8 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Customers",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CID = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    CTYPE = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    CNAME = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CUNIT = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CUSER = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: false),
                    CTEL1 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CTEL2 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CFAX = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    CCITY = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CROAD = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CDATE = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CREMARK = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    CCID = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    CRBRANCHNO = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    CRBRANCHLEN = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    CCLASSLEN = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    CACCTNOLEN = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    CCHECKLEN = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    CEXTLEN = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Customers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RegMaintContracts",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CUNIT = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ContrName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ContractNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    StartDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    MaintMode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    MaintMon = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    RenewMode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    KeyinID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    MaintID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Mdate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ContractMemo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PaymentMode = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                    PaymentMon = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    PaymentList = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    PaymentTitle = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    RegRptMode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    FormNo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    SpecUnit = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    SpecFormNo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    MaintRptNote = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TotalAmount = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CAMOUNT = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegMaintContracts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RegRptForms",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FormNo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FormType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CNAME = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    CUNIT = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CTYPE = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    FormLink = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    FormMemo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegRptForms", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RegMaintPayments",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CNo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PaymentTitle = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    PaymentNo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    PaymentMon = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    PaymentStatus = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    KeyinID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    MaintID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    PaymentMemo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    TotalAmount = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RegMaintContractId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegMaintPayments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RegMaintPayments_RegMaintContracts_RegMaintContractId",
                        column: x => x.RegMaintContractId,
                        principalTable: "RegMaintContracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RegMaintRpts",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CNo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CNAME = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    CUNIT = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CAMOUNT = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CTYPE = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    MaintMon = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    MaintDLine = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MaintStatus = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    MaintRptNote = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    RegRptMode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    FormNo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    KeyinID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    MaintID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    MaintEngerNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MaintDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    MaintRptMemo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    RegMaintContractId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegMaintRpts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RegMaintRpts_RegMaintContracts_RegMaintContractId",
                        column: x => x.RegMaintContractId,
                        principalTable: "RegMaintContracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RegMaintPayments_RegMaintContractId",
                table: "RegMaintPayments",
                column: "RegMaintContractId");

            migrationBuilder.CreateIndex(
                name: "IX_RegMaintRpts_RegMaintContractId",
                table: "RegMaintRpts",
                column: "RegMaintContractId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Customers");

            migrationBuilder.DropTable(
                name: "RegMaintPayments");

            migrationBuilder.DropTable(
                name: "RegMaintRpts");

            migrationBuilder.DropTable(
                name: "RegRptForms");

            migrationBuilder.DropTable(
                name: "RegMaintContracts");
        }
    }
}
