using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIBankECheck.Migrations.Identity_DbContextOutMigrations
{
    /// <inheritdoc />
    public partial class rev83_AddAccountRequiredSignerDB : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AccountRequiredSignerDBs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccountId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false),
                    Kid = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    RoleLabel = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowRevision = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountRequiredSignerDBs", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccountRequiredSignerDB_AccountId",
                table: "AccountRequiredSignerDBs",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountRequiredSignerDB_AccountId_Order_Active",
                table: "AccountRequiredSignerDBs",
                columns: new[] { "AccountId", "Order" },
                unique: true,
                filter: "[IsActive] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AccountRequiredSignerDBs");
        }
    }
}
