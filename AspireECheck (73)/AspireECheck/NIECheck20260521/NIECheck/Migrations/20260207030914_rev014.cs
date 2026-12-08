using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIECheck.Migrations
{
    /// <inheritdoc />
    public partial class rev014 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProofAttachDBs");

            migrationBuilder.DropTable(
                name: "ProofItemDB");

            migrationBuilder.DropColumn(
                name: "proofCount",
                table: "ProofDBs");

            migrationBuilder.RenameColumn(
                name: "ProofSubmitDate",
                table: "ProofDBs",
                newName: "ProofDate");

            migrationBuilder.RenameColumn(
                name: "ProofSubmitDate",
                table: "BondDBs",
                newName: "BondDate");

            migrationBuilder.AddColumn<string>(
                name: "AttachFiles",
                table: "ProofDBs",
                type: "nvarchar(3)",
                maxLength: 3,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProofName",
                table: "ProofDBs",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ProofNumber",
                table: "ProofDBs",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "RefundInfoDBs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RefundInfoDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CheckInfoDBId = table.Column<long>(type: "bigint", nullable: false),
                    ReFund = table.Column<bool>(type: "bit", nullable: false),
                    Bidders = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    BiddersAccount = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefundInfoDBs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RefundInfoDBs_CheckInfoDBs_CheckInfoDBId",
                        column: x => x.CheckInfoDBId,
                        principalTable: "CheckInfoDBs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RefundInfoDBs_CheckInfoDBId",
                table: "RefundInfoDBs",
                column: "CheckInfoDBId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RefundInfoDBs");

            migrationBuilder.DropColumn(
                name: "AttachFiles",
                table: "ProofDBs");

            migrationBuilder.DropColumn(
                name: "ProofName",
                table: "ProofDBs");

            migrationBuilder.DropColumn(
                name: "ProofNumber",
                table: "ProofDBs");

            migrationBuilder.RenameColumn(
                name: "ProofDate",
                table: "ProofDBs",
                newName: "ProofSubmitDate");

            migrationBuilder.RenameColumn(
                name: "BondDate",
                table: "BondDBs",
                newName: "ProofSubmitDate");

            migrationBuilder.AddColumn<int>(
                name: "proofCount",
                table: "ProofDBs",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "ProofAttachDBs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CheckInfoDBId = table.Column<long>(type: "bigint", nullable: false),
                    ProofAttachDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    attachCount = table.Column<int>(type: "int", nullable: false),
                    attachFiles = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProofAttachDBs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProofAttachDBs_CheckInfoDBs_CheckInfoDBId",
                        column: x => x.CheckInfoDBId,
                        principalTable: "CheckInfoDBs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProofItemDB",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProofDBId = table.Column<long>(type: "bigint", nullable: false),
                    ProofSubmitDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProofItemDB", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProofItemDB_ProofDBs_ProofDBId",
                        column: x => x.ProofDBId,
                        principalTable: "ProofDBs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProofAttachDBs_CheckInfoDBId",
                table: "ProofAttachDBs",
                column: "CheckInfoDBId");

            migrationBuilder.CreateIndex(
                name: "IX_ProofItemDB_ProofDBId",
                table: "ProofItemDB",
                column: "ProofDBId");
        }
    }
}
