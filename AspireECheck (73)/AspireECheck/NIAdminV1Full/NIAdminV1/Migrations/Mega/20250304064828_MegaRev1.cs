using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIAdminV1.Migrations.Mega
{
    /// <inheritdoc />
    public partial class MegaRev1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "accessto",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nigroup = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    niright = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    code = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    hiddenflag = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    filler = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_accessto", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "accessto2",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nigroup = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    niright = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    code = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    hiddenflag = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    filler = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_accessto2", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "allbankdata",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    seqno = table.Column<int>(type: "int", nullable: false),
                    apserverip = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    bankid = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    bankname = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_allbankdata", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "allbankdata_backup",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    seqno = table.Column<int>(type: "int", nullable: false),
                    apserverip = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    bankid = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    bankname = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_allbankdata_backup", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "allbankdata_tp_tc",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    seqno = table.Column<int>(type: "int", nullable: false),
                    apserverip = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    bankid = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    bankname = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_allbankdata_tp_tc", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "apply",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    his_account = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    his_checkno = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    his_branch = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    his_course = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    his_amount = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    his_select = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    his_date = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    his_usr1 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    his_usr2 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    his_a1 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    his_a2 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    his_a3 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    his_a4 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    his_a5 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    his_a6 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_apply", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "bankid",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    bank_id = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    bank_namea = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    branch_namea = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    branch_nameb = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bankid", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "bankid2",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    bank_id = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    bank_name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bankid2", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "bkerd",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    erd_dn = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    erd_file = table.Column<int>(type: "int", nullable: true),
                    erd_time = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    erd_user = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    erd_version = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    erd_refcount = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    erd_nistatus = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    erd_beginstatus = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_filetrue = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    erd_filefalse = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    erd_a1 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a3 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a4 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a5 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a6 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a7 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a8 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a9 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a10 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_n1 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n2 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n3 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n4 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n5 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n6 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n7 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n8 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n9 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n10 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_a11 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a12 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a13 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a14 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a15 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a16 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a17 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a18 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a19 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a20 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_n11 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n12 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n13 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n14 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n15 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n16 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n17 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n18 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n19 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n20 = table.Column<decimal>(type: "decimal(15,0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bkerd", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "bkerd2",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    erd_dn = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    erd_file = table.Column<int>(type: "int", nullable: true),
                    erd_time = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    erd_user = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    erd_version = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    erd_refcount = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    erd_nistatus = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    erd_beginstatus = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_filetrue = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    erd_filefalse = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    erd_a1 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a3 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a4 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a5 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a6 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a7 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a8 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a9 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a10 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_n1 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n2 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n3 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n4 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n5 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n6 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n7 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n8 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n9 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n10 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_a11 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a12 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a13 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a14 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a15 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a16 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a17 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a18 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a19 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a20 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_n11 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n12 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n13 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n14 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n15 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n16 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n17 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n18 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n19 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n20 = table.Column<decimal>(type: "decimal(15,0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bkerd2", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "blacks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    accountno = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    message = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    status = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    time1 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    user1 = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    time2 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    user2 = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_blacks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "branch",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    branch_id = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                    branch_name = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: true),
                    res1 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    res2 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branch", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "branchcount",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    branch = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    item1 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item2 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item3 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item4 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item5 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item6 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item7 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item8 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item9 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item10 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item11 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item12 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item13 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item14 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item15 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item16 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item17 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item18 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item19 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item20 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item21 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item22 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item23 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item24 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item25 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item26 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item27 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item28 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item29 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item30 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item31 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item32 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item33 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item34 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item35 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item36 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item37 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item38 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item39 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item40 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item41 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item42 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item43 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item44 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item45 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item46 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item47 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item48 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item49 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item50 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item51 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item52 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item53 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item54 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item55 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item56 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item57 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item58 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item59 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item60 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item61 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item62 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item63 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item64 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item65 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item66 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item67 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item68 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item69 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item70 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item71 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item72 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item73 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item74 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item75 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item76 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item77 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item78 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item79 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item80 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item81 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item82 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item83 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item84 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item85 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item86 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item87 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item88 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item89 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item90 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item91 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item92 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item93 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item94 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item95 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item96 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item97 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item98 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item99 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item100 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item101 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item102 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item103 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item104 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item105 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item106 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item107 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item108 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item109 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item110 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item111 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item112 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item113 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item114 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item115 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item116 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item117 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item118 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item119 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item120 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item121 = table.Column<decimal>(type: "decimal(15,0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branchcount", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "branchcountlista",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    bankid = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    classtype1count = table.Column<int>(type: "int", nullable: true),
                    classtype2count = table.Column<int>(type: "int", nullable: true),
                    classtype3count = table.Column<int>(type: "int", nullable: true),
                    classtype4count = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branchcountlista", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "branchcountlistb",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    bankid = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    account = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    count = table.Column<int>(type: "int", nullable: true),
                    amount = table.Column<long>(type: "bigint", nullable: true),
                    classtype = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branchcountlistb", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "branchoutwards",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    branchid = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    batch = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    total = table.Column<long>(type: "bigint", nullable: false),
                    sum = table.Column<long>(type: "bigint", nullable: false),
                    date = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    type = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branchoutwards", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "brhmonth",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    brhdate = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    brhsum = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    brhbankid = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                    brhname = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    brhcount1 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    brhcount2 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    brhcount3 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_brhmonth", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "brhpreset",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    brhbankid = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    brhbankname = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    userx = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    namex = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    countx = table.Column<decimal>(type: "decimal(10,0)", nullable: true),
                    status = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_brhpreset", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "brhstatus",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    brhbankid = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    brhbankname = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    brhgroupid = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    workstatus = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    support = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    branch = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    branchno = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    brhbankidb = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: true),
                    stopwork = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    filler1 = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    filler2 = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    filler3 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    filler4 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    filler5 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    filler11 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    court_name = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_brhstatus", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "brhstatus_backup",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    brhbankid = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    brhbankname = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    brhgroupid = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    workstatus = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    support = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    branch = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    branchno = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    brhbankidb = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: true),
                    stopwork = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    filler1 = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    filler2 = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    filler3 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    filler4 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    filler5 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    filler11 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_brhstatus_backup", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "brhstatus_tc",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    brhbankid = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    brhbankname = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    brhgroupid = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    workstatus = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    support = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    branch = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    branchno = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    brhbankidb = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: true),
                    stopwork = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    filler1 = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    filler2 = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    filler3 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    filler4 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    filler5 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    filler11 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    court_name = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_brhstatus_tc", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "brhstatus_tp",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    brhbankid = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    brhbankname = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    brhgroupid = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    workstatus = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    support = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    branch = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    branchno = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    brhbankidb = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: true),
                    stopwork = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    filler1 = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    filler2 = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    filler3 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    filler4 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    filler5 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    filler11 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    court_name = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_brhstatus_tp", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "brhtally",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    brhdate = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    brhsum = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    brhbankid = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                    brhname = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    brhamte = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    brhuser = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    brhrechk = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    brhsum2 = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    brhsum3 = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_brhtally", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "cbkseal",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    slmainid = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: false),
                    nibranch = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: false),
                    nicount = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    nidate = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    nitime = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: true),
                    nioperator = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: true),
                    res1 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    res2 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    res3 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    res4 = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cbkseal", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "center_view",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    dbnum = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    cdate = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    cviw1 = table.Column<int>(type: "int", nullable: true),
                    cviw2 = table.Column<int>(type: "int", nullable: true),
                    cviw3 = table.Column<int>(type: "int", nullable: true),
                    cviw4 = table.Column<int>(type: "int", nullable: true),
                    cviw5 = table.Column<int>(type: "int", nullable: true),
                    cviw6 = table.Column<int>(type: "int", nullable: true),
                    cviw7 = table.Column<int>(type: "int", nullable: true),
                    cviw8 = table.Column<int>(type: "int", nullable: true),
                    cviw9 = table.Column<int>(type: "int", nullable: true),
                    cviw10 = table.Column<int>(type: "int", nullable: true),
                    cviw11 = table.Column<int>(type: "int", nullable: true),
                    cviw12 = table.Column<int>(type: "int", nullable: true),
                    cviw13 = table.Column<int>(type: "int", nullable: true),
                    cviw14 = table.Column<int>(type: "int", nullable: true),
                    cviw15 = table.Column<int>(type: "int", nullable: true),
                    cviw16 = table.Column<int>(type: "int", nullable: true),
                    cviw17 = table.Column<int>(type: "int", nullable: true),
                    cviw18 = table.Column<int>(type: "int", nullable: true),
                    cviw19 = table.Column<int>(type: "int", nullable: true),
                    cviw20 = table.Column<int>(type: "int", nullable: true),
                    cviw21 = table.Column<int>(type: "int", nullable: true),
                    cviw22 = table.Column<int>(type: "int", nullable: true),
                    cviw23 = table.Column<int>(type: "int", nullable: true),
                    cviw24 = table.Column<int>(type: "int", nullable: true),
                    cviw25 = table.Column<int>(type: "int", nullable: true),
                    cviw26 = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_center_view", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "check0d",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    erd_dn = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    erd_a1 = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    erd_a2 = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    erd_a5 = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    fill1 = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    fill2 = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    fill3 = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_check0d", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "check0d2",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    erd_dn = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    erd_a1 = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    erd_a2 = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    erd_a5 = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    fill1 = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    fill2 = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    fill3 = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_check0d2", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "checkcollector",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    batchid = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    branchid = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    stationid = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    operatorid = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    type = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    accountid = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    amount = table.Column<long>(type: "bigint", nullable: false),
                    date = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    time = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false),
                    total = table.Column<long>(type: "bigint", nullable: false),
                    sum = table.Column<long>(type: "bigint", nullable: false),
                    batch = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    scan = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    upload = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_checkcollector", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ck05_errorcode",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    seqno = table.Column<int>(type: "int", nullable: false),
                    code = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    message = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    groupa = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    groupb = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    groupc = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    reject = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rejectok = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    success = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    successok = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    groupg = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    grouph = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ck05_errorcode", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "companyid_mapping",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    code = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    name = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    assign_branch = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: true),
                    branch_ip = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    printcount = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    realbranchid = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    userconfigfile = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    nickcode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    limitipdata = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    zone = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: true),
                    seal_ip = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    seal_port = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: true),
                    ss_ip = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ss_port = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: true),
                    allowkeyinbrnach = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_companyid_mapping", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "config",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    dn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    prefetchsealspathurl = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    sealfetchid = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    setsealfetchpassword = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    maxaccountscached = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    sealaccountmappingmode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    downloadfifomaxsize = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    opendn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    regularinterval = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    regularintervalupload = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    httpfailedinterval = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    fieldlist = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    prefetchmode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    linkserver = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    backdepth = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    keyinorder = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    addform1 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    addform2 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    addform3 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    maxflushwait = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    matchmethod = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    verifynum = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    largeamtaudit = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    largeamt = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    systemstop = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    branchdotime = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    systemlogon = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ni349clock = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    brhrealdisplaytime = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    dayenddisplaytime = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    forcereject = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    forcereject1530 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    loginmode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    nichkfirstlogin = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ssopasswd = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_config", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "config2",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    dn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    prefetchsealspathurl = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    sealfetchid = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    setsealfetchpassword = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    maxaccountscached = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    sealaccountmappingmode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    downloadfifomaxsize = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    opendn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    regularinterval = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    regularintervalupload = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    httpfailedinterval = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    fieldlist = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    prefetchmode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    linkserver = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    backdepth = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    keyinorder = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    addform1 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    addform2 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    addform3 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    maxflushwait = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    matchmethod = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    verifynum = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    largeamtaudit = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    largeamt = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    systemstop = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    branchdotime = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    systemlogon = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ni349clock = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    brhrealdisplaytime = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    dayenddisplaytime = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    forcereject = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    forcereject1530 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    loginmode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_config2", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "convert1",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    fill1 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    fill2 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    fill3 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    fill4 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_convert1", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "convert2",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    fill1 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    fill2 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    fill3 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    fill4 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    fill5 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    fill6 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    fill7 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    fill8 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_convert2", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "convert4",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    fill1 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    fill2 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    fill3 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    fill4 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_convert4", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "court_errorcode",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    court_id = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    court_name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    court_addr = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    court_phone = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    police_id = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    zone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_court_errorcode", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "cusstatus_errorcode",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    seqno = table.Column<int>(type: "int", nullable: false),
                    code = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    message = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    groupa = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    groupb = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    groupc = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cusstatus_errorcode", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "dispatch",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    @object = table.Column<string>(name: "object", type: "nvarchar(20)", maxLength: 20, nullable: false),
                    node = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    cn = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ou = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    description = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dispatch", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "displaymessage",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    seqno = table.Column<int>(type: "int", nullable: false),
                    code = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    message = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_displaymessage", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "displaymessage_central",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    seqno = table.Column<int>(type: "int", nullable: false),
                    code = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    message = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_displaymessage_central", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "dvd1",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    fill_dn = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    fill_cabinet = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    fill_drawer = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    fill_path = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    fill_alias1 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    fill_alias2 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    fill_alias3 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    fill_alias4 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    fill_alias5 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    fill_alias6 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    fill_alias7 = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    fill_alias8 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    fill_alias9 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    fill_alias10 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dvd1", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "dvd2",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    dvd_cn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    dvd_dn = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    createdate = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    checknumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    checkaccountid = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    checkamount = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    t_image_path1 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    t_linkobject1 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    t_path1 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    t_image_path2 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    t_linkobject2 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    t_path2 = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    e_mail = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    dvd_alias1 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    dvd_alias2 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    dvd_alias3 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    dvd_alias4 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    dvd_alias5 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dvd2", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "dvdsql",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    sql_dn = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    sql_oid = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    sql_chk = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dvdsql", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "dvdthread",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    dvd_date = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    preset_status = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    burn_status = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    thread_status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    record_id = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    dvd_path = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    thread_1 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    thread_2 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    thread_3 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    thread_4 = table.Column<long>(type: "bigint", nullable: false),
                    thread_5 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dvdthread", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "echeck",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    checkd = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    billno = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    accountno = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    dued = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    currcod = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    amt = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    payeecertidno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    payeecertsbjcn = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    payeebkcod = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    payeeacctno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    payeeemail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    payeeonly = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    checktype = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    checkno = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    checktmplt = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    drwracctno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    payingbkcod = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    payingbkname = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    payingplace = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    payingbktel = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    drwr = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    checkcntycod = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    comment = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    txtimestamp = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    trnsfcheck = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    depcheck = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    trnbckcheck = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    cnclcheck = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    wdlcheck = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    discntcheck = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    cncldiscntcheck = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    wdpoinfo = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    cnclwdpoinfo = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    prsnclrginfo = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    paidinfo = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rtnckinfo = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    trnsfd1 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    trnsfecertsbjcn1 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    trnsfd2 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    trnsfecertsbjcn2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    trnsfd3 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    trnsfecertsbjcn3 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    depd = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    depbkcod = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    depacctno = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    trnbckd = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    cnclckd = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    wdld = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    wdpod = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    cnclwdpod = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    discntbkcod = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    discntd = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    dsgntdacctno = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    cncldiscntd = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    rno = table.Column<decimal>(type: "decimal(2,0)", nullable: true),
                    rejectno = table.Column<decimal>(type: "decimal(6,0)", nullable: true),
                    drwradr = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_echeck", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "erd",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    erd_dn = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    erd_file = table.Column<int>(type: "int", nullable: false),
                    erd_time = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    erd_user = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    erd_version = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    erd_refcount = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    erd_nistatus = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    erd_beginstatus = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_filetrue = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    erd_filefalse = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    erd_a1 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a3 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a4 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a5 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a6 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a7 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a8 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a9 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a10 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_n1 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n2 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n3 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n4 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n5 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n6 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n7 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n8 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n9 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n10 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_a11 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a12 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a13 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a14 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a15 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a16 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a17 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a18 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a19 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a20 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_n11 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n12 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n13 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n14 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n15 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n16 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n17 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n18 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n19 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n20 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_urlFront = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_urlBack = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erd", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "erd_temp",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    erd_dn = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    erd_file = table.Column<int>(type: "int", nullable: false),
                    erd_time = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    erd_user = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    erd_version = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    erd_refcount = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    erd_nistatus = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    erd_beginstatus = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    erd_filetrue = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    erd_filefalse = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    erd_a1 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a2 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a3 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a4 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a5 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a6 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a7 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a8 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a9 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a10 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_n1 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n2 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n3 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n4 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n5 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n6 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n7 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n8 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n9 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n10 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_a11 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a12 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a13 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a14 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a15 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a16 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a17 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a18 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a19 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a20 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_n11 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n12 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n13 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n14 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n15 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n16 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n17 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n18 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n19 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n20 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_urlFront = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_urlBack = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erd_temp", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "erd_temp2",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    erd_dn = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    erd_file = table.Column<int>(type: "int", nullable: false),
                    erd_time = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    erd_user = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    erd_version = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    erd_refcount = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    erd_nistatus = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    erd_beginstatus = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    erd_filetrue = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    erd_filefalse = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    erd_a1 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a2 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a3 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a4 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a5 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a6 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a7 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a8 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a9 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a10 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_n1 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n2 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n3 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n4 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n5 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n6 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n7 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n8 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n9 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n10 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_a11 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a12 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a13 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a14 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a15 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a16 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a17 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a18 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a19 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_a20 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    erd_n11 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n12 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n13 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n14 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n15 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n16 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n17 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n18 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n19 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n20 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_urlFront = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_urlBack = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erd_temp2", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "erd2",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    erd_dn = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    erd_file = table.Column<int>(type: "int", nullable: false),
                    erd_time = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    erd_user = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    erd_version = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    erd_refcount = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    erd_nistatus = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    erd_beginstatus = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_filetrue = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    erd_filefalse = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    erd_a1 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a3 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a4 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a5 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a6 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a7 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a8 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a9 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a10 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_n1 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n2 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n3 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n4 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n5 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n6 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n7 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n8 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n9 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n10 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_a11 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a12 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a13 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a14 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a15 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a16 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a17 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a18 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a19 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a20 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_n11 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n12 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n13 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n14 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n15 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n16 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n17 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n18 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n19 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n20 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_urlFront = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_urlBack = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erd2", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "erdsecond",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    erd_dn = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    erd_file = table.Column<int>(type: "int", nullable: false),
                    erd_time = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    erd_user = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    erd_version = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    erd_refcount = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    erd_nistatus = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    erd_beginstatus = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_filetrue = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    erd_filefalse = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    erd_a1 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a3 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a4 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a5 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a6 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a7 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a8 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a9 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a10 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_n1 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n2 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n3 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n4 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n5 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n6 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n7 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n8 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n9 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n10 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_a11 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a12 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a13 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a14 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a15 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a16 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a17 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a18 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a19 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a20 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_n11 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n12 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n13 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n14 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n15 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n16 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n17 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n18 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n19 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n20 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_urlFront = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_urlBack = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erdsecond", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "erdtest",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    erd_dn = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    erd_file = table.Column<int>(type: "int", nullable: false),
                    erd_time = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    erd_user = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    erd_version = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    erd_refcount = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    erd_nistatus = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    erd_beginstatus = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_filetrue = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    erd_filefalse = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    erd_a1 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a3 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a4 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a5 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a6 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a7 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a8 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a9 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a10 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_n1 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n2 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n3 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n4 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n5 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n6 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n7 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n8 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n9 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n10 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_a11 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a12 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a13 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a14 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a15 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a16 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a17 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a18 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a19 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a20 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_n11 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n12 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n13 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n14 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n15 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n16 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n17 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n18 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n19 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n20 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_urlFront = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_urlBack = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_erdtest", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "errorcode_mapping",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    optype = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    code = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    message = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    res1 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    res2 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    res3 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_errorcode_mapping", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "fill3",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    fill3_dn = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    fill3_time = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    fill3_user = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    fill3_alias1 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    fill3_alias2 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    fill3_alias3 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    fill3_alias4 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    fill3_alias5 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    fill3_alias6 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    fill3_alias7 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    fill3_alias8 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    fill3_alias9 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    fill3_alias10 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fill3", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "group_errorcode",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    seqno = table.Column<int>(type: "int", nullable: false),
                    code = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    message = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    reject = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rejectok = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    success = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    successok = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    groupa = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    groupb = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    groupc = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_group_errorcode", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "idstatus",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    idstatusId = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    a1 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    a2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    a3 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    a4 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    a5 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    a6 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    a7 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    a8 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    a9 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    a10 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    a11 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    a12 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    a13 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    a14 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    a15 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    a16 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    a17 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    a18 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    a19 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    a20 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    n1 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    n2 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    n3 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    n4 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    n5 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    n6 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    n7 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    n8 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    n9 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    n10 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    n11 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    n12 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    n13 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    n14 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    n15 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    n16 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    n17 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    n18 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    n19 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    n20 = table.Column<decimal>(type: "decimal(15,0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_idstatus", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ipmapgroup_errorcode",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    seqno = table.Column<int>(type: "int", nullable: false),
                    apserverip = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    groupno = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    dbserverip = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ipmapgroup_errorcode", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ipmapgroup1_errorcode",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    seqno = table.Column<int>(type: "int", nullable: false),
                    apserverip = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    groupno1 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    dbserverip = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ipmapgroup1_errorcode", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "jourtotlj",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    serial = table.Column<int>(type: "int", nullable: false),
                    slmainid = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    slsealno = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    slunique = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    recordid = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    slgroup = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    grule = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    optype = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    sluser = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    sludate = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    slutime = table.Column<string>(type: "nvarchar(18)", maxLength: 18, nullable: true),
                    pass = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    slpasser = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    slpdate = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    slptime = table.Column<string>(type: "nvarchar(18)", maxLength: 18, nullable: true),
                    nibranch = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    slimgtype = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    tag1 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    tagvalue1 = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    tag2 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    tagvalue2 = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    tag3 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    tagvalue3 = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    tag4 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    tagvalue4 = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    remark = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    res1 = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    res2 = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    res3 = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    res4 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    res5 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    res6 = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_jourtotlj", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ldap",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    erd_dn = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    status = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: true),
                    vm_dn = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    lktime = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    lkuser = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    hashcode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    vm_sdn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    tr_code = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    itemcode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    erd_a1 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a3 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a4 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a9 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_n1 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n3 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n5 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    sendbank = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    erd_n17 = table.Column<decimal>(type: "decimal(15,0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ldap", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ldap_temp",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    erd_dn = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    status = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: true),
                    vm_dn = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    lktime = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    lkuser = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    hashcode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    vm_sdn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    tr_code = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    itemcode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    erd_a1 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a3 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a4 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a9 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_n1 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n3 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n5 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    sendbank = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    erd_n17 = table.Column<decimal>(type: "decimal(15,0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ldap_temp", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ldapsecond",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    erd_dn = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    status = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: true),
                    vm_dn = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    lktime = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    lkuser = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    hashcode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    vm_sdn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ldapsecond", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ldapvalue",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    dn = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    attributename = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    attributevalue = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ldapvalue", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "link",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    mainid = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    link_id = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    link_real = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    link_control = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    link_date = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    link_time = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    nicheck = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    lastupd = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    res1 = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    res2 = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_link", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "micr_temp",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    dn = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    acc = table.Column<string>(type: "nvarchar(11)", maxLength: 11, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_micr_temp", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "mrdf",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    seqno = table.Column<int>(type: "int", nullable: false),
                    mrdf_acc_id_no = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_txn_date = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_acc_code = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_bill_no_mark = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_bill_no = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_txn_amt = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_bal = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_od_limit = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_de_rec_no = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_non_tr_code = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_rel_ac_no = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_tel_no = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_sub_no = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_send_bank = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_chn_id_code = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_cust_status = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_echk_memo = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_bu = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_voi_flag = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_bkpay_flag = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_char_code = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_item_code = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_filler = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    jkid = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_real_amt = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    txnflag = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pre_trcode = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    norflag = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rejectflag = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    reserve1 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    reserve2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    reserve3 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_filler2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_mrdf", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "mrdf_temp",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    seqno = table.Column<int>(type: "int", nullable: false),
                    mrdf_acc_id_no = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_txn_date = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_acc_code = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_bill_no_mark = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_bill_no = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_txn_amt = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_bal = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_od_limit = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_de_rec_no = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_non_tr_code = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_rel_ac_no = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_tel_no = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_sub_no = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_send_bank = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_chn_id_code = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_cust_status = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_echk_memo = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_bu = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_voi_flag = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_bkpay_flag = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_char_code = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_item_code = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_filler = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    jkid = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_real_amt = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    txnflag = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pre_trcode = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    norflag = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rejectflag = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    reserve1 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    reserve2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    reserve3 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_filler2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_mrdf_temp", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "mrdf2",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    seqno = table.Column<int>(type: "int", nullable: false),
                    mrdf_acc_id_no = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_txn_date = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_acc_code = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_bill_no_mark = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_bill_no = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_txn_amt = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_bal = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_od_limit = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_de_rec_no = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_non_tr_code = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_rel_ac_no = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_tel_no = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_sub_no = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_send_bank = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_chn_id_code = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_cust_status = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_echk_memo = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_bu = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_voi_flag = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_bkpay_flag = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_char_code = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_item_code = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_filler = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    jkid = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_real_amt = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    txnflag = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pre_trcode = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    norflag = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rejectflag = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    reserve1 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    reserve2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    reserve3 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_filler2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_mrdf2", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "mrdfsecond",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    seqno = table.Column<int>(type: "int", nullable: false),
                    mrdf_acc_id_no = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_txn_date = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_acc_code = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_bill_no_mark = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_bill_no = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_txn_amt = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    mrdf_bal = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    mrdf_od_limit = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    mrdf_de_rec_no = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_non_tr_code = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_rel_ac_no = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_tel_no = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_sub_no = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_send_bank = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_chn_id_code = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_cust_status = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_echk_memo = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_bu = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_voi_flag = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_bkpay_flag = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_char_code = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_item_code = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_filler = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    jkid = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_real_amt = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    txnflag = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pre_trcode = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    norflag = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rejectflag = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    reserve1 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    reserve2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    reserve3 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_mrdfsecond", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "mycount",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    mycount100 = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_mycount", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "nigroup",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nirole = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    nigroup = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    hiddenflag = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    managernirole = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    res1 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    res2 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_nigroup", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "nigroup2",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nirole = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    nigroup = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    hiddenflag = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    managernirole = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    res1 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    res2 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_nigroup2", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "niusers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    uid = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    upass = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    uallowed = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ucontrol = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true),
                    urel = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    umacro = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    udate = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    ustatus = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    utime = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    businesscode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    companycode = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    uname = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ugroup = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    clientip = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: true),
                    ubuild = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    initials = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    niloginerrortimes = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    nichklogindate = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    nichksuspendstatus = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    nichgpassdate = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    nichgpasslist = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    niapprovestatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    niapprovedata = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    res1 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    res2 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    res3 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    res4 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    res5 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    sealcode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    msealcode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    mbusinesscode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    zone = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: true),
                    seal_ip = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    seal_port = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: true),
                    ss_ip = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ss_port = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: true),
                    allowkeyinbranch = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_niusers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "packageno",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nidate = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    niremarks1 = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    niremarks2 = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    niremarks3 = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    niremarks4 = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ckusr = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_packageno", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "pagea",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    p_date = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    p_chkno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    p_sum = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    p_resum = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    p_total = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    p_tiou = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: false),
                    p_start = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    p_end = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    p_losno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    p_lossum = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    p_ckusr = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pagea", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "perpetualcalender",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    year = table.Column<decimal>(type: "decimal(4,0)", nullable: false),
                    month = table.Column<decimal>(type: "decimal(2,0)", nullable: false),
                    day = table.Column<decimal>(type: "decimal(2,0)", nullable: false),
                    dayofweek = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    dayoff = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_perpetualcalender", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "pg_largeobject",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    loid = table.Column<int>(type: "int", nullable: false),
                    data = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    tag = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pg_largeobject", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "pg_largeobject2",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    loid = table.Column<int>(type: "int", nullable: false),
                    pageno = table.Column<int>(type: "int", nullable: false),
                    data = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pg_largeobject2", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "pg_mon",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    pg_serial = table.Column<int>(type: "int", nullable: false),
                    pg_name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    pg_type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    pre_run_time = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    last_run_time = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    run_user = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    msg_type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    msg_id = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    msg_note = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pg_status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    remark1 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    res1 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    res2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    res3 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    res4 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    res5 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pg_mon", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "processstatus",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    processstatusId = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    name = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    processstatus = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_processstatus", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "prop",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nitype = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    nitypename = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    nitypevalue = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    niglob = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_prop", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "reject_errorcode",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    seqno = table.Column<int>(type: "int", nullable: false),
                    code = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    message = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    groupa = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    groupb = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    groupc = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    groupg = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    grouph = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reject_errorcode", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "report",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    type = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    mode = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    reportId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    uno = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    address = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    notifier = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    claimant = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    phone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    email = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    address2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    phone2 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    extension = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    agent = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    money1 = table.Column<string>(type: "nvarchar(13)", maxLength: 13, nullable: true),
                    mtext4 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mtext5 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    money2 = table.Column<string>(type: "nvarchar(13)", maxLength: 13, nullable: true),
                    mtext6 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mtext7 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    date1 = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: true),
                    mtext1 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    date2 = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: true),
                    mtext2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mtext3 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    file0 = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    file1 = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    file2 = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    file3 = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    file4 = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    zone = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    fax = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    occupation = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    rocdate = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: true),
                    lawsuit = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    file5 = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    file6 = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    file7 = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    file8 = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    file9 = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    lostdate1 = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    losttime1 = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    lostdate2 = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    losttime2 = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    bankid1 = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    bankid2 = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    lostdate3 = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_report", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "rerd",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    rerd_user = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    rerd_dn = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rerd_a1 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    rerd_a2 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    rerd_n1 = table.Column<decimal>(type: "decimal(10,0)", nullable: true),
                    status = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rerd", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "sbkseal",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    slmainid = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: false),
                    nibranch = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: false),
                    nicount = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    nidate = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    nitime = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: true),
                    nioperator = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: true),
                    res1 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    res2 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    res3 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    res4 = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sbkseal", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "sealerr",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nidate = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    niname = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    nitype = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    account = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    checkno = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    msg1 = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    msg2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sealerr", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "sealupdate",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nidate = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    niaccount = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    niremarks1 = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    niremarks2 = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    niremarks3 = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sealupdate", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "serialno",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nidate = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    niremarks1 = table.Column<decimal>(type: "decimal(11,0)", nullable: false),
                    niremarks2 = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    niremarks3 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_serialno", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "server",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ap_server_ip = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    ap_server_status = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    iips_1 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    iips_2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    iips_3 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    iips_4 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    iips_5 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    s_status = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    online_1 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    online_2 = table.Column<decimal>(type: "decimal(15,0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_server", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "smslog",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    niprogramdn = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    nidate = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    niusername = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    niremarks1 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    niremarks2 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    niremarks3 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    niremarks4 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    niremarks5 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    niremarks6 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    nicheck = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_smslog", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "smslogbkup",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    niserial = table.Column<int>(type: "int", nullable: false),
                    niprogramdn = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    nidate = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    niusername = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    niremarks1 = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    niremarks2 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    niremarks3 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    niremarks4 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    niremarks5 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    nicheck = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_smslogbkup", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "smslogtest",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    niserial = table.Column<int>(type: "int", nullable: false),
                    niprogramdn = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    nidate = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    niusername = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    niremarks1 = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    niremarks2 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    niremarks3 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    niremarks4 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    niremarks5 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    nicheck = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_smslogtest", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "smstmf",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    sfdnname = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    sfcrtime = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    sfcruser = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    sfstatus = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    sflktime = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    sflkuser = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    sfversion = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    sfhscode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    sfseckey = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    sfstamp = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    sfresfd1 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    sfresfd2 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    sfresfd3 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    sfresfd4 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_smstmf", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "smstmh",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    sfdnname = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    sfortime = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    sforuser = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    sfstatus = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    sfuptime = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    sfupuser = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    sfversion = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    sfhscode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    sfseckey = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    sfstamp = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    sfresfd1 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    sfresfd2 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    sfresfd3 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    sfresfd4 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_smstmh", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "smstmhtest",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    sfdnname = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    sfortime = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    sforuser = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    sfstatus = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    sfuptime = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    sfupuser = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    sfversion = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    sfhscode = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    sfseckey = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    sfstamp = table.Column<int>(type: "int", nullable: true),
                    sfresfd1 = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    sfresfd2 = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    sfresfd3 = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    sfresfd4 = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_smstmhtest", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "success_errorcode",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    seqno = table.Column<int>(type: "int", nullable: false),
                    code = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    message = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    groupa = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    groupb = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    groupc = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    groupd = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    groupg = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    grouph = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_success_errorcode", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "temp_in_bkerd",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    erd_dn = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    erd_file = table.Column<int>(type: "int", nullable: true),
                    erd_time = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    erd_user = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    erd_version = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    erd_refcount = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    erd_nistatus = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    erd_beginstatus = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_filetrue = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    erd_filefalse = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    erd_a1 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a3 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a4 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a5 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a6 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a7 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a8 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a9 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a10 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_n1 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n2 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n3 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n4 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n5 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n6 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n7 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n8 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n9 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n10 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_a11 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a12 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a13 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a14 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a15 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a16 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a17 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a18 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a19 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_a20 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    erd_n11 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n12 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n13 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n14 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n15 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n16 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n17 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n18 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n19 = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    erd_n20 = table.Column<decimal>(type: "decimal(15,0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_temp_in_bkerd", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "total",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    mainid = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    link_id = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    total_real = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    total_control = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    total_date = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    total_time = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    nicheck = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    lastupd = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    res1 = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    res2 = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_total", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "user",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    seqno = table.Column<int>(type: "int", nullable: false),
                    userId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    passwd = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    name = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    builder = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    level = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    group = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "user_branch",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    userid = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    username = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    branchid = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: true),
                    branchname = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    tempwork = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_branch", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "user_branch_backup",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    userid = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    username = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    branchid = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: true),
                    branchname = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    tempwork = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_branch_backup", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "user_branch_tc",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    userid = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    username = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    branchid = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: true),
                    branchname = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    tempwork = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_branch_tc", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "user_branch_tp",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    userid = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    username = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    branchid = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: true),
                    branchname = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    tempwork = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_branch_tp", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "usercheckconfig",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nichkpassdate = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: true),
                    nichkpromptpassdate = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: true),
                    nichkpasslength = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    nichkerrorpasstimes = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    nichknewpasschecktimes = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    nichkpasscom = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    nichkfirstlogin = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    doorsill = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    nichkmixvalue = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    nichknousedate = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    nichksuspend = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    nichkspacepass = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    ssopasswd = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    nichkuserinpass = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    niquerytimeafter = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    niquerytimebefore = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_usercheckconfig", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "userlog",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    niserial = table.Column<int>(type: "int", nullable: false),
                    niprogramdn = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    nidate = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    niusername = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    niremarks1 = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    niremarks2 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    niremarks3 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    niremarks4 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    niremarks5 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    nicheck = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    nisec = table.Column<bool>(type: "bit", nullable: true),
                    nidata = table.Column<int>(type: "int", nullable: true),
                    niremarks6 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    niremarks7 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    niremarks8 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    niremarks9 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    niremarks10 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_userlog", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "vab",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    mrdf_acc_no = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    mrdf_tel_no = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    txn_mr_amt = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    txn_amt = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ivr_date = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    ivr_time = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ivr_flg = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ivr_response = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    mrdf_bu = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    reserve = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_vab", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "work_branch",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    wkdate = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    userid = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    username = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    itemname = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    item1 = table.Column<decimal>(type: "decimal(5,0)", nullable: true),
                    item2 = table.Column<decimal>(type: "decimal(5,0)", nullable: true),
                    item3 = table.Column<decimal>(type: "decimal(5,0)", nullable: true),
                    item4 = table.Column<decimal>(type: "decimal(5,0)", nullable: true),
                    item5 = table.Column<decimal>(type: "decimal(5,0)", nullable: true),
                    item6 = table.Column<decimal>(type: "decimal(5,0)", nullable: true),
                    item7 = table.Column<decimal>(type: "decimal(5,0)", nullable: true),
                    item8 = table.Column<decimal>(type: "decimal(5,0)", nullable: true),
                    total = table.Column<decimal>(type: "decimal(10,0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_work_branch", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "work_month",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    wkdate = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    userid = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    username = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    manual = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    seal = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    item = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    checkno = table.Column<decimal>(type: "decimal(15,0)", nullable: true),
                    total = table.Column<decimal>(type: "decimal(15,0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_work_month", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "xerror",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nidate = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    niname = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    nitype = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    account = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    checkno = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    msg1 = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    msg2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_xerror", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "zt_checkop",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    pk_session = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    pk_ident = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    f_value = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    filler1 = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_zt_checkop", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "zt_dohf",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ckno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    clno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rbank = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rrdt = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    chtype = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    amt = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rtype = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pbank = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rres = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rresnotw = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    type = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pid = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    zt_dohfId = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    brd = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pclno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ouco = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    nmark = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    note = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ownerbankid = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    otherstatus = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    deadline = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    cntname = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    compownername = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    address = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    jkid = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    proctime = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    procstatus = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    delmark = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    filler1 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    filler2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pbankname = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    branch_done = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_zt_dohf", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "zt_dohf2",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ckno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    clno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rbank = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rrdt = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    chtype = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    amt = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rtype = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pbank = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rres = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rresnotw = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    type = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pid = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    zt_dohf2Id = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    brd = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pclno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ouco = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    nmark = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    note = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ownerbankid = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    otherstatus = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    deadline = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    cntname = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    compownername = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    address = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    jkid = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    proctime = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    procstatus = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    delmark = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    filler1 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    filler2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pbankname = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    branch_done = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_zt_dohf2", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "zt_dohf4",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ckno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    clno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rbank = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rrdt = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    chtype = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    amt = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rtype = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pbank = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rres = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rresnotw = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    type = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pid = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    zt_dohf4Id = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    brd = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pclno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ouco = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    nmark = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    note = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ownerbankid = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    otherstatus = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    deadline = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    cntname = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    compownername = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    address = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    jkid = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    proctime = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    procstatus = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    delmark = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    filler1 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    filler2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pbankname = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    branch_done = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_zt_dohf4", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "zt_dohf94",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ckno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    clno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rbank = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rrdt = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    chtype = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    amt = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rtype = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pbank = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rres = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rresnotw = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    type = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pid = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    zt_dohf94Id = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    brd = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pclno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ouco = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    nmark = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    note = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ownerbankid = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    otherstatus = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    deadline = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    cntname = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    compownername = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    address = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    jkid = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    proctime = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    procstatus = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    delmark = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    filler1 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    filler2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pbankname = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    branch_done = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_zt_dohf94", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "zt_dohfbk",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ckno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    clno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    rbank = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rrdt = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    chtype = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    amt = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    rtype = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pbank = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rres = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rresnotw = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    type = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pid = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    zt_dohfbkId = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    brd = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pclno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ouco = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    nmark = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    note = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ownerbankid = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    otherstatus = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    deadline = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    cntname = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    compownername = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    address = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    jkid = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    proctime = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    procstatus = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    delmark = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    filler1 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    filler2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pbankname = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    branch_done = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_zt_dohfbk", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "zt_dohflog",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ckno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    clno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    rbank = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rrdt = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    chtype = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    amt = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    rtype = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pbank = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rres = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    rresnotw = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    type = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pid = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    zt_dohflogId = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    brd = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pclno = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ouco = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    nmark = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    note = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ownerbankid = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    otherstatus = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    deadline = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    cntname = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    compownername = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    address = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    jkid = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    proctime = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    procstatus = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    delmark = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    filler1 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    filler2 = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    pbankname = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    branch_done = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_zt_dohflog", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "accessto");

            migrationBuilder.DropTable(
                name: "accessto2");

            migrationBuilder.DropTable(
                name: "allbankdata");

            migrationBuilder.DropTable(
                name: "allbankdata_backup");

            migrationBuilder.DropTable(
                name: "allbankdata_tp_tc");

            migrationBuilder.DropTable(
                name: "apply");

            migrationBuilder.DropTable(
                name: "bankid");

            migrationBuilder.DropTable(
                name: "bankid2");

            migrationBuilder.DropTable(
                name: "bkerd");

            migrationBuilder.DropTable(
                name: "bkerd2");

            migrationBuilder.DropTable(
                name: "blacks");

            migrationBuilder.DropTable(
                name: "branch");

            migrationBuilder.DropTable(
                name: "branchcount");

            migrationBuilder.DropTable(
                name: "branchcountlista");

            migrationBuilder.DropTable(
                name: "branchcountlistb");

            migrationBuilder.DropTable(
                name: "branchoutwards");

            migrationBuilder.DropTable(
                name: "brhmonth");

            migrationBuilder.DropTable(
                name: "brhpreset");

            migrationBuilder.DropTable(
                name: "brhstatus");

            migrationBuilder.DropTable(
                name: "brhstatus_backup");

            migrationBuilder.DropTable(
                name: "brhstatus_tc");

            migrationBuilder.DropTable(
                name: "brhstatus_tp");

            migrationBuilder.DropTable(
                name: "brhtally");

            migrationBuilder.DropTable(
                name: "cbkseal");

            migrationBuilder.DropTable(
                name: "center_view");

            migrationBuilder.DropTable(
                name: "check0d");

            migrationBuilder.DropTable(
                name: "check0d2");

            migrationBuilder.DropTable(
                name: "checkcollector");

            migrationBuilder.DropTable(
                name: "ck05_errorcode");

            migrationBuilder.DropTable(
                name: "companyid_mapping");

            migrationBuilder.DropTable(
                name: "config");

            migrationBuilder.DropTable(
                name: "config2");

            migrationBuilder.DropTable(
                name: "convert1");

            migrationBuilder.DropTable(
                name: "convert2");

            migrationBuilder.DropTable(
                name: "convert4");

            migrationBuilder.DropTable(
                name: "court_errorcode");

            migrationBuilder.DropTable(
                name: "cusstatus_errorcode");

            migrationBuilder.DropTable(
                name: "dispatch");

            migrationBuilder.DropTable(
                name: "displaymessage");

            migrationBuilder.DropTable(
                name: "displaymessage_central");

            migrationBuilder.DropTable(
                name: "dvd1");

            migrationBuilder.DropTable(
                name: "dvd2");

            migrationBuilder.DropTable(
                name: "dvdsql");

            migrationBuilder.DropTable(
                name: "dvdthread");

            migrationBuilder.DropTable(
                name: "echeck");

            migrationBuilder.DropTable(
                name: "erd");

            migrationBuilder.DropTable(
                name: "erd_temp");

            migrationBuilder.DropTable(
                name: "erd_temp2");

            migrationBuilder.DropTable(
                name: "erd2");

            migrationBuilder.DropTable(
                name: "erdsecond");

            migrationBuilder.DropTable(
                name: "erdtest");

            migrationBuilder.DropTable(
                name: "errorcode_mapping");

            migrationBuilder.DropTable(
                name: "fill3");

            migrationBuilder.DropTable(
                name: "group_errorcode");

            migrationBuilder.DropTable(
                name: "idstatus");

            migrationBuilder.DropTable(
                name: "ipmapgroup_errorcode");

            migrationBuilder.DropTable(
                name: "ipmapgroup1_errorcode");

            migrationBuilder.DropTable(
                name: "jourtotlj");

            migrationBuilder.DropTable(
                name: "ldap");

            migrationBuilder.DropTable(
                name: "ldap_temp");

            migrationBuilder.DropTable(
                name: "ldapsecond");

            migrationBuilder.DropTable(
                name: "ldapvalue");

            migrationBuilder.DropTable(
                name: "link");

            migrationBuilder.DropTable(
                name: "micr_temp");

            migrationBuilder.DropTable(
                name: "mrdf");

            migrationBuilder.DropTable(
                name: "mrdf_temp");

            migrationBuilder.DropTable(
                name: "mrdf2");

            migrationBuilder.DropTable(
                name: "mrdfsecond");

            migrationBuilder.DropTable(
                name: "mycount");

            migrationBuilder.DropTable(
                name: "nigroup");

            migrationBuilder.DropTable(
                name: "nigroup2");

            migrationBuilder.DropTable(
                name: "niusers");

            migrationBuilder.DropTable(
                name: "packageno");

            migrationBuilder.DropTable(
                name: "pagea");

            migrationBuilder.DropTable(
                name: "perpetualcalender");

            migrationBuilder.DropTable(
                name: "pg_largeobject");

            migrationBuilder.DropTable(
                name: "pg_largeobject2");

            migrationBuilder.DropTable(
                name: "pg_mon");

            migrationBuilder.DropTable(
                name: "processstatus");

            migrationBuilder.DropTable(
                name: "prop");

            migrationBuilder.DropTable(
                name: "reject_errorcode");

            migrationBuilder.DropTable(
                name: "report");

            migrationBuilder.DropTable(
                name: "rerd");

            migrationBuilder.DropTable(
                name: "sbkseal");

            migrationBuilder.DropTable(
                name: "sealerr");

            migrationBuilder.DropTable(
                name: "sealupdate");

            migrationBuilder.DropTable(
                name: "serialno");

            migrationBuilder.DropTable(
                name: "server");

            migrationBuilder.DropTable(
                name: "smslog");

            migrationBuilder.DropTable(
                name: "smslogbkup");

            migrationBuilder.DropTable(
                name: "smslogtest");

            migrationBuilder.DropTable(
                name: "smstmf");

            migrationBuilder.DropTable(
                name: "smstmh");

            migrationBuilder.DropTable(
                name: "smstmhtest");

            migrationBuilder.DropTable(
                name: "success_errorcode");

            migrationBuilder.DropTable(
                name: "temp_in_bkerd");

            migrationBuilder.DropTable(
                name: "total");

            migrationBuilder.DropTable(
                name: "user");

            migrationBuilder.DropTable(
                name: "user_branch");

            migrationBuilder.DropTable(
                name: "user_branch_backup");

            migrationBuilder.DropTable(
                name: "user_branch_tc");

            migrationBuilder.DropTable(
                name: "user_branch_tp");

            migrationBuilder.DropTable(
                name: "usercheckconfig");

            migrationBuilder.DropTable(
                name: "userlog");

            migrationBuilder.DropTable(
                name: "vab");

            migrationBuilder.DropTable(
                name: "work_branch");

            migrationBuilder.DropTable(
                name: "work_month");

            migrationBuilder.DropTable(
                name: "xerror");

            migrationBuilder.DropTable(
                name: "zt_checkop");

            migrationBuilder.DropTable(
                name: "zt_dohf");

            migrationBuilder.DropTable(
                name: "zt_dohf2");

            migrationBuilder.DropTable(
                name: "zt_dohf4");

            migrationBuilder.DropTable(
                name: "zt_dohf94");

            migrationBuilder.DropTable(
                name: "zt_dohfbk");

            migrationBuilder.DropTable(
                name: "zt_dohflog");
        }
    }
}
