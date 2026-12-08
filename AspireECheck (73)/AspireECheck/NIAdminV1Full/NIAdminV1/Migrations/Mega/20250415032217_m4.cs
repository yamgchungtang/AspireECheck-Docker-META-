using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIAdminV1.Migrations.Mega
{
    /// <inheritdoc />
    public partial class m4 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_pg_largeobject",
                table: "pg_largeobject");

            migrationBuilder.DropColumn(
                name: "Id",
                table: "pg_largeobject");

            migrationBuilder.AlterColumn<int>(
                name: "loid",
                table: "pg_largeobject",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int")
                .Annotation("SqlServer:Identity", "1, 1");

            migrationBuilder.AddPrimaryKey(
                name: "PK_pg_largeobject",
                table: "pg_largeobject",
                column: "loid");

            migrationBuilder.CreateIndex(
                name: "IX_ZtDohf_Delmark",
                table: "zt_dohf",
                column: "delmark");

            migrationBuilder.CreateIndex(
                name: "IX_ZtDohf_Rres",
                table: "zt_dohf",
                column: "rres");

            migrationBuilder.CreateIndex(
                name: "IX_Mrdf_MrdfBillNo_MrdfAccIdNo",
                table: "mrdf",
                columns: new[] { "mrdf_bill_no", "mrdf_acc_id_no" });

            migrationBuilder.CreateIndex(
                name: "IX_Ldap_ErdDn",
                table: "ldap",
                column: "erd_dn");

            migrationBuilder.CreateIndex(
                name: "IX_Ldap_VmSdn",
                table: "ldap",
                column: "vm_sdn");

            migrationBuilder.CreateIndex(
                name: "IX_Erd_ErdA1_ErdA2",
                table: "erd",
                columns: new[] { "erd_a1", "erd_a2" });

            migrationBuilder.CreateIndex(
                name: "IX_Erd_ErdDn",
                table: "erd",
                column: "erd_dn");

            migrationBuilder.CreateIndex(
                name: "IX_Erd_ErdN5",
                table: "erd",
                column: "erd_n5");

            migrationBuilder.CreateIndex(
                name: "IX_Brhstatus_Brhbankid",
                table: "brhstatus",
                column: "brhbankid");

            migrationBuilder.CreateIndex(
                name: "IX_Brhstatus_Workstatus",
                table: "brhstatus",
                column: "workstatus");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ZtDohf_Delmark",
                table: "zt_dohf");

            migrationBuilder.DropIndex(
                name: "IX_ZtDohf_Rres",
                table: "zt_dohf");

            migrationBuilder.DropPrimaryKey(
                name: "PK_pg_largeobject",
                table: "pg_largeobject");

            migrationBuilder.DropIndex(
                name: "IX_Mrdf_MrdfBillNo_MrdfAccIdNo",
                table: "mrdf");

            migrationBuilder.DropIndex(
                name: "IX_Ldap_ErdDn",
                table: "ldap");

            migrationBuilder.DropIndex(
                name: "IX_Ldap_VmSdn",
                table: "ldap");

            migrationBuilder.DropIndex(
                name: "IX_Erd_ErdA1_ErdA2",
                table: "erd");

            migrationBuilder.DropIndex(
                name: "IX_Erd_ErdDn",
                table: "erd");

            migrationBuilder.DropIndex(
                name: "IX_Erd_ErdN5",
                table: "erd");

            migrationBuilder.DropIndex(
                name: "IX_Brhstatus_Brhbankid",
                table: "brhstatus");

            migrationBuilder.DropIndex(
                name: "IX_Brhstatus_Workstatus",
                table: "brhstatus");

            migrationBuilder.AlterColumn<int>(
                name: "loid",
                table: "pg_largeobject",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int")
                .OldAnnotation("SqlServer:Identity", "1, 1");

            migrationBuilder.AddColumn<int>(
                name: "Id",
                table: "pg_largeobject",
                type: "int",
                nullable: false,
                defaultValue: 0)
                .Annotation("SqlServer:Identity", "1, 1");

            migrationBuilder.AddPrimaryKey(
                name: "PK_pg_largeobject",
                table: "pg_largeobject",
                column: "Id");
        }
    }
}
