using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIAdminV1.Migrations
{
    /// <inheritdoc />
    public partial class rev105 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "NISoftRequestExLog",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NISoftRequestId = table.Column<long>(type: "bigint", nullable: false),
                    ExStep = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ExerCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ExerName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    ExContent = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ExDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NISoftRequestExLog", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NISoftRequestExLog_NISoftRequests_NISoftRequestId",
                        column: x => x.NISoftRequestId,
                        principalTable: "NISoftRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_NISoftRequestExLog_NISoftRequestId",
                table: "NISoftRequestExLog",
                column: "NISoftRequestId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NISoftRequestExLog");
        }
    }
}
