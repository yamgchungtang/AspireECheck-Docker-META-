using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIAdminV1.Migrations
{
    /// <inheritdoc />
    public partial class rev18 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ContractTypeRegMaintContract_ContractType_ContractTypesId",
                table: "ContractTypeRegMaintContract");

            migrationBuilder.DropForeignKey(
                name: "FK_RegMaintRpts_Customers_whoId",
                table: "RegMaintRpts");

            migrationBuilder.DropIndex(
                name: "IX_RegMaintRpts_whoId",
                table: "RegMaintRpts");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ContractType",
                table: "ContractType");

            migrationBuilder.DropColumn(
                name: "whoId",
                table: "RegMaintRpts");

            migrationBuilder.RenameTable(
                name: "ContractType",
                newName: "ContractTypes");

            migrationBuilder.AddColumn<string>(
                name: "CID",
                table: "RegMaintRpts",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CNAME",
                table: "RegMaintRpts",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ContrName",
                table: "RegMaintRpts",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContractNo",
                table: "RegMaintRpts",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<long>(
                name: "CustomerId",
                table: "RegMaintRpts",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddPrimaryKey(
                name: "PK_ContractTypes",
                table: "ContractTypes",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_RegMaintRpts_CustomerId",
                table: "RegMaintRpts",
                column: "CustomerId");

            migrationBuilder.AddForeignKey(
                name: "FK_ContractTypeRegMaintContract_ContractTypes_ContractTypesId",
                table: "ContractTypeRegMaintContract",
                column: "ContractTypesId",
                principalTable: "ContractTypes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_RegMaintRpts_Customers_CustomerId",
                table: "RegMaintRpts",
                column: "CustomerId",
                principalTable: "Customers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ContractTypeRegMaintContract_ContractTypes_ContractTypesId",
                table: "ContractTypeRegMaintContract");

            migrationBuilder.DropForeignKey(
                name: "FK_RegMaintRpts_Customers_CustomerId",
                table: "RegMaintRpts");

            migrationBuilder.DropIndex(
                name: "IX_RegMaintRpts_CustomerId",
                table: "RegMaintRpts");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ContractTypes",
                table: "ContractTypes");

            migrationBuilder.DropColumn(
                name: "CID",
                table: "RegMaintRpts");

            migrationBuilder.DropColumn(
                name: "CNAME",
                table: "RegMaintRpts");

            migrationBuilder.DropColumn(
                name: "ContrName",
                table: "RegMaintRpts");

            migrationBuilder.DropColumn(
                name: "ContractNo",
                table: "RegMaintRpts");

            migrationBuilder.DropColumn(
                name: "CustomerId",
                table: "RegMaintRpts");

            migrationBuilder.RenameTable(
                name: "ContractTypes",
                newName: "ContractType");

            migrationBuilder.AddColumn<long>(
                name: "whoId",
                table: "RegMaintRpts",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_ContractType",
                table: "ContractType",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_RegMaintRpts_whoId",
                table: "RegMaintRpts",
                column: "whoId");

            migrationBuilder.AddForeignKey(
                name: "FK_ContractTypeRegMaintContract_ContractType_ContractTypesId",
                table: "ContractTypeRegMaintContract",
                column: "ContractTypesId",
                principalTable: "ContractType",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_RegMaintRpts_Customers_whoId",
                table: "RegMaintRpts",
                column: "whoId",
                principalTable: "Customers",
                principalColumn: "Id");
        }
    }
}
