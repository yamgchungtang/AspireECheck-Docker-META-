using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace NIBankECheck.Migrations.Identity_DbContextFlowMigrations
{
    /// <inheritdoc />
    public partial class _104 : Migration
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
                    MobileIP = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    WebIP = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OtherIP = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CloseBegin = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CloseEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    bankPlace = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    bankTel = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankInfoDBs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CheckAccountInfoDBs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    payeeBkCod = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    payingBkCod = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: true),
                    drwrAcctNo = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    RowRevision = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    checkNoPrefix = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    checkNoNow = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    availCheckCount = table.Column<int>(type: "int", nullable: false),
                    decisionRule = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AlterDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    payingPlace = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                    payingBkName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    payingBkTel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    chTmplt = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: false),
                    drwr = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    drwrPlace = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CheckAccountInfoDBs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CheckDBExs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    paidstatus = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    bizDate = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    prsnClrgD = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    checkStatus = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    p3PendingSince = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    lastP4QueryAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    orgSeqNo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    orgSourceID = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    orgTxDateTime = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RowRevision = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    payingBkCod = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    drwrAcctNo = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    checkNo = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    checkD = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    currCod = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    amt = table.Column<long>(type: "bigint", nullable: false),
                    checkType = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CheckDBExs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CheckInfoDBs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IssueDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    prsnClrgD = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    comment = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    txType3_1 = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    txType4_1 = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    discntBkCod = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: true),
                    discntAcctNo = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: true),
                    discntID = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: true),
                    checkstatus3 = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: true),
                    txType1_1 = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    RowRevision = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    checkNo = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    checkstatus = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    paidstatus = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    drwrAcctNo = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    drwr = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    drwrID = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    payingBkCod = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    checkD = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    currCod = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    amt = table.Column<int>(type: "int", nullable: false),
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
                    P_Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    P_IsAuthenticated = table.Column<bool>(type: "bit", nullable: true),
                    Index1 = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    Index2 = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    Req_Path = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Req_Query = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Req_Protocal = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: true),
                    Req_Timestamp = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Req_LocalIP = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Req_LocalPort = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Req_RemoteIP = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Req_RemotePort = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Req_Method = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: true),
                    Req_Scheme = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: true),
                    Req_ContentType = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Res_Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Res_Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ControllerTrace", x => x.ControllerTraceId);
                });

            migrationBuilder.CreateTable(
                name: "FidoAuditLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    User = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Sig = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Data = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Client = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Timestamp = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FidoAuditLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FidoStoredCredentials",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Username = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    UserHandle = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    CredentialId = table.Column<byte[]>(type: "varbinary(900)", nullable: false),
                    PublicKey = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    SignatureCounter = table.Column<long>(type: "bigint", nullable: false),
                    CredType = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    IsBackupEligible = table.Column<bool>(type: "bit", nullable: false),
                    IsBackedUp = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FidoStoredCredentials", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "GenericAccountGroups",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    @object = table.Column<string>(name: "object", type: "nvarchar(20)", maxLength: 20, nullable: false),
                    payingBkCod = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    drwrAcctNo = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GenericAccountGroups", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "GenericDecisions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ActionName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ActionURL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ActionAcceptRoles = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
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
                name: "GenericFormCode",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FormCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    FormName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FormFileContent = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    FormFileName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    AgentCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ApprovePath = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreateDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreateUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    RevisionDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RevisionUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Revision = table.Column<long>(type: "bigint", nullable: false),
                    RowRevision = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GenericFormCode", x => x.Id);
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
                    rCode = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: false),
                    rCodeDesc = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    seqNo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    time = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    flagType = table.Column<bool>(type: "bit", nullable: false),
                    msgJsonRequest = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    msgJsonReply = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RequestDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReplyDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    msgCode = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ResponseStatusCode = table.Column<int>(type: "int", nullable: true),
                    txDateTime = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: false),
                    RowRevision = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    bizDate = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    checkStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    objectName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SignedDataMsgDBs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "taskflow",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ObjectName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TaskFlowName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    StartNode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CurrentNode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Base64 = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    pkcs7Base64 = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreateDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    NotifyDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CheckOutDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CheckInDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    IsCompleted = table.Column<bool>(type: "bit", nullable: false),
                    IsLocked = table.Column<bool>(type: "bit", nullable: false),
                    jsonStringBody = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    jsonStringResponse = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    baseURL = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    apiURL = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    accessToken = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    httpMethod = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DispatchesJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SignaturesJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TaskRecordJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CheckInfoDBJson = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_taskflow", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UnsignedData8DBs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProcessDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReceiveDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    content = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProcessStatus = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    prsnClrgN = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false),
                    prsnClrgTotal = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: false),
                    prsnClrgD = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    payeeBkCod = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    prsnClrgFTP = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    prsnClrgFile = table.Column<string>(type: "nvarchar(17)", maxLength: 17, nullable: false),
                    prsnClrgFileTime = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: false),
                    comment = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UnsignedData8DBs", x => x.Id);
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
                name: "DepositCheckInfo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CheckDBExId = table.Column<long>(type: "bigint", nullable: true),
                    userSignedSignature = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    endorserSignedSignature = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    exUserSigndValue = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DepositCheckInfo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DepositCheckInfo_CheckDBExs_CheckDBExId",
                        column: x => x.CheckDBExId,
                        principalTable: "CheckDBExs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EndorseSignedInfo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CheckDBExId = table.Column<long>(type: "bigint", nullable: true),
                    userSignedSignature = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    endorserSignedSignature = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    exUserSigndValue = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EndorseSignedInfo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EndorseSignedInfo_CheckDBExs_CheckDBExId",
                        column: x => x.CheckDBExId,
                        principalTable: "CheckDBExs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ReturnCheckInfo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CheckDBExId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReturnCheckInfo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReturnCheckInfo_CheckDBExs_CheckDBExId",
                        column: x => x.CheckDBExId,
                        principalTable: "CheckDBExs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserSignedInfo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CheckDBExId = table.Column<long>(type: "bigint", nullable: true),
                    userSignedSignature = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    userSigndValue = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserSignedInfo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserSignedInfo_CheckDBExs_CheckDBExId",
                        column: x => x.CheckDBExId,
                        principalTable: "CheckDBExs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserUnsignedData",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CheckDBExId = table.Column<long>(type: "bigint", nullable: true),
                    memoList = table.Column<string>(type: "nvarchar(235)", maxLength: 235, nullable: false),
                    comment = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    client_ip = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserUnsignedData", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserUnsignedData_CheckDBExs_CheckDBExId",
                        column: x => x.CheckDBExId,
                        principalTable: "CheckDBExs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BondDBs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BondDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CheckInfoDBId = table.Column<long>(type: "bigint", nullable: false),
                    TenderingCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TenderingID = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TenderingName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Tender = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TenderName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    TenderNo = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    TenderingBK = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    TenderingAcct = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false)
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
                    endorseAcct = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    endrseIdNo = table.Column<string>(type: "nvarchar(534)", maxLength: 534, nullable: false),
                    endrseeBkCod = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    endrseeAcctInfo = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    payeeOnly = table.Column<bool>(type: "bit", nullable: false)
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
                    endrseIdNo = table.Column<string>(type: "nvarchar(534)", maxLength: 534, nullable: false),
                    endrseeBkCod = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    endrseeAcctInfo = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    payeeOnly = table.Column<bool>(type: "bit", nullable: false),
                    trnsfDate = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    endrseeNo = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    status = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false)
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
                name: "ProofDBs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CheckInfoDBId = table.Column<long>(type: "bigint", nullable: false),
                    ProofName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ProofNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ProofDate = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false)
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
                name: "RefundInfoDBs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RefundInfoDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CheckInfoDBId = table.Column<long>(type: "bigint", nullable: false),
                    ReFund = table.Column<bool>(type: "bit", nullable: false),
                    Bidders = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    BiddersAccount = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefundInfoDBs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RefundInfoDBs_CheckInfoDBs_CheckInfoDBId",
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
                name: "dispatch",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    @object = table.Column<string>(name: "object", type: "nvarchar(20)", maxLength: 20, nullable: false),
                    node = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    cn = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ou = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    genericDecisionId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dispatch", x => x.Id);
                    table.ForeignKey(
                        name: "FK_dispatch_GenericDecisions_genericDecisionId",
                        column: x => x.genericDecisionId,
                        principalTable: "GenericDecisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "GenericFormApproveLog",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApproveStep = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ApproverCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ApproverName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    ApproveContent = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ApproveDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowRevision = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    GenericFormCodeId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GenericFormApproveLog", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GenericFormApproveLog_GenericFormCode_GenericFormCodeId",
                        column: x => x.GenericFormCodeId,
                        principalTable: "GenericFormCode",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "GenericFormProperty",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Tag = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreateDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreateUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ModifyDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifyUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    RowRevision = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    GenericFormCodeId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GenericFormProperty", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GenericFormProperty_GenericFormCode_GenericFormCodeId",
                        column: x => x.GenericFormCodeId,
                        principalTable: "GenericFormCode",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TxListItem",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SignedDataMsgDBId = table.Column<long>(type: "bigint", nullable: false),
                    txTransType = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    txDate = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    issueBkCod = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    issueAcctInfo = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    acceptBkCod = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    acceptAcctInfo = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    acceptNo = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    acceptIdNo = table.Column<string>(type: "nvarchar(1078)", maxLength: 1078, nullable: false),
                    issueTxResult = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    acceptTxResult = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    memoList = table.Column<string>(type: "nvarchar(235)", maxLength: 235, nullable: false),
                    comment = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    checkNo = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    checkD = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    checkType = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    payingBkCod = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    drwrAcctNo = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    prsnClrgD = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TxListItem", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TxListItem_SignedDataMsgDBs_SignedDataMsgDBId",
                        column: x => x.SignedDataMsgDBId,
                        principalTable: "SignedDataMsgDBs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CheckBaseInfoForDeposit",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DepositCheckInfoId = table.Column<long>(type: "bigint", nullable: false),
                    checkNo = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    checkD = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    currCod = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    amt = table.Column<long>(type: "bigint", nullable: false),
                    checkType = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    payingBkCod = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    drwrAcctNo = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CheckBaseInfoForDeposit", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CheckBaseInfoForDeposit_DepositCheckInfo_DepositCheckInfoId",
                        column: x => x.DepositCheckInfoId,
                        principalTable: "DepositCheckInfo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HolderInfo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DepositCheckInfoId = table.Column<long>(type: "bigint", nullable: false),
                    holderName = table.Column<string>(type: "nvarchar(1068)", maxLength: 1068, nullable: false),
                    holderNo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    holderBkCod = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    holderAcctNo = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HolderInfo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HolderInfo_DepositCheckInfo_DepositCheckInfoId",
                        column: x => x.DepositCheckInfoId,
                        principalTable: "DepositCheckInfo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EndorserSignedSignaturePayload",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EndorseSignedInfoId = table.Column<long>(type: "bigint", nullable: true),
                    exUserSignValue = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EndorserSignedSignaturePayload", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EndorserSignedSignaturePayload_EndorseSignedInfo_EndorseSignedInfoId",
                        column: x => x.EndorseSignedInfoId,
                        principalTable: "EndorseSignedInfo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CheckBaseInfoForReturn",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReturnCheckInfoId = table.Column<long>(type: "bigint", nullable: false),
                    checkNo = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    checkD = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    currCod = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    amt = table.Column<long>(type: "bigint", nullable: false),
                    checkType = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    payingBkCod = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    drwrAcctNo = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CheckBaseInfoForReturn", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CheckBaseInfoForReturn_ReturnCheckInfo_ReturnCheckInfoId",
                        column: x => x.ReturnCheckInfoId,
                        principalTable: "ReturnCheckInfo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ReturnInfo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReturnCheckInfoId = table.Column<long>(type: "bigint", nullable: false),
                    returnBank = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    returnAcct = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReturnInfo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReturnInfo_ReturnCheckInfo_ReturnCheckInfoId",
                        column: x => x.ReturnCheckInfoId,
                        principalTable: "ReturnCheckInfo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserSignedSignaturePayload",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserSignedInfoId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserSignedSignaturePayload", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserSignedSignaturePayload_UserSignedInfo_UserSignedInfoId",
                        column: x => x.UserSignedInfoId,
                        principalTable: "UserSignedInfo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BankCheck",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserUnsignedDataId = table.Column<long>(type: "bigint", nullable: false),
                    applicationName = table.Column<string>(type: "nvarchar(1068)", maxLength: 1068, nullable: false),
                    applicationID = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    applicationPurpCod = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    applicationPurpDesc = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankCheck", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BankCheck_UserUnsignedData_UserUnsignedDataId",
                        column: x => x.UserUnsignedDataId,
                        principalTable: "UserUnsignedData",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Bonds",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserUnsignedDataId = table.Column<long>(type: "bigint", nullable: false),
                    tender = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    tenderingCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    tenderingID = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    tenderNo = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    bidders = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    biddersName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    biddersAccount = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    applicationID = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    applicationName = table.Column<string>(type: "nvarchar(1068)", maxLength: 1068, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bonds", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Bonds_UserUnsignedData_UserUnsignedDataId",
                        column: x => x.UserUnsignedDataId,
                        principalTable: "UserUnsignedData",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CheckInfo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserUnsignedDataId = table.Column<long>(type: "bigint", nullable: false),
                    payeeOnly = table.Column<bool>(type: "bit", nullable: false),
                    payingPlace = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                    payingBkName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    payingBkTel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    drwr = table.Column<string>(type: "nvarchar(1068)", maxLength: 1068, nullable: false),
                    drwrPlace = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                    maskName = table.Column<string>(type: "nvarchar(1068)", maxLength: 1068, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CheckInfo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CheckInfo_UserUnsignedData_UserUnsignedDataId",
                        column: x => x.UserUnsignedDataId,
                        principalTable: "UserUnsignedData",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DiscntInfo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserUnsignedDataId = table.Column<long>(type: "bigint", nullable: false),
                    discntBkCod = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    discntAcctNo = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    discntID = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DiscntInfo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DiscntInfo_UserUnsignedData_UserUnsignedDataId",
                        column: x => x.UserUnsignedDataId,
                        principalTable: "UserUnsignedData",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EndorsementHistory",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserUnsignedDataId = table.Column<long>(type: "bigint", nullable: false),
                    trnsfDate = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    userSigValue = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EndorsementHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EndorsementHistory_UserUnsignedData_UserUnsignedDataId",
                        column: x => x.UserUnsignedDataId,
                        principalTable: "UserUnsignedData",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Proof",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserUnsignedDataId = table.Column<long>(type: "bigint", nullable: false),
                    proofName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    proofNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    proofDate = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    attachFile = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Proof", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Proof_UserUnsignedData_UserUnsignedDataId",
                        column: x => x.UserUnsignedDataId,
                        principalTable: "UserUnsignedData",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProofAttachFiles",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProofId = table.Column<long>(type: "bigint", nullable: false),
                    FileContent = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FileOrder = table.Column<int>(type: "int", nullable: false),
                    CreateDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProofAttachFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProofAttachFiles_ProofDBs_ProofId",
                        column: x => x.ProofId,
                        principalTable: "ProofDBs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CheckBaseInfoForEndorser",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EndorserSignedSignaturePayloadId = table.Column<long>(type: "bigint", nullable: false),
                    checkNo = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    checkD = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    currCod = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    amt = table.Column<long>(type: "bigint", nullable: false),
                    checkType = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    payingBkCod = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    drwrAcctNo = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CheckBaseInfoForEndorser", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CheckBaseInfoForEndorser_EndorserSignedSignaturePayload_EndorserSignedSignaturePayloadId",
                        column: x => x.EndorserSignedSignaturePayloadId,
                        principalTable: "EndorserSignedSignaturePayload",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EndorseeInfo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EndorserSignedSignaturePayloadId = table.Column<long>(type: "bigint", nullable: false),
                    endorseeBkCod = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    endorseeAcctInfo = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    endorseeNo = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    endorseeIdNo = table.Column<string>(type: "nvarchar(1068)", maxLength: 1068, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EndorseeInfo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EndorseeInfo_EndorserSignedSignaturePayload_EndorserSignedSignaturePayloadId",
                        column: x => x.EndorserSignedSignaturePayloadId,
                        principalTable: "EndorserSignedSignaturePayload",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EndorserInfo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EndorserSignedSignaturePayloadId = table.Column<long>(type: "bigint", nullable: false),
                    endorserName = table.Column<string>(type: "nvarchar(1068)", maxLength: 1068, nullable: false),
                    endorserBank = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    endorserAcct = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    trnsfDate = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EndorserInfo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EndorserInfo_EndorserSignedSignaturePayload_EndorserSignedSignaturePayloadId",
                        column: x => x.EndorserSignedSignaturePayloadId,
                        principalTable: "EndorserSignedSignaturePayload",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CheckBaseInfoForUserSigned",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserSignedSignaturePayloadId = table.Column<long>(type: "bigint", nullable: false),
                    checkNo = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    checkD = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    currCod = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    amt = table.Column<long>(type: "bigint", nullable: false),
                    checkType = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    payingBkCod = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    drwrAcctNo = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CheckBaseInfoForUserSigned", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CheckBaseInfoForUserSigned_UserSignedSignaturePayload_UserSignedSignaturePayloadId",
                        column: x => x.UserSignedSignaturePayloadId,
                        principalTable: "UserSignedSignaturePayload",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PayeeInfo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserSignedSignaturePayloadId = table.Column<long>(type: "bigint", nullable: false),
                    payeeBkCod = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    payeeAcctInfo = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    payeeNo = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    payeeIdNo = table.Column<string>(type: "nvarchar(1068)", maxLength: 1068, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayeeInfo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PayeeInfo_UserSignedSignaturePayload_UserSignedSignaturePayloadId",
                        column: x => x.UserSignedSignaturePayloadId,
                        principalTable: "UserSignedSignaturePayload",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HistoryEndorseeInfo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EndorsementHistoryId = table.Column<long>(type: "bigint", nullable: false),
                    endorseeBkCod = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    endorseeAcctInfo = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    maskName = table.Column<string>(type: "nvarchar(1068)", maxLength: 1068, nullable: false),
                    endorseeMemo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HistoryEndorseeInfo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HistoryEndorseeInfo_EndorsementHistory_EndorsementHistoryId",
                        column: x => x.EndorsementHistoryId,
                        principalTable: "EndorsementHistory",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HistoryEndorserInfo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EndorsementHistoryId = table.Column<long>(type: "bigint", nullable: false),
                    endorserName = table.Column<string>(type: "nvarchar(1068)", maxLength: 1068, nullable: false),
                    endorserBank = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    endorserAcct = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HistoryEndorserInfo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HistoryEndorserInfo_EndorsementHistory_EndorsementHistoryId",
                        column: x => x.EndorsementHistoryId,
                        principalTable: "EndorsementHistory",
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
                name: "IX_BankCheck_UserUnsignedDataId",
                table: "BankCheck",
                column: "UserUnsignedDataId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BondDBs_CheckInfoDBId",
                table: "BondDBs",
                column: "CheckInfoDBId");

            migrationBuilder.CreateIndex(
                name: "IX_Bonds_UserUnsignedDataId",
                table: "Bonds",
                column: "UserUnsignedDataId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CheckAccountInfoDB_drwrAcctNo",
                table: "CheckAccountInfoDBs",
                column: "drwrAcctNo");

            migrationBuilder.CreateIndex(
                name: "IX_CheckBaseInfoForDeposit_DepositCheckInfoId",
                table: "CheckBaseInfoForDeposit",
                column: "DepositCheckInfoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CheckBaseInfoForEndorser_EndorserSignedSignaturePayloadId",
                table: "CheckBaseInfoForEndorser",
                column: "EndorserSignedSignaturePayloadId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CheckBaseInfoForReturn_ReturnCheckInfoId",
                table: "CheckBaseInfoForReturn",
                column: "ReturnCheckInfoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CheckBaseInfoForUserSigned_UserSignedSignaturePayloadId",
                table: "CheckBaseInfoForUserSigned",
                column: "UserSignedSignaturePayloadId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CheckDBEx_CheckNo",
                table: "CheckDBExs",
                column: "checkNo");

            migrationBuilder.CreateIndex(
                name: "IX_CheckDBEx_DrwrAcctNo",
                table: "CheckDBExs",
                column: "drwrAcctNo");

            migrationBuilder.CreateIndex(
                name: "IX_CheckDBEx_PayingBkCod",
                table: "CheckDBExs",
                column: "payingBkCod");

            migrationBuilder.CreateIndex(
                name: "IX_CheckInfo_UserUnsignedDataId",
                table: "CheckInfo",
                column: "UserUnsignedDataId",
                unique: true);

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
                name: "IX_DepositCheckInfo_CheckDBExId",
                table: "DepositCheckInfo",
                column: "CheckDBExId",
                unique: true,
                filter: "[CheckDBExId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_DiscntInfo_UserUnsignedDataId",
                table: "DiscntInfo",
                column: "UserUnsignedDataId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_dispatch_genericDecisionId",
                table: "dispatch",
                column: "genericDecisionId");

            migrationBuilder.CreateIndex(
                name: "IX_EndorseeInfo_EndorserSignedSignaturePayloadId",
                table: "EndorseeInfo",
                column: "EndorserSignedSignaturePayloadId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EndorsementDBs_CheckInfoDBId",
                table: "EndorsementDBs",
                column: "CheckInfoDBId");

            migrationBuilder.CreateIndex(
                name: "IX_EndorsementExtendedDBs_CheckInfoDBId",
                table: "EndorsementExtendedDBs",
                column: "CheckInfoDBId");

            migrationBuilder.CreateIndex(
                name: "IX_EndorsementHistory_UserUnsignedDataId",
                table: "EndorsementHistory",
                column: "UserUnsignedDataId");

            migrationBuilder.CreateIndex(
                name: "IX_EndorserInfo_EndorserSignedSignaturePayloadId",
                table: "EndorserInfo",
                column: "EndorserSignedSignaturePayloadId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EndorserSignedSignaturePayload_EndorseSignedInfoId",
                table: "EndorserSignedSignaturePayload",
                column: "EndorseSignedInfoId",
                unique: true,
                filter: "[EndorseSignedInfoId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_EndorseSignedInfo_CheckDBExId",
                table: "EndorseSignedInfo",
                column: "CheckDBExId",
                unique: true,
                filter: "[CheckDBExId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FidoAuditLogs_Timestamp",
                table: "FidoAuditLogs",
                column: "Timestamp");

            migrationBuilder.CreateIndex(
                name: "IX_FidoAuditLogs_User",
                table: "FidoAuditLogs",
                column: "User");

            migrationBuilder.CreateIndex(
                name: "IX_FidoStoredCredentials_CredentialId",
                table: "FidoStoredCredentials",
                column: "CredentialId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FidoStoredCredentials_Username",
                table: "FidoStoredCredentials",
                column: "Username");

            migrationBuilder.CreateIndex(
                name: "IX_GenericFormApproveLog_GenericFormCodeId",
                table: "GenericFormApproveLog",
                column: "GenericFormCodeId");

            migrationBuilder.CreateIndex(
                name: "IX_FormPropert_Tag",
                table: "GenericFormProperty",
                column: "Tag");

            migrationBuilder.CreateIndex(
                name: "IX_GenericFormProperty_GenericFormCodeId",
                table: "GenericFormProperty",
                column: "GenericFormCodeId");

            migrationBuilder.CreateIndex(
                name: "IX_HistoryEndorseeInfo_EndorsementHistoryId",
                table: "HistoryEndorseeInfo",
                column: "EndorsementHistoryId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HistoryEndorserInfo_EndorsementHistoryId",
                table: "HistoryEndorserInfo",
                column: "EndorsementHistoryId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HolderInfo_DepositCheckInfoId",
                table: "HolderInfo",
                column: "DepositCheckInfoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NIDictionary_Key",
                table: "NIDictionary",
                column: "Key");

            migrationBuilder.CreateIndex(
                name: "IX_NIDictionary_Volumn",
                table: "NIDictionary",
                column: "Volumn");

            migrationBuilder.CreateIndex(
                name: "IX_PayeeInfo_UserSignedSignaturePayloadId",
                table: "PayeeInfo",
                column: "UserSignedSignaturePayloadId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Proof_UserUnsignedDataId",
                table: "Proof",
                column: "UserUnsignedDataId");

            migrationBuilder.CreateIndex(
                name: "IX_ProofAttachFiles_ProofId_FileOrder",
                table: "ProofAttachFiles",
                columns: new[] { "ProofId", "FileOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProofDBs_CheckInfoDBId",
                table: "ProofDBs",
                column: "CheckInfoDBId");

            migrationBuilder.CreateIndex(
                name: "IX_RefundInfoDBs_CheckInfoDBId",
                table: "RefundInfoDBs",
                column: "CheckInfoDBId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReturnCheckInfo_CheckDBExId",
                table: "ReturnCheckInfo",
                column: "CheckDBExId",
                unique: true,
                filter: "[CheckDBExId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnInfo_ReturnCheckInfoId",
                table: "ReturnInfo",
                column: "ReturnCheckInfoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TxListItem_SignedDataMsgDBId",
                table: "TxListItem",
                column: "SignedDataMsgDBId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_URLParam_ControllerTraceId",
                table: "URLParam",
                column: "ControllerTraceId");

            migrationBuilder.CreateIndex(
                name: "IX_UserSignedInfo_CheckDBExId",
                table: "UserSignedInfo",
                column: "CheckDBExId",
                unique: true,
                filter: "[CheckDBExId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_UserSignedSignaturePayload_UserSignedInfoId",
                table: "UserSignedSignaturePayload",
                column: "UserSignedInfoId",
                unique: true,
                filter: "[UserSignedInfoId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_UserUnsignedData_CheckDBExId",
                table: "UserUnsignedData",
                column: "CheckDBExId",
                unique: true,
                filter: "[CheckDBExId] IS NOT NULL");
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
                name: "BankCheck");

            migrationBuilder.DropTable(
                name: "BondDBs");

            migrationBuilder.DropTable(
                name: "Bonds");

            migrationBuilder.DropTable(
                name: "CheckAccountInfoDBs");

            migrationBuilder.DropTable(
                name: "CheckBaseInfoForDeposit");

            migrationBuilder.DropTable(
                name: "CheckBaseInfoForEndorser");

            migrationBuilder.DropTable(
                name: "CheckBaseInfoForReturn");

            migrationBuilder.DropTable(
                name: "CheckBaseInfoForUserSigned");

            migrationBuilder.DropTable(
                name: "CheckInfo");

            migrationBuilder.DropTable(
                name: "DiscntInfo");

            migrationBuilder.DropTable(
                name: "dispatch");

            migrationBuilder.DropTable(
                name: "EndorseeInfo");

            migrationBuilder.DropTable(
                name: "EndorsementDBs");

            migrationBuilder.DropTable(
                name: "EndorsementExtendedDBs");

            migrationBuilder.DropTable(
                name: "EndorserInfo");

            migrationBuilder.DropTable(
                name: "FidoAuditLogs");

            migrationBuilder.DropTable(
                name: "FidoStoredCredentials");

            migrationBuilder.DropTable(
                name: "GenericAccountGroups");

            migrationBuilder.DropTable(
                name: "GenericFormApproveLog");

            migrationBuilder.DropTable(
                name: "GenericFormProperty");

            migrationBuilder.DropTable(
                name: "HistoryEndorseeInfo");

            migrationBuilder.DropTable(
                name: "HistoryEndorserInfo");

            migrationBuilder.DropTable(
                name: "HolderInfo");

            migrationBuilder.DropTable(
                name: "NIDictionary");

            migrationBuilder.DropTable(
                name: "PayeeInfo");

            migrationBuilder.DropTable(
                name: "Proof");

            migrationBuilder.DropTable(
                name: "ProofAttachFiles");

            migrationBuilder.DropTable(
                name: "RefundInfoDBs");

            migrationBuilder.DropTable(
                name: "ReturnInfo");

            migrationBuilder.DropTable(
                name: "taskflow");

            migrationBuilder.DropTable(
                name: "TxListItem");

            migrationBuilder.DropTable(
                name: "UnsignedData8DBs");

            migrationBuilder.DropTable(
                name: "URLParam");

            migrationBuilder.DropTable(
                name: "BankInfoDBs");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "GenericDecisions");

            migrationBuilder.DropTable(
                name: "EndorserSignedSignaturePayload");

            migrationBuilder.DropTable(
                name: "GenericFormCode");

            migrationBuilder.DropTable(
                name: "EndorsementHistory");

            migrationBuilder.DropTable(
                name: "DepositCheckInfo");

            migrationBuilder.DropTable(
                name: "UserSignedSignaturePayload");

            migrationBuilder.DropTable(
                name: "ProofDBs");

            migrationBuilder.DropTable(
                name: "ReturnCheckInfo");

            migrationBuilder.DropTable(
                name: "SignedDataMsgDBs");

            migrationBuilder.DropTable(
                name: "ControllerTrace");

            migrationBuilder.DropTable(
                name: "EndorseSignedInfo");

            migrationBuilder.DropTable(
                name: "UserUnsignedData");

            migrationBuilder.DropTable(
                name: "UserSignedInfo");

            migrationBuilder.DropTable(
                name: "CheckInfoDBs");

            migrationBuilder.DropTable(
                name: "CheckDBExs");
        }
    }
}
