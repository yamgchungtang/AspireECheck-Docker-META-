using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIAdminV1.Migrations
{
    /// <inheritdoc />
    public partial class rev101 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GenericFormApproveLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GenericFormCodeId = table.Column<long>(type: "bigint", nullable: false),
                    ApproverCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ApproverName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    ApproveContent = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ApproveDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GenericFormApproveLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GenericFormApproveLogs_GenericFormCodes_GenericFormCodeId",
                        column: x => x.GenericFormCodeId,
                        principalTable: "GenericFormCodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NISoftRequestApproveLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NISoftRequestId = table.Column<long>(type: "bigint", nullable: false),
                    ApproverCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ApproverName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    ApproveContent = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ApproveDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NISoftRequestApproveLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NISoftRequestApproveLogs_NISoftRequests_NISoftRequestId",
                        column: x => x.NISoftRequestId,
                        principalTable: "NISoftRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GenericFormApproveLogs_GenericFormCodeId",
                table: "GenericFormApproveLogs",
                column: "GenericFormCodeId");

            migrationBuilder.CreateIndex(
                name: "IX_NISoftRequestApproveLogs_NISoftRequestId",
                table: "NISoftRequestApproveLogs",
                column: "NISoftRequestId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GenericFormApproveLogs");

            migrationBuilder.DropTable(
                name: "NISoftRequestApproveLogs");
        }
    }
}
