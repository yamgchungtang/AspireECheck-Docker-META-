using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIECheck.Migrations
{
    /// <inheritdoc />
    public partial class rev39 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "lastP4QueryAt",
                table: "CheckDBExs",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "orgSeqNo",
                table: "CheckDBExs",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "orgSourceID",
                table: "CheckDBExs",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "orgTxDateTime",
                table: "CheckDBExs",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "p3PendingSince",
                table: "CheckDBExs",
                type: "datetimeoffset",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "lastP4QueryAt",
                table: "CheckDBExs");

            migrationBuilder.DropColumn(
                name: "orgSeqNo",
                table: "CheckDBExs");

            migrationBuilder.DropColumn(
                name: "orgSourceID",
                table: "CheckDBExs");

            migrationBuilder.DropColumn(
                name: "orgTxDateTime",
                table: "CheckDBExs");

            migrationBuilder.DropColumn(
                name: "p3PendingSince",
                table: "CheckDBExs");
        }
    }
}
