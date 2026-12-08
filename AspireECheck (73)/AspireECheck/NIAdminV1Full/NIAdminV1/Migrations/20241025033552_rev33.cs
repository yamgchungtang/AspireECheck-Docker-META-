using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIAdminV1.Migrations
{
    /// <inheritdoc />
    public partial class rev33 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CustomerBanks",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CNAME = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CDATE = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CUSERID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MDATE = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    MUSERID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerBanks", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CustomerBanks");
        }
    }
}
