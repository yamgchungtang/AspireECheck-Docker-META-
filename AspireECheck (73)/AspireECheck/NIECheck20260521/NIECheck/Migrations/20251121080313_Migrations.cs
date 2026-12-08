using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace NIECheck.Migrations
{
    /// <inheritdoc />
    public partial class Migrations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    uid = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    upass = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    uallowed = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ucontrol = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true),
                    urel = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    umacro = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    udate = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    ustatus = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    utime = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: true),
                    sealcode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    msealcode = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                    businesscode = table.Column<string>(type: "nvarchar(1024)", maxLength: 1024, nullable: true),
                    mbusinesscode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    companycode = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    uname = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ugroup = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    clientip = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: true),
                    ubuild = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    initials = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    niLoginErrorTimes = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    niChkLoginDate = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    niChkSuspendStatus = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    niChgPassDate = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    niChgPassList = table.Column<string>(type: "nvarchar(1024)", maxLength: 1024, nullable: true),
                    niApproveStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    niApproveData = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    res1 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    res2 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    res3 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    res4 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    res5 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    lastWorkDate = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    RefreshToken = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RefreshTokenExpiryTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BankInfoDBs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    MobileIP = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    WebIP = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    OtherIP = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankInfoDBs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CheckInfoDBs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IssueDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    prsnClrgD = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    txType3_1 = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    txType1_1 = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    RowRevision = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    checkNo = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    checkstatus = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    drwrAcctNo = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    drwr = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    drwrID = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    payingBkCod = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    checkD = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    currCod = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    amt = table.Column<int>(type: "int", maxLength: 10, nullable: false),
                    checkType = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    chTmplt = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: false),
                    payeeBkCod = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    payeeAcctInfo = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    payeeOnly = table.Column<bool>(type: "bit", nullable: false),
                    payingPlace = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                    payingBkName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    payingBkTel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    trnsfDate = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    endorser = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    endorsID = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    assignID = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    payeeNo = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    payeeIdNo = table.Column<string>(type: "nvarchar(534)", maxLength: 534, nullable: false),
                    userSigValue = table.Column<string>(type: "nvarchar(344)", maxLength: 344, nullable: false),
                    endrserSigValue = table.Column<string>(type: "nvarchar(344)", maxLength: 344, nullable: false),
                    bankSigValue = table.Column<string>(type: "nvarchar(344)", maxLength: 344, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CheckInfoDBs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ControllerTrace",
                columns: table => new
                {
                    ControllerTraceId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ControllerName = table.Column<string>(type: "nvarchar(75)", maxLength: 75, nullable: true),
                    ActionName = table.Column<string>(type: "nvarchar(75)", maxLength: 75, nullable: true),
                    RouteName = table.Column<string>(type: "nvarchar(75)", maxLength: 75, nullable: true),
                    P_Name = table.Column<string>(type: "nvarchar(75)", maxLength: 75, nullable: true),
                    P_IsAuthenticated = table.Column<bool>(type: "bit", nullable: true),
                    Index1 = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    Index2 = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    Req_Path = table.Column<string>(type: "nvarchar(75)", maxLength: 75, nullable: true),
                    Req_Query = table.Column<string>(type: "nvarchar(75)", maxLength: 75, nullable: true),
                    Req_Protocal = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: true),
                    Req_Timestamp = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Req_LocalIP = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Req_LocalPort = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Req_RemoteIP = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Req_RemotePort = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Req_Method = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: true),
                    Req_Scheme = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: true),
                    Req_ContentType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Res_Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Res_Note = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ControllerTrace", x => x.ControllerTraceId);
                });

            migrationBuilder.CreateTable(
                name: "NIDictionary",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Volumn = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Key = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RowRevision = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NIDictionary", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SignedDataMsgDBs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    sourceID = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    destID = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    txNo = table.Column<string>(type: "nvarchar(36)", maxLength: 36, nullable: false),
                    time = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: false),
                    flagType = table.Column<bool>(type: "bit", nullable: false),
                    msgJsonRequest = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    msgJsonReply = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RequestDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReplyDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    msgCode = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RowRevision = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SignedDataMsgDBs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AliasDBs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    BankInfoDBId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AliasDBs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AliasDBs_BankInfoDBs_BankInfoDBId",
                        column: x => x.BankInfoDBId,
                        principalTable: "BankInfoDBs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BondDBs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProofSubmitDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CheckInfoDBId = table.Column<long>(type: "bigint", nullable: false),
                    tender = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    tenderingCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    tenderingID = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    announceNum = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BondDBs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BondDBs_CheckInfoDBs_CheckInfoDBId",
                        column: x => x.CheckInfoDBId,
                        principalTable: "CheckInfoDBs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EndorsementDBs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EndorseDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CheckInfoDBId = table.Column<long>(type: "bigint", nullable: false),
                    endorser = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    enendorsID = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    endorseBank = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    endorseAcct = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EndorsementDBs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EndorsementDBs_CheckInfoDBs_CheckInfoDBId",
                        column: x => x.CheckInfoDBId,
                        principalTable: "CheckInfoDBs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EndorsementExtendedDBs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EndorseExtendedDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CheckInfoDBId = table.Column<long>(type: "bigint", nullable: false),
                    endorser = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    enendorsID = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    endorseBank = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    endorseAcct = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    endorseDate = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    endorseeBkCod = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    trnsfDate = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    endorseeAcctInfo = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EndorsementExtendedDBs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EndorsementExtendedDBs_CheckInfoDBs_CheckInfoDBId",
                        column: x => x.CheckInfoDBId,
                        principalTable: "CheckInfoDBs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProofAttachDBs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProofAttachDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CheckInfoDBId = table.Column<long>(type: "bigint", nullable: false),
                    attachCount = table.Column<int>(type: "int", nullable: false),
                    attachFiles = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProofAttachDBs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProofAttachDBs_CheckInfoDBs_CheckInfoDBId",
                        column: x => x.CheckInfoDBId,
                        principalTable: "CheckInfoDBs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProofDBs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    proofCount = table.Column<int>(type: "int", nullable: false),
                    ProofSubmitDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CheckInfoDBId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProofDBs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProofDBs_CheckInfoDBs_CheckInfoDBId",
                        column: x => x.CheckInfoDBId,
                        principalTable: "CheckInfoDBs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "URLParam",
                columns: table => new
                {
                    URLParamId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    tag = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    value = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ControllerTraceId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_URLParam", x => x.URLParamId);
                    table.ForeignKey(
                        name: "FK_URLParam_ControllerTrace_ControllerTraceId",
                        column: x => x.ControllerTraceId,
                        principalTable: "ControllerTrace",
                        principalColumn: "ControllerTraceId");
                });

            migrationBuilder.CreateTable(
                name: "ProofItemDB",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProofSubmitDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ProofDBId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProofItemDB", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProofItemDB_ProofDBs_ProofDBId",
                        column: x => x.ProofDBId,
                        principalTable: "ProofDBs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "NIDictionary",
                columns: new[] { "Id", "Key", "Value", "Volumn" },
                values: new object[,]
                {
                    { -2L, "user", "uu", "AddRoles" },
                    { -1L, "uu", "super", "AddRoles" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AliasDBs_BankInfoDBId",
                table: "AliasDBs",
                column: "BankInfoDBId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_BondDBs_CheckInfoDBId",
                table: "BondDBs",
                column: "CheckInfoDBId");

            migrationBuilder.CreateIndex(
                name: "IX_CheckInfoBase_drwrAcctNo",
                table: "CheckInfoDBs",
                column: "drwrAcctNo");

            migrationBuilder.CreateIndex(
                name: "IX_ControllerTraceId_Index1",
                table: "ControllerTrace",
                column: "Index1");

            migrationBuilder.CreateIndex(
                name: "IX_ControllerTraceId_Index2",
                table: "ControllerTrace",
                column: "Index2");

            migrationBuilder.CreateIndex(
                name: "IX_EndorsementDBs_CheckInfoDBId",
                table: "EndorsementDBs",
                column: "CheckInfoDBId");

            migrationBuilder.CreateIndex(
                name: "IX_EndorsementExtendedDBs_CheckInfoDBId",
                table: "EndorsementExtendedDBs",
                column: "CheckInfoDBId");

            migrationBuilder.CreateIndex(
                name: "IX_NIDictionary_Key",
                table: "NIDictionary",
                column: "Key");

            migrationBuilder.CreateIndex(
                name: "IX_NIDictionary_Volumn",
                table: "NIDictionary",
                column: "Volumn");

            migrationBuilder.CreateIndex(
                name: "IX_ProofAttachDBs_CheckInfoDBId",
                table: "ProofAttachDBs",
                column: "CheckInfoDBId");

            migrationBuilder.CreateIndex(
                name: "IX_ProofDBs_CheckInfoDBId",
                table: "ProofDBs",
                column: "CheckInfoDBId");

            migrationBuilder.CreateIndex(
                name: "IX_ProofItemDB_ProofDBId",
                table: "ProofItemDB",
                column: "ProofDBId");

            migrationBuilder.CreateIndex(
                name: "IX_URLParam_ControllerTraceId",
                table: "URLParam",
                column: "ControllerTraceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AliasDBs");

            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "BondDBs");

            migrationBuilder.DropTable(
                name: "EndorsementDBs");

            migrationBuilder.DropTable(
                name: "EndorsementExtendedDBs");

            migrationBuilder.DropTable(
                name: "NIDictionary");

            migrationBuilder.DropTable(
                name: "ProofAttachDBs");

            migrationBuilder.DropTable(
                name: "ProofItemDB");

            migrationBuilder.DropTable(
                name: "SignedDataMsgDBs");

            migrationBuilder.DropTable(
                name: "URLParam");

            migrationBuilder.DropTable(
                name: "BankInfoDBs");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "ProofDBs");

            migrationBuilder.DropTable(
                name: "ControllerTrace");

            migrationBuilder.DropTable(
                name: "CheckInfoDBs");
        }
    }
}
