using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIAdminV1.Migrations
{
    /// <inheritdoc />
    public partial class AddUserSessionIdleTimeout : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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
                name: "GenericFormApproveLogs");

            migrationBuilder.DropTable(
                name: "GenericFormProperties");

            migrationBuilder.DropTable(
                name: "NISoftRequestApproveLogs");

            migrationBuilder.DropTable(
                name: "NISoftRequestExLogs");

            migrationBuilder.DropTable(
                name: "NISoftRequestProperties");

            migrationBuilder.DropTable(
                name: "RegMaintPayments");

            migrationBuilder.DropTable(
                name: "RegMaintRpts");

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

            migrationBuilder.AddColumn<int>(
                name: "IdleTimeoutSeconds",
                table: "UserSessions",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IdleTimeoutSeconds",
                table: "UserSessions");

            migrationBuilder.CreateTable(
                name: "ContractTypes",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    MUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Value = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    code = table.Column<int>(type: "int", nullable: false),
                    description = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContractTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CustomerBanks",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CDATE = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CNAME = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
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
                    CACCTNOLEN = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    CCHECKLEN = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    CCID = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    CCITY = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CCLASSLEN = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    CDATE = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CEXTLEN = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    CFAX = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: true),
                    CID = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    CNAME = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CRBRANCHLEN = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    CRBRANCHNO = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    CREMARK = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    CROAD = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CTEL1 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CTEL2 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CUNIT = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CUSER = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: true),
                    CUSERID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MDATE = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    MUSERID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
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
                    CDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    DeviceName = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    MDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    MUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ModelNo = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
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
                    ActionAcceptRoles = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ActionName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ActionURL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    FEELExp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Format = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Params = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ToDo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Validations = table.Column<string>(type: "nvarchar(max)", nullable: true)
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
                    AgentCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ApprovePath = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreateDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreateUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    FormCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    FormFileContent = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    FormFileName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FormName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Revision = table.Column<long>(type: "bigint", nullable: false),
                    RevisionDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RevisionUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GenericFormCodes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NISoftRequests",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AgentCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ApplicantCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ApplicantName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ApprovalDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    AssognedTo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CreateDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FinishDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FormFileContent = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    FormFileName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    MUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TargetDescription = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TargetSoftware = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ToDo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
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
                    CAMOUNT = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CNAME = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CanCombine = table.Column<bool>(type: "bit", nullable: false),
                    ContrName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ContractMemo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ContractNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    EndDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FormNo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    KeyinID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MaintID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MaintMode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    MaintMon = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    MaintRptNote = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Mdate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    MonthlyMaint = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PaymentList = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    PaymentMode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    PaymentMon = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    PaymentTitle = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    RegRptMode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    RenewMode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    SpecFormNo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    SpecUnit = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    StartDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegMaintContracts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CustomerDevices",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CID = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    CNAME = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CRBRANCHNO = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    CUNIT = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ContractNo1 = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ContractNo2 = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CustomerId = table.Column<long>(type: "bigint", nullable: false),
                    DeviceName = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    DeviceNameClassId = table.Column<long>(type: "bigint", nullable: false),
                    InstallDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    MDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    MUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ModelNo = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    SerialNumber = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true)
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
                name: "GenericFormApproveLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApproveContent = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ApproveDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ApproveStep = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ApproverCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ApproverName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    GenericFormCodeId = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GenericFormApproveLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GenericFormApproveLogs_GenericFormCodes_GenericFormCodeId",
                        column: x => x.GenericFormCodeId,
                        principalTable: "GenericFormCodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "GenericFormProperties",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CreateDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreateUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    GenericFormCodeId = table.Column<long>(type: "bigint", nullable: false),
                    ModifyDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifyUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    RowRevision = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    Tag = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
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
                name: "NISoftRequestApproveLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApproveContent = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ApproveDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ApproveStep = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ApproverCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ApproverName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    NISoftRequestId = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NISoftRequestApproveLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NISoftRequestApproveLogs_NISoftRequests_NISoftRequestId",
                        column: x => x.NISoftRequestId,
                        principalTable: "NISoftRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NISoftRequestExLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExContent = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ExDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ExRemark = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ExStep = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ExerCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ExerName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    NISoftRequestId = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NISoftRequestExLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NISoftRequestExLogs_NISoftRequests_NISoftRequestId",
                        column: x => x.NISoftRequestId,
                        principalTable: "NISoftRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NISoftRequestProperties",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CreateDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreateUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ModifyDateTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifyUserID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    NISoftRequestId = table.Column<long>(type: "bigint", nullable: false),
                    RowRevision = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    Tag = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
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
                    CDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CNo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ContrName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ContractNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    KeyinID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    MaintID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    PaymentMemo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    PaymentMon = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    PaymentNo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    PaymentStatus = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    PaymentTitle = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    RegMaintContractId = table.Column<long>(type: "bigint", nullable: false),
                    TotalAmount = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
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
                    CDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CID = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    CNAME = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CROAD = table.Column<string>(type: "nvarchar(75)", maxLength: 75, nullable: true),
                    CTEL = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CUNIT = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CUSER = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: true),
                    ContrName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ContractNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CustomerId = table.Column<long>(type: "bigint", nullable: false),
                    FormNo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    KeyinID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    MaintDLine = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MaintDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    MaintEngerNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MaintID = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MaintMon = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    MaintRptMemo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    MaintRptNote = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    MaintStatus = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    MaintYear = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                    RegMaintContractId = table.Column<long>(type: "bigint", nullable: false),
                    RegRptMode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    SerialNo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    strDate = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    strTime = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false)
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

            migrationBuilder.CreateIndex(
                name: "IX_ContractTypeRegMaintContract_RegMaintContractsId",
                table: "ContractTypeRegMaintContract",
                column: "RegMaintContractsId");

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
                name: "IX_GenericFormApproveLogs_GenericFormCodeId",
                table: "GenericFormApproveLogs",
                column: "GenericFormCodeId");

            migrationBuilder.CreateIndex(
                name: "IX_FormPropert_Tag",
                table: "GenericFormProperties",
                column: "Tag");

            migrationBuilder.CreateIndex(
                name: "IX_GenericFormProperties_GenericFormCodeId",
                table: "GenericFormProperties",
                column: "GenericFormCodeId");

            migrationBuilder.CreateIndex(
                name: "IX_NISoftRequestApproveLogs_NISoftRequestId",
                table: "NISoftRequestApproveLogs",
                column: "NISoftRequestId");

            migrationBuilder.CreateIndex(
                name: "IX_NISoftRequestExLogs_NISoftRequestId",
                table: "NISoftRequestExLogs",
                column: "NISoftRequestId");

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
        }
    }
}
