using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace NIAdminV1.Migrations
{
    /// <inheritdoc />
    public partial class rev100 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            /*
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
                name: "ContractTypes",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    code = table.Column<int>(type: "int", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    description = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    MUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContractTypes", x => x.Id);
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

            migrationBuilder.CreateTable(
                name: "Customers",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CID = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    CNAME = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CRBRANCHNO = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    CRBRANCHLEN = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    CUNIT = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CCID = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    CUSER = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: false),
                    CTEL1 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CTEL2 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CFAX = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: true),
                    CCITY = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CROAD = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CDATE = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CUSERID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MDATE = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    MUSERID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CREMARK = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    CCLASSLEN = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    CACCTNOLEN = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    CCHECKLEN = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    CEXTLEN = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Customers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DeviceNameClasses",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ModelNo = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    DeviceName = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    MUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeviceNameClasses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "GenericDecisions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ActionName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ActionURL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ActionAcceptRoles = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Format = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Validations = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Params = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FEELExp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ToDo = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GenericDecisions", x => x.Id);
                });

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
                    CreateUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    RevisionDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RevisionUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Revision = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GenericFormCodes", x => x.Id);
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
                name: "NISoftRequests",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApplicantCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ApplicantName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    TargetDescription = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TargetSoftware = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ToDo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    FormFileContent = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    FormFileName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreateDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ApprovalDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FinishDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    AssognedTo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AgentCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    MUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NISoftRequests", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RegMaintContracts",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CNAME = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    ContractNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ContrName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    StartDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CanCombine = table.Column<bool>(type: "bit", nullable: false),
                    MonthlyMaint = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MaintMode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    MaintMon = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    RenewMode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    PaymentMode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    PaymentMon = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    PaymentTitle = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    PaymentList = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    RegRptMode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    FormNo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    SpecFormNo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    SpecUnit = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    MaintRptNote = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CAMOUNT = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    KeyinID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Mdate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    MaintID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ContractMemo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegMaintContracts", x => x.Id);
                });
             */

            migrationBuilder.CreateTable(
                name: "UserSessions",
                columns: table => new
                {
                    SessionId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    LastActive = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserSessions", x => x.SessionId);
                });

            /*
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
                name: "CustomerDevices",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ContractNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CustomerId = table.Column<long>(type: "bigint", nullable: false),
                    CID = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    CNAME = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CRBRANCHNO = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    CUNIT = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DeviceNameClassId = table.Column<long>(type: "bigint", nullable: false),
                    ModelNo = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    DeviceName = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    SerialNumber = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    InstallDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    MUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerDevices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerDevices_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CustomerDevices_DeviceNameClasses_DeviceNameClassId",
                        column: x => x.DeviceNameClassId,
                        principalTable: "DeviceNameClasses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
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

            migrationBuilder.CreateTable(
                name: "NISoftRequestProperties",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NISoftRequestId = table.Column<long>(type: "bigint", nullable: false),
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
                    table.PrimaryKey("PK_NISoftRequestProperties", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NISoftRequestProperties_NISoftRequests_NISoftRequestId",
                        column: x => x.NISoftRequestId,
                        principalTable: "NISoftRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ContractTypeRegMaintContract",
                columns: table => new
                {
                    ContractTypesId = table.Column<long>(type: "bigint", nullable: false),
                    RegMaintContractsId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContractTypeRegMaintContract", x => new { x.ContractTypesId, x.RegMaintContractsId });
                    table.ForeignKey(
                        name: "FK_ContractTypeRegMaintContract_ContractTypes_ContractTypesId",
                        column: x => x.ContractTypesId,
                        principalTable: "ContractTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ContractTypeRegMaintContract_RegMaintContracts_RegMaintContractsId",
                        column: x => x.RegMaintContractsId,
                        principalTable: "RegMaintContracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CustomerRegMaintContract",
                columns: table => new
                {
                    CustomersId = table.Column<long>(type: "bigint", nullable: false),
                    RegMaintContractsId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerRegMaintContract", x => new { x.CustomersId, x.RegMaintContractsId });
                    table.ForeignKey(
                        name: "FK_CustomerRegMaintContract_Customers_CustomersId",
                        column: x => x.CustomersId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CustomerRegMaintContract_RegMaintContracts_RegMaintContractsId",
                        column: x => x.RegMaintContractsId,
                        principalTable: "RegMaintContracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RegMaintPayments",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RegMaintContractId = table.Column<long>(type: "bigint", nullable: false),
                    ContractNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ContrName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CNo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PaymentStatus = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    PaymentTitle = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    PaymentNo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    PaymentMon = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    TotalAmount = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    KeyinID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    MaintID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    PaymentMemo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegMaintPayments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RegMaintPayments_RegMaintContracts_RegMaintContractId",
                        column: x => x.RegMaintContractId,
                        principalTable: "RegMaintContracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RegMaintRpts",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RegMaintContractId = table.Column<long>(type: "bigint", nullable: false),
                    ContractNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ContrName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RegRptMode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    FormNo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    MaintRptNote = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CustomerId = table.Column<long>(type: "bigint", nullable: false),
                    CID = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    CNAME = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CUNIT = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CUSER = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: false),
                    CTEL = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CROAD = table.Column<string>(type: "nvarchar(75)", maxLength: 75, nullable: false),
                    SerialNo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    strDate = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    strTime = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    MaintYear = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                    MaintMon = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    MaintDLine = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MaintStatus = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    MaintDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    MaintEngerNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    KeyinID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    MaintID = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MaintRptMemo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegMaintRpts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RegMaintRpts_RegMaintContracts_RegMaintContractId",
                        column: x => x.RegMaintContractId,
                        principalTable: "RegMaintContracts",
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
                name: "IX_ContractTypeRegMaintContract_RegMaintContractsId",
                table: "ContractTypeRegMaintContract",
                column: "RegMaintContractsId");

            migrationBuilder.CreateIndex(
                name: "IX_ControllerTraceId_Index1",
                table: "ControllerTrace",
                column: "Index1");

            migrationBuilder.CreateIndex(
                name: "IX_ControllerTraceId_Index2",
                table: "ControllerTrace",
                column: "Index2");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerDevices_CustomerId",
                table: "CustomerDevices",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerDevices_DeviceNameClassId",
                table: "CustomerDevices",
                column: "DeviceNameClassId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerRegMaintContract_RegMaintContractsId",
                table: "CustomerRegMaintContract",
                column: "RegMaintContractsId");

            migrationBuilder.CreateIndex(
                name: "IX_FormPropert_Tag",
                table: "GenericFormProperties",
                column: "Tag");

            migrationBuilder.CreateIndex(
                name: "IX_GenericFormProperties_GenericFormCodeId",
                table: "GenericFormProperties",
                column: "GenericFormCodeId");

            migrationBuilder.CreateIndex(
                name: "IX_NIDictionary_Key",
                table: "NIDictionary",
                column: "Key");

            migrationBuilder.CreateIndex(
                name: "IX_NIDictionary_Volumn",
                table: "NIDictionary",
                column: "Volumn");

            migrationBuilder.CreateIndex(
                name: "IX_NISoftRequestProperties_NISoftRequestId",
                table: "NISoftRequestProperties",
                column: "NISoftRequestId");

            migrationBuilder.CreateIndex(
                name: "IX_NISoftRequestProperty_Tag",
                table: "NISoftRequestProperties",
                column: "Tag");

            migrationBuilder.CreateIndex(
                name: "IX_RegMaintPayments_RegMaintContractId",
                table: "RegMaintPayments",
                column: "RegMaintContractId");

            migrationBuilder.CreateIndex(
                name: "IX_RegMaintRpts_RegMaintContractId",
                table: "RegMaintRpts",
                column: "RegMaintContractId");

            migrationBuilder.CreateIndex(
                name: "IX_URLParam_ControllerTraceId",
                table: "URLParam",
                column: "ControllerTraceId");
             */
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            /*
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
                name: "ContractTypeRegMaintContract");

            migrationBuilder.DropTable(
                name: "CustomerBanks");

            migrationBuilder.DropTable(
                name: "CustomerDevices");

            migrationBuilder.DropTable(
                name: "CustomerRegMaintContract");

            migrationBuilder.DropTable(
                name: "GenericDecisions");

            migrationBuilder.DropTable(
                name: "GenericFormProperties");

            migrationBuilder.DropTable(
                name: "NIDictionary");

            migrationBuilder.DropTable(
                name: "NISoftRequestProperties");

            migrationBuilder.DropTable(
                name: "RegMaintPayments");

            migrationBuilder.DropTable(
                name: "RegMaintRpts");

            migrationBuilder.DropTable(
                name: "URLParam");
             */

            migrationBuilder.DropTable(
                name: "UserSessions");

            /*
            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "ContractTypes");

            migrationBuilder.DropTable(
                name: "DeviceNameClasses");

            migrationBuilder.DropTable(
                name: "Customers");

            migrationBuilder.DropTable(
                name: "GenericFormCodes");

            migrationBuilder.DropTable(
                name: "NISoftRequests");

            migrationBuilder.DropTable(
                name: "RegMaintContracts");

            migrationBuilder.DropTable(
                name: "ControllerTrace");
             */
        }
    }
}
