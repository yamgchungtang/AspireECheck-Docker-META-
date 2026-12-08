using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIAdminV1.Migrations
{
    /// <inheritdoc />
    public partial class rev23 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GenericFormCodes",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FormCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    FormName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    FormFileContent = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    FormFileName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    ApprovePath = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AgentCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CreateDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    RevisionDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RevisionUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Revision = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GenericFormCodes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "GenericFormProperties",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GenericFormCodeId = table.Column<long>(type: "bigint", nullable: false),
                    Tag = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreateDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreateUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ModifyDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifyUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    RowRevision = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GenericFormProperties", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GenericFormProperties_GenericFormCodes_GenericFormCodeId",
                        column: x => x.GenericFormCodeId,
                        principalTable: "GenericFormCodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FormPropert_Tag",
                table: "GenericFormProperties",
                column: "Tag");

            migrationBuilder.CreateIndex(
                name: "IX_GenericFormProperties_GenericFormCodeId",
                table: "GenericFormProperties",
                column: "GenericFormCodeId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GenericFormProperties");

            migrationBuilder.DropTable(
                name: "GenericFormCodes");
        }
    }
}
