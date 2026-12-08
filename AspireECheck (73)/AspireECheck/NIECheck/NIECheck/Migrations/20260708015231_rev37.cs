using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NIECheck.Migrations
{
    /// <inheritdoc />
    public partial class rev37 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CheckDBExs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    paidstatus = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    bizDate = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    prsnClrgD = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    checkStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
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
                    userSignedSignature = table.Column<string>(type: "nvarchar(max)", nullable: false),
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
                    endorseeMemo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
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

            migrationBuilder.CreateIndex(
                name: "IX_BankCheck_UserUnsignedDataId",
                table: "BankCheck",
                column: "UserUnsignedDataId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Bonds_UserUnsignedDataId",
                table: "Bonds",
                column: "UserUnsignedDataId",
                unique: true);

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
                name: "IX_DepositCheckInfo_CheckDBExId",
                table: "DepositCheckInfo",
                column: "CheckDBExId",
                unique: true,
                filter: "[CheckDBExId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_EndorseeInfo_EndorserSignedSignaturePayloadId",
                table: "EndorseeInfo",
                column: "EndorserSignedSignaturePayloadId",
                unique: true);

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
                name: "IX_PayeeInfo_UserSignedSignaturePayloadId",
                table: "PayeeInfo",
                column: "UserSignedSignaturePayloadId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Proof_UserUnsignedDataId",
                table: "Proof",
                column: "UserUnsignedDataId");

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
                name: "BankCheck");

            migrationBuilder.DropTable(
                name: "Bonds");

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
                name: "EndorseeInfo");

            migrationBuilder.DropTable(
                name: "EndorserInfo");

            migrationBuilder.DropTable(
                name: "HistoryEndorseeInfo");

            migrationBuilder.DropTable(
                name: "HistoryEndorserInfo");

            migrationBuilder.DropTable(
                name: "HolderInfo");

            migrationBuilder.DropTable(
                name: "PayeeInfo");

            migrationBuilder.DropTable(
                name: "Proof");

            migrationBuilder.DropTable(
                name: "ReturnInfo");

            migrationBuilder.DropTable(
                name: "EndorserSignedSignaturePayload");

            migrationBuilder.DropTable(
                name: "EndorsementHistory");

            migrationBuilder.DropTable(
                name: "DepositCheckInfo");

            migrationBuilder.DropTable(
                name: "UserSignedSignaturePayload");

            migrationBuilder.DropTable(
                name: "ReturnCheckInfo");

            migrationBuilder.DropTable(
                name: "EndorseSignedInfo");

            migrationBuilder.DropTable(
                name: "UserUnsignedData");

            migrationBuilder.DropTable(
                name: "UserSignedInfo");

            migrationBuilder.DropTable(
                name: "CheckDBExs");
        }
    }
}
