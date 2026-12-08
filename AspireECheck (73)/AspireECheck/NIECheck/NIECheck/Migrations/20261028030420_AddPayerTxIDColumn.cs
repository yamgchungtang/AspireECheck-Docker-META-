using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIECheck.Migrations
{
    /// <inheritdoc />
    public partial class AddPayerTxIDColumn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "payerTxID",
                table: "SignedDataMsgDBs",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RetrieveReturnedCheckDetailRecordDBs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    rrClno = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: true),
                    rrChtype = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: true),
                    rrCkno = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: true),
                    rrAmt = table.Column<long>(type: "bigint", maxLength: 15, nullable: false),
                    rrRrdt = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    rrRbank = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: true),
                    rrRres = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: true),
                    rrPbank = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: true),
                    rrPclno = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: true),
                    rrOuco = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: true),
                    rrNmark = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    rrRtype = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    rrFiller = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RetrieveReturnedCheckDetailRecordDBs", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RetrieveReturnedCheckDetailRecordDBs");

            migrationBuilder.DropColumn(
                name: "payerTxID",
                table: "SignedDataMsgDBs");
        }
    }
}
