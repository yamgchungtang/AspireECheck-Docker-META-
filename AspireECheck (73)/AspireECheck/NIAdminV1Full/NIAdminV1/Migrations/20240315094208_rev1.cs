using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIAdminV1.Migrations
{
    /// <inheritdoc />
    public partial class rev1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "NISoftRequests",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApplicantCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ApplicantName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TargetDescription = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TargetSoftware = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ToDo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    FormFileName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FormFileContent = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    CreateDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ApprovalDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FinishDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AssognedTo = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AgentCode = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NISoftRequests", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NISoftRequestProperties",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Tag = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RowRevision = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    NISoftRequestId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NISoftRequestProperties", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NISoftRequestProperties_NISoftRequests_NISoftRequestId",
                        column: x => x.NISoftRequestId,
                        principalTable: "NISoftRequests",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_NISoftRequestProperties_NISoftRequestId",
                table: "NISoftRequestProperties",
                column: "NISoftRequestId");

            migrationBuilder.CreateIndex(
                name: "IX_NISoftRequestProperty_Tag",
                table: "NISoftRequestProperties",
                column: "Tag");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NISoftRequestProperties");

            migrationBuilder.DropTable(
                name: "NISoftRequests");
        }
    }
}
