using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIBankECheck.Migrations
{
    /// <inheritdoc />
    public partial class _122 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Ec01BankDetails",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BankCode = table.Column<long>(type: "bigint", maxLength: 7, nullable: false),
                    BankName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ActivateDate = table.Column<long>(type: "bigint", maxLength: 8, nullable: true),
                    DeactivateDate = table.Column<long>(type: "bigint", maxLength: 8, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ec01BankDetails", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Ec02BranchDetails",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BranchCode = table.Column<long>(type: "bigint", maxLength: 7, nullable: false),
                    HeadBankCode = table.Column<long>(type: "bigint", maxLength: 7, nullable: false),
                    BranchShortName = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    ActivateDate = table.Column<long>(type: "bigint", maxLength: 8, nullable: true),
                    DeactivateDate = table.Column<long>(type: "bigint", maxLength: 8, nullable: true),
                    ExchangeZoneCode = table.Column<long>(type: "bigint", maxLength: 2, nullable: false),
                    CityCode = table.Column<long>(type: "bigint", maxLength: 5, nullable: false),
                    SyncWithHeadBank = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ec02BranchDetails", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Ec03FeeCodeDetails",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FeeCode = table.Column<long>(type: "bigint", maxLength: 3, nullable: false),
                    ItemName = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    IssuerFeeSign = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: false),
                    IssuerFee = table.Column<long>(type: "bigint", maxLength: 8, nullable: false),
                    DiscountIssuerFeeSign = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: false),
                    DiscountIssuerFee = table.Column<long>(type: "bigint", maxLength: 8, nullable: false),
                    ReceiverFeeSign = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: false),
                    ReceiverFee = table.Column<long>(type: "bigint", maxLength: 8, nullable: false),
                    DiscountReceiverFeeSign = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: false),
                    DiscountReceiverFee = table.Column<long>(type: "bigint", maxLength: 8, nullable: false),
                    ClearingFeeSign = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: false),
                    ClearingFee = table.Column<long>(type: "bigint", maxLength: 8, nullable: false),
                    DiscountClearingFeeSign = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: false),
                    DiscountClearingFee = table.Column<long>(type: "bigint", maxLength: 8, nullable: false),
                    ActivateDate = table.Column<long>(type: "bigint", maxLength: 8, nullable: true),
                    Remark = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ec03FeeCodeDetails", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Ec04ErrorCodeDetails",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TxCategoryCode = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: false),
                    StatusCode = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: false),
                    TxErrorCode = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ec04ErrorCodeDetails", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Ec05PurposeCodeDetails",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PurposeCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    PurposeName = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ec05PurposeCodeDetails", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Ec06ExchangeZoneDetails",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExchangeZoneCode = table.Column<long>(type: "bigint", maxLength: 2, nullable: false),
                    ExchangeZoneName = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ec06ExchangeZoneDetails", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Ec07CityCodeDetails",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CityCode = table.Column<long>(type: "bigint", maxLength: 5, nullable: false),
                    CityName = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ec07CityCodeDetails", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Ec08MemberDetails",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MemberCode = table.Column<long>(type: "bigint", maxLength: 7, nullable: false),
                    MemberName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MemberTaxId = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    ActivateDate = table.Column<long>(type: "bigint", maxLength: 8, nullable: true),
                    DeactivateDate = table.Column<long>(type: "bigint", maxLength: 8, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ec08MemberDetails", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Ec01BankDetails_BankCode",
                table: "Ec01BankDetails",
                column: "BankCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ec02BranchDetails_BranchCode",
                table: "Ec02BranchDetails",
                column: "BranchCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ec03FeeCodeDetails_FeeCode",
                table: "Ec03FeeCodeDetails",
                column: "FeeCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ec04ErrorCodeDetails_TxCategoryCode_StatusCode_TxErrorCode",
                table: "Ec04ErrorCodeDetails",
                columns: new[] { "TxCategoryCode", "StatusCode", "TxErrorCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ec05PurposeCodeDetails_PurposeCode",
                table: "Ec05PurposeCodeDetails",
                column: "PurposeCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ec06ExchangeZoneDetails_ExchangeZoneCode",
                table: "Ec06ExchangeZoneDetails",
                column: "ExchangeZoneCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ec07CityCodeDetails_CityCode",
                table: "Ec07CityCodeDetails",
                column: "CityCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ec08MemberDetails_MemberCode",
                table: "Ec08MemberDetails",
                column: "MemberCode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Ec01BankDetails");

            migrationBuilder.DropTable(
                name: "Ec02BranchDetails");

            migrationBuilder.DropTable(
                name: "Ec03FeeCodeDetails");

            migrationBuilder.DropTable(
                name: "Ec04ErrorCodeDetails");

            migrationBuilder.DropTable(
                name: "Ec05PurposeCodeDetails");

            migrationBuilder.DropTable(
                name: "Ec06ExchangeZoneDetails");

            migrationBuilder.DropTable(
                name: "Ec07CityCodeDetails");

            migrationBuilder.DropTable(
                name: "Ec08MemberDetails");
        }
    }
}
