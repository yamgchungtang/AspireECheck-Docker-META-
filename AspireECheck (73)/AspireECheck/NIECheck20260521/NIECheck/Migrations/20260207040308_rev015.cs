using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIECheck.Migrations
{
    /// <inheritdoc />
    public partial class rev015 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AttachFiles",
                table: "ProofDBs");

            migrationBuilder.RenameColumn(
                name: "tenderingID",
                table: "BondDBs",
                newName: "TenderingID");

            migrationBuilder.RenameColumn(
                name: "tenderingCode",
                table: "BondDBs",
                newName: "TenderingCode");

            migrationBuilder.RenameColumn(
                name: "tender",
                table: "BondDBs",
                newName: "Tender");

            migrationBuilder.RenameColumn(
                name: "announceNum",
                table: "BondDBs",
                newName: "TenderNo");

            migrationBuilder.AlterColumn<string>(
                name: "TenderingID",
                table: "BondDBs",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(8)",
                oldMaxLength: 8);

            migrationBuilder.AddColumn<string>(
                name: "Bidders",
                table: "BondDBs",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "BiddersAccount",
                table: "BondDBs",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "ProofAttachFiles",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProofId = table.Column<long>(type: "bigint", nullable: false),
                    FileContent = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FileOrder = table.Column<int>(type: "int", nullable: false),
                    CreateDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProofAttachFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProofAttachFiles_ProofDBs_ProofId",
                        column: x => x.ProofId,
                        principalTable: "ProofDBs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProofAttachFiles_ProofId_FileOrder",
                table: "ProofAttachFiles",
                columns: new[] { "ProofId", "FileOrder" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProofAttachFiles");

            migrationBuilder.DropColumn(
                name: "Bidders",
                table: "BondDBs");

            migrationBuilder.DropColumn(
                name: "BiddersAccount",
                table: "BondDBs");

            migrationBuilder.RenameColumn(
                name: "TenderingID",
                table: "BondDBs",
                newName: "tenderingID");

            migrationBuilder.RenameColumn(
                name: "TenderingCode",
                table: "BondDBs",
                newName: "tenderingCode");

            migrationBuilder.RenameColumn(
                name: "Tender",
                table: "BondDBs",
                newName: "tender");

            migrationBuilder.RenameColumn(
                name: "TenderNo",
                table: "BondDBs",
                newName: "announceNum");

            migrationBuilder.AddColumn<string>(
                name: "AttachFiles",
                table: "ProofDBs",
                type: "nvarchar(3)",
                maxLength: 3,
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "tenderingID",
                table: "BondDBs",
                type: "nvarchar(8)",
                maxLength: 8,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(10)",
                oldMaxLength: 10);
        }
    }
}
