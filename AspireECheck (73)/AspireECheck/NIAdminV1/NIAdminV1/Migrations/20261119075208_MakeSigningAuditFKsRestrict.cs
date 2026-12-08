using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIAdminV1.Migrations
{
    /// <inheritdoc />
    public partial class MakeSigningAuditFKsRestrict : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SigningRequestEvents_SigningRequests_SigningRequestId",
                table: "SigningRequestEvents");

            migrationBuilder.DropForeignKey(
                name: "FK_SigningRequestSteps_SigningRequests_SigningRequestId",
                table: "SigningRequestSteps");

            migrationBuilder.AddForeignKey(
                name: "FK_SigningRequestEvents_SigningRequests_SigningRequestId",
                table: "SigningRequestEvents",
                column: "SigningRequestId",
                principalTable: "SigningRequests",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SigningRequestSteps_SigningRequests_SigningRequestId",
                table: "SigningRequestSteps",
                column: "SigningRequestId",
                principalTable: "SigningRequests",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SigningRequestEvents_SigningRequests_SigningRequestId",
                table: "SigningRequestEvents");

            migrationBuilder.DropForeignKey(
                name: "FK_SigningRequestSteps_SigningRequests_SigningRequestId",
                table: "SigningRequestSteps");

            migrationBuilder.AddForeignKey(
                name: "FK_SigningRequestEvents_SigningRequests_SigningRequestId",
                table: "SigningRequestEvents",
                column: "SigningRequestId",
                principalTable: "SigningRequests",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SigningRequestSteps_SigningRequests_SigningRequestId",
                table: "SigningRequestSteps",
                column: "SigningRequestId",
                principalTable: "SigningRequests",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
