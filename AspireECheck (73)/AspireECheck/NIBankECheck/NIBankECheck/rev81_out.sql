IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
CREATE TABLE [AspNetRoles] (
    [Id] nvarchar(450) NOT NULL,
    [Name] nvarchar(256) NULL,
    [NormalizedName] nvarchar(256) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
);

CREATE TABLE [AspNetUsers] (
    [Id] nvarchar(450) NOT NULL,
    [uid] nvarchar(15) NOT NULL,
    [upass] nvarchar(50) NULL,
    [uallowed] nvarchar(200) NULL,
    [ucontrol] nvarchar(254) NULL,
    [urel] nvarchar(50) NULL,
    [umacro] nvarchar(100) NULL,
    [udate] nvarchar(15) NULL,
    [ustatus] nvarchar(50) NULL,
    [utime] varchar(15) NULL,
    [sealcode] nvarchar(50) NULL,
    [msealcode] varchar(50) NULL,
    [businesscode] nvarchar(1024) NULL,
    [mbusinesscode] nvarchar(100) NULL,
    [companycode] nvarchar(500) NULL,
    [uname] nvarchar(50) NULL,
    [ugroup] nvarchar(50) NULL,
    [clientip] nvarchar(16) NULL,
    [ubuild] nvarchar(20) NULL,
    [initials] nvarchar(1) NULL,
    [niLoginErrorTimes] nvarchar(3) NULL,
    [niChkLoginDate] nvarchar(8) NULL,
    [niChkSuspendStatus] nvarchar(1) NULL,
    [niChgPassDate] nvarchar(8) NULL,
    [niChgPassList] nvarchar(1024) NULL,
    [niApproveStatus] nvarchar(20) NULL,
    [niApproveData] nvarchar(100) NULL,
    [res1] nvarchar(100) NULL,
    [res2] nvarchar(100) NULL,
    [res3] nvarchar(100) NULL,
    [res4] nvarchar(100) NULL,
    [res5] nvarchar(100) NULL,
    [lastWorkDate] nvarchar(15) NULL,
    [RefreshToken] nvarchar(max) NULL,
    [RefreshTokenExpiryTime] datetimeoffset NOT NULL,
    [UserName] nvarchar(256) NULL,
    [NormalizedUserName] nvarchar(256) NULL,
    [Email] nvarchar(256) NULL,
    [NormalizedEmail] nvarchar(256) NULL,
    [EmailConfirmed] bit NOT NULL,
    [PasswordHash] nvarchar(max) NULL,
    [SecurityStamp] nvarchar(max) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    [PhoneNumber] nvarchar(max) NULL,
    [PhoneNumberConfirmed] bit NOT NULL,
    [TwoFactorEnabled] bit NOT NULL,
    [LockoutEnd] datetimeoffset NULL,
    [LockoutEnabled] bit NOT NULL,
    [AccessFailedCount] int NOT NULL,
    CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
);

CREATE TABLE [BankInfoDBs] (
    [Id] bigint NOT NULL IDENTITY,
    [Code] nvarchar(7) NOT NULL,
    [Name] nvarchar(80) NOT NULL,
    [MobileIP] nvarchar(max) NULL,
    [WebIP] nvarchar(max) NULL,
    [OtherIP] nvarchar(max) NULL,
    [CloseBegin] datetimeoffset NULL,
    [CloseEnd] datetimeoffset NULL,
    [bankPlace] nvarchar(5) NULL,
    [bankTel] nvarchar(15) NULL,
    CONSTRAINT [PK_BankInfoDBs] PRIMARY KEY ([Id])
);

CREATE TABLE [CheckDBExs] (
    [Id] bigint NOT NULL IDENTITY,
    [paidstatus] nvarchar(10) NOT NULL,
    [bizDate] nvarchar(8) NOT NULL,
    [prsnClrgD] nvarchar(8) NOT NULL,
    [checkStatus] nvarchar(20) NOT NULL,
    [p3PendingSince] datetimeoffset NULL,
    [lastP4QueryAt] datetimeoffset NULL,
    [orgSeqNo] nvarchar(max) NULL,
    [orgSourceID] nvarchar(max) NULL,
    [orgTxDateTime] nvarchar(max) NULL,
    [RowRevision] rowversion NULL,
    [payingBkCod] nvarchar(9) NOT NULL,
    [drwrAcctNo] nvarchar(9) NOT NULL,
    [checkNo] nvarchar(9) NOT NULL,
    [checkD] nvarchar(8) NOT NULL,
    [currCod] nvarchar(3) NOT NULL,
    [amt] bigint NOT NULL,
    [checkType] nvarchar(2) NOT NULL,
    CONSTRAINT [PK_CheckDBExs] PRIMARY KEY ([Id])
);

CREATE TABLE [CheckInfoDBs] (
    [Id] bigint NOT NULL IDENTITY,
    [IssueDate] datetimeoffset NOT NULL,
    [prsnClrgD] nvarchar(8) NOT NULL,
    [comment] nvarchar(max) NOT NULL,
    [txType3_1] nvarchar(2) NOT NULL,
    [txType4_1] nvarchar(2) NOT NULL,
    [discntBkCod] nvarchar(7) NULL,
    [discntAcctNo] nvarchar(7) NULL,
    [discntID] nvarchar(16) NULL,
    [checkstatus3] nvarchar(2) NULL,
    [txType1_1] nvarchar(2) NOT NULL,
    [RowRevision] rowversion NULL,
    [checkNo] nvarchar(9) NOT NULL,
    [checkstatus] nvarchar(10) NOT NULL,
    [paidstatus] nvarchar(10) NOT NULL,
    [drwrAcctNo] nvarchar(9) NOT NULL,
    [drwr] nvarchar(160) NOT NULL,
    [drwrID] nvarchar(10) NOT NULL,
    [payingBkCod] nvarchar(9) NOT NULL,
    [checkD] nvarchar(8) NOT NULL,
    [currCod] nvarchar(3) NOT NULL,
    [amt] int NOT NULL,
    [checkType] nvarchar(2) NOT NULL,
    [chTmplt] nvarchar(1) NOT NULL,
    [payeeBkCod] nvarchar(7) NOT NULL,
    [payeeAcctInfo] nvarchar(16) NOT NULL,
    [payeeOnly] bit NOT NULL,
    [payingPlace] nvarchar(5) NOT NULL,
    [payingBkName] nvarchar(80) NOT NULL,
    [payingBkTel] nvarchar(20) NOT NULL,
    [trnsfDate] nvarchar(8) NOT NULL,
    [endorser] nvarchar(160) NOT NULL,
    [endorsID] nvarchar(10) NOT NULL,
    [assignID] nvarchar(10) NOT NULL,
    [payeeNo] nvarchar(2) NOT NULL,
    [payeeIdNo] nvarchar(534) NOT NULL,
    [userSigValue] nvarchar(344) NOT NULL,
    [endrserSigValue] nvarchar(344) NOT NULL,
    [bankSigValue] nvarchar(344) NOT NULL,
    CONSTRAINT [PK_CheckInfoDBs] PRIMARY KEY ([Id])
);

CREATE TABLE [ControllerTrace] (
    [ControllerTraceId] bigint NOT NULL IDENTITY,
    [ControllerName] nvarchar(75) NULL,
    [ActionName] nvarchar(75) NULL,
    [RouteName] nvarchar(75) NULL,
    [P_Name] nvarchar(200) NULL,
    [P_IsAuthenticated] bit NULL,
    [Index1] nvarchar(450) NULL,
    [Index2] nvarchar(450) NULL,
    [Req_Path] nvarchar(500) NULL,
    [Req_Query] nvarchar(2000) NULL,
    [Req_Protocal] nvarchar(25) NULL,
    [Req_Timestamp] datetimeoffset NULL,
    [Req_LocalIP] nvarchar(50) NULL,
    [Req_LocalPort] nvarchar(50) NULL,
    [Req_RemoteIP] nvarchar(50) NULL,
    [Req_RemotePort] nvarchar(50) NULL,
    [Req_Method] nvarchar(25) NULL,
    [Req_Scheme] nvarchar(25) NULL,
    [Req_ContentType] nvarchar(300) NULL,
    [Res_Code] nvarchar(50) NULL,
    [Res_Note] nvarchar(1000) NULL,
    CONSTRAINT [PK_ControllerTrace] PRIMARY KEY ([ControllerTraceId])
);

CREATE TABLE [NIDictionary] (
    [Id] bigint NOT NULL IDENTITY,
    [Volumn] nvarchar(500) NULL,
    [Key] nvarchar(450) NULL,
    [Value] nvarchar(max) NULL,
    [RowRevision] rowversion NULL,
    CONSTRAINT [PK_NIDictionary] PRIMARY KEY ([Id])
);

CREATE TABLE [PayeeReferences] (
    [Id] bigint NOT NULL IDENTITY,
    [holderName] nvarchar(450) NOT NULL,
    [refCount] bigint NOT NULL,
    [lastRef] datetimeoffset NULL,
    [drwrAcctNo] nvarchar(9) NOT NULL,
    [payingBkCod] nvarchar(9) NOT NULL,
    [payeeBkCod] nvarchar(7) NOT NULL,
    [payeeAcctInfo] nvarchar(16) NOT NULL,
    [payeeNo] nvarchar(2) NOT NULL,
    [payeeIdNo] nvarchar(534) NOT NULL,
    CONSTRAINT [PK_PayeeReferences] PRIMARY KEY ([Id])
);

CREATE TABLE [PendingIssuanceDBs] (
    [Id] bigint NOT NULL IDENTITY,
    [AccountId] nvarchar(50) NOT NULL,
    [CreatedByKid] nvarchar(50) NOT NULL,
    [CreatedAt] datetimeoffset NOT NULL,
    [ExpiresAt] datetimeoffset NOT NULL,
    [Status] nvarchar(450) NOT NULL,
    [CheckStatusDisplay] nvarchar(30) NULL,
    [UnsignedPayloadBase64] nvarchar(max) NOT NULL,
    [PartialSignedCmsBase64] nvarchar(max) NULL,
    [NextSignerIndex] int NOT NULL,
    [FinalCheckNo] nvarchar(20) NULL,
    [RowRevision] rowversion NULL,
    CONSTRAINT [PK_PendingIssuanceDBs] PRIMARY KEY ([Id])
);

CREATE TABLE [SignedDataMsgDBs] (
    [Id] bigint NOT NULL IDENTITY,
    [sourceID] nvarchar(7) NOT NULL,
    [destID] nvarchar(7) NOT NULL,
    [rCode] nvarchar(4) NOT NULL,
    [rCodeDesc] nvarchar(300) NOT NULL,
    [seqNo] nvarchar(10) NULL,
    [time] nvarchar(max) NOT NULL,
    [flagType] bit NOT NULL,
    [msgJsonRequest] nvarchar(max) NULL,
    [msgJsonReply] nvarchar(max) NULL,
    [RequestDateTime] datetimeoffset NULL,
    [ReplyDateTime] datetimeoffset NULL,
    [msgCode] nvarchar(max) NOT NULL,
    [ResponseStatusCode] int NULL,
    [txDateTime] nvarchar(14) NOT NULL,
    [RowRevision] rowversion NULL,
    [bizDate] nvarchar(8) NOT NULL,
    [checkStatus] nvarchar(20) NOT NULL,
    [objectName] nvarchar(256) NOT NULL,
    CONSTRAINT [PK_SignedDataMsgDBs] PRIMARY KEY ([Id])
);

CREATE TABLE [UnsignedData10DBs] (
    [Id] bigint NOT NULL IDENTITY,
    [ProcessDate] datetimeoffset NULL,
    [ReceiveDate] datetimeoffset NULL,
    [content] nvarchar(max) NULL,
    [ProcessStatus] nvarchar(max) NULL,
    [paidInfoN] nvarchar(6) NOT NULL,
    [paidInfoTotal] nvarchar(14) NOT NULL,
    [paidInfoD] nvarchar(8) NOT NULL,
    [paidBkCod] nvarchar(8) NOT NULL,
    [paidInfoFTP] nvarchar(15) NOT NULL,
    [paidInfoFile] nvarchar(9) NOT NULL,
    [paidInfoFileTime] nvarchar(25) NOT NULL,
    [comment] nvarchar(80) NOT NULL,
    CONSTRAINT [PK_UnsignedData10DBs] PRIMARY KEY ([Id])
);

CREATE TABLE [AspNetRoleClaims] (
    [Id] int NOT NULL IDENTITY,
    [RoleId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [AspNetUserClaims] (
    [Id] int NOT NULL IDENTITY,
    [UserId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [AspNetUserLogins] (
    [LoginProvider] nvarchar(450) NOT NULL,
    [ProviderKey] nvarchar(450) NOT NULL,
    [ProviderDisplayName] nvarchar(max) NULL,
    [UserId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
    CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [AspNetUserRoles] (
    [UserId] nvarchar(450) NOT NULL,
    [RoleId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
    CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [AspNetUserTokens] (
    [UserId] nvarchar(450) NOT NULL,
    [LoginProvider] nvarchar(450) NOT NULL,
    [Name] nvarchar(450) NOT NULL,
    [Value] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
    CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [AliasDBs] (
    [Id] bigint NOT NULL IDENTITY,
    [Name] nvarchar(max) NOT NULL,
    [BankInfoDBId] bigint NOT NULL,
    CONSTRAINT [PK_AliasDBs] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AliasDBs_BankInfoDBs_BankInfoDBId] FOREIGN KEY ([BankInfoDBId]) REFERENCES [BankInfoDBs] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [DepositCheckInfo] (
    [Id] bigint NOT NULL IDENTITY,
    [CheckDBExId] bigint NULL,
    [userSignedSignature] nvarchar(max) NOT NULL,
    [endorserSignedSignature] nvarchar(max) NOT NULL,
    [exUserSigndValue] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_DepositCheckInfo] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_DepositCheckInfo_CheckDBExs_CheckDBExId] FOREIGN KEY ([CheckDBExId]) REFERENCES [CheckDBExs] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [EndorseSignedInfo] (
    [Id] bigint NOT NULL IDENTITY,
    [CheckDBExId] bigint NULL,
    [userSignedSignature] nvarchar(max) NOT NULL,
    [endorserSignedSignature] nvarchar(max) NOT NULL,
    [exUserSigndValue] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_EndorseSignedInfo] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EndorseSignedInfo_CheckDBExs_CheckDBExId] FOREIGN KEY ([CheckDBExId]) REFERENCES [CheckDBExs] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [ReturnCheckInfo] (
    [Id] bigint NOT NULL IDENTITY,
    [CheckDBExId] bigint NULL,
    CONSTRAINT [PK_ReturnCheckInfo] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ReturnCheckInfo_CheckDBExs_CheckDBExId] FOREIGN KEY ([CheckDBExId]) REFERENCES [CheckDBExs] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [UserSignedInfo] (
    [Id] bigint NOT NULL IDENTITY,
    [CheckDBExId] bigint NULL,
    [userSignedSignature] nvarchar(max) NOT NULL,
    [userSigndValue] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_UserSignedInfo] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_UserSignedInfo_CheckDBExs_CheckDBExId] FOREIGN KEY ([CheckDBExId]) REFERENCES [CheckDBExs] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [UserUnsignedData] (
    [Id] bigint NOT NULL IDENTITY,
    [CheckDBExId] bigint NULL,
    [memoList] nvarchar(235) NOT NULL,
    [comment] nvarchar(80) NOT NULL,
    [client_ip] nvarchar(15) NOT NULL,
    CONSTRAINT [PK_UserUnsignedData] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_UserUnsignedData_CheckDBExs_CheckDBExId] FOREIGN KEY ([CheckDBExId]) REFERENCES [CheckDBExs] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [BondDBs] (
    [Id] bigint NOT NULL IDENTITY,
    [BondDate] datetimeoffset NOT NULL,
    [CheckInfoDBId] bigint NOT NULL,
    [TenderingCode] nvarchar(30) NOT NULL,
    [TenderingID] nvarchar(10) NOT NULL,
    [TenderingName] nvarchar(80) NOT NULL,
    [Tender] nvarchar(30) NOT NULL,
    [TenderName] nvarchar(80) NOT NULL,
    [TenderNo] nvarchar(2) NOT NULL,
    [TenderingBK] nvarchar(7) NOT NULL,
    [TenderingAcct] nvarchar(16) NOT NULL,
    CONSTRAINT [PK_BondDBs] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_BondDBs_CheckInfoDBs_CheckInfoDBId] FOREIGN KEY ([CheckInfoDBId]) REFERENCES [CheckInfoDBs] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [EndorsementDBs] (
    [Id] bigint NOT NULL IDENTITY,
    [EndorseDate] datetimeoffset NOT NULL,
    [CheckInfoDBId] bigint NOT NULL,
    [endorser] nvarchar(160) NOT NULL,
    [enendorsID] nvarchar(10) NOT NULL,
    [endorseBank] nvarchar(9) NOT NULL,
    [endorseAcct] nvarchar(16) NOT NULL,
    [endrseIdNo] nvarchar(534) NOT NULL,
    [endrseeBkCod] nvarchar(7) NOT NULL,
    [endrseeAcctInfo] nvarchar(16) NOT NULL,
    CONSTRAINT [PK_EndorsementDBs] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EndorsementDBs_CheckInfoDBs_CheckInfoDBId] FOREIGN KEY ([CheckInfoDBId]) REFERENCES [CheckInfoDBs] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [EndorsementExtendedDBs] (
    [Id] bigint NOT NULL IDENTITY,
    [EndorseExtendedDate] datetimeoffset NOT NULL,
    [CheckInfoDBId] bigint NOT NULL,
    [endorser] nvarchar(160) NOT NULL,
    [enendorsID] nvarchar(10) NOT NULL,
    [endorseBank] nvarchar(9) NOT NULL,
    [endorseAcct] nvarchar(16) NOT NULL,
    [endrseIdNo] nvarchar(534) NOT NULL,
    [endrseeBkCod] nvarchar(7) NOT NULL,
    [endrseeAcctInfo] nvarchar(16) NOT NULL,
    [trnsfDate] nvarchar(8) NOT NULL,
    [endrseeNo] nvarchar(2) NOT NULL,
    [status] nvarchar(2) NOT NULL,
    CONSTRAINT [PK_EndorsementExtendedDBs] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EndorsementExtendedDBs_CheckInfoDBs_CheckInfoDBId] FOREIGN KEY ([CheckInfoDBId]) REFERENCES [CheckInfoDBs] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [ProofDBs] (
    [Id] bigint NOT NULL IDENTITY,
    [CheckInfoDBId] bigint NOT NULL,
    [ProofName] nvarchar(80) NOT NULL,
    [ProofNumber] nvarchar(50) NOT NULL,
    [ProofDate] nvarchar(8) NOT NULL,
    CONSTRAINT [PK_ProofDBs] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ProofDBs_CheckInfoDBs_CheckInfoDBId] FOREIGN KEY ([CheckInfoDBId]) REFERENCES [CheckInfoDBs] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [RefundInfoDBs] (
    [Id] bigint NOT NULL IDENTITY,
    [RefundInfoDate] datetimeoffset NOT NULL,
    [CheckInfoDBId] bigint NOT NULL,
    [ReFund] bit NOT NULL,
    [Bidders] nvarchar(10) NOT NULL,
    [BiddersAccount] nvarchar(16) NOT NULL,
    CONSTRAINT [PK_RefundInfoDBs] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_RefundInfoDBs_CheckInfoDBs_CheckInfoDBId] FOREIGN KEY ([CheckInfoDBId]) REFERENCES [CheckInfoDBs] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [URLParam] (
    [URLParamId] bigint NOT NULL IDENTITY,
    [tag] nvarchar(max) NULL,
    [value] nvarchar(max) NULL,
    [ControllerTraceId] bigint NULL,
    CONSTRAINT [PK_URLParam] PRIMARY KEY ([URLParamId]),
    CONSTRAINT [FK_URLParam_ControllerTrace_ControllerTraceId] FOREIGN KEY ([ControllerTraceId]) REFERENCES [ControllerTrace] ([ControllerTraceId])
);

CREATE TABLE [PendingIssuanceEventDBs] (
    [Id] bigint NOT NULL IDENTITY,
    [At] datetimeoffset NOT NULL,
    [ActorKid] nvarchar(50) NULL,
    [Action] nvarchar(20) NOT NULL,
    [Detail] nvarchar(300) NULL,
    [PendingIssuanceDBId] bigint NOT NULL,
    CONSTRAINT [PK_PendingIssuanceEventDBs] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_PendingIssuanceEventDBs_PendingIssuanceDBs_PendingIssuanceDBId] FOREIGN KEY ([PendingIssuanceDBId]) REFERENCES [PendingIssuanceDBs] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [PendingIssuanceSignerDBs] (
    [Id] bigint NOT NULL IDENTITY,
    [Order] int NOT NULL,
    [Kid] nvarchar(50) NOT NULL,
    [RoleLabel] nvarchar(50) NULL,
    [Status] nvarchar(max) NOT NULL,
    [ActedAt] datetimeoffset NULL,
    [PendingIssuanceDBId] bigint NOT NULL,
    CONSTRAINT [PK_PendingIssuanceSignerDBs] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_PendingIssuanceSignerDBs_PendingIssuanceDBs_PendingIssuanceDBId] FOREIGN KEY ([PendingIssuanceDBId]) REFERENCES [PendingIssuanceDBs] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [TxListItem] (
    [Id] bigint NOT NULL IDENTITY,
    [SignedDataMsgDBId] bigint NOT NULL,
    [prsnClrgD] nvarchar(8) NOT NULL,
    [txTransType] nvarchar(3) NOT NULL,
    [txDate] nvarchar(8) NOT NULL,
    [issueBkCod] nvarchar(9) NOT NULL,
    [issueAcctInfo] nvarchar(16) NOT NULL,
    [acceptBkCod] nvarchar(9) NOT NULL,
    [acceptAcctInfo] nvarchar(16) NOT NULL,
    [acceptNo] nvarchar(2) NOT NULL,
    [acceptIdNo] nvarchar(1078) NOT NULL,
    [issueTxResult] nvarchar(10) NOT NULL,
    [acceptTxResult] nvarchar(10) NOT NULL,
    [memoList] nvarchar(235) NOT NULL,
    [comment] nvarchar(80) NOT NULL,
    [checkNo] nvarchar(9) NOT NULL,
    [checkD] nvarchar(8) NOT NULL,
    [checkType] nvarchar(2) NOT NULL,
    [payingBkCod] nvarchar(9) NOT NULL,
    [drwrAcctNo] nvarchar(9) NOT NULL,
    CONSTRAINT [PK_TxListItem] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_TxListItem_SignedDataMsgDBs_SignedDataMsgDBId] FOREIGN KEY ([SignedDataMsgDBId]) REFERENCES [SignedDataMsgDBs] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [CheckBaseInfoForDeposit] (
    [Id] bigint NOT NULL IDENTITY,
    [DepositCheckInfoId] bigint NOT NULL,
    [checkNo] nvarchar(9) NOT NULL,
    [checkD] nvarchar(8) NOT NULL,
    [currCod] nvarchar(3) NOT NULL,
    [amt] bigint NOT NULL,
    [checkType] nvarchar(2) NOT NULL,
    [payingBkCod] nvarchar(9) NOT NULL,
    [drwrAcctNo] nvarchar(9) NOT NULL,
    CONSTRAINT [PK_CheckBaseInfoForDeposit] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_CheckBaseInfoForDeposit_DepositCheckInfo_DepositCheckInfoId] FOREIGN KEY ([DepositCheckInfoId]) REFERENCES [DepositCheckInfo] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [HolderInfo] (
    [Id] bigint NOT NULL IDENTITY,
    [DepositCheckInfoId] bigint NOT NULL,
    [holderName] nvarchar(1068) NOT NULL,
    [holderNo] nvarchar(10) NOT NULL,
    [holderBkCod] nvarchar(9) NOT NULL,
    [holderAcctNo] nvarchar(16) NOT NULL,
    CONSTRAINT [PK_HolderInfo] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_HolderInfo_DepositCheckInfo_DepositCheckInfoId] FOREIGN KEY ([DepositCheckInfoId]) REFERENCES [DepositCheckInfo] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [EndorserSignedSignaturePayload] (
    [Id] bigint NOT NULL IDENTITY,
    [EndorseSignedInfoId] bigint NULL,
    [exUserSignValue] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_EndorserSignedSignaturePayload] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EndorserSignedSignaturePayload_EndorseSignedInfo_EndorseSignedInfoId] FOREIGN KEY ([EndorseSignedInfoId]) REFERENCES [EndorseSignedInfo] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [CheckBaseInfoForReturn] (
    [Id] bigint NOT NULL IDENTITY,
    [ReturnCheckInfoId] bigint NOT NULL,
    [checkNo] nvarchar(9) NOT NULL,
    [checkD] nvarchar(8) NOT NULL,
    [currCod] nvarchar(3) NOT NULL,
    [amt] bigint NOT NULL,
    [checkType] nvarchar(2) NOT NULL,
    [payingBkCod] nvarchar(9) NOT NULL,
    [drwrAcctNo] nvarchar(9) NOT NULL,
    CONSTRAINT [PK_CheckBaseInfoForReturn] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_CheckBaseInfoForReturn_ReturnCheckInfo_ReturnCheckInfoId] FOREIGN KEY ([ReturnCheckInfoId]) REFERENCES [ReturnCheckInfo] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [ReturnInfo] (
    [Id] bigint NOT NULL IDENTITY,
    [ReturnCheckInfoId] bigint NOT NULL,
    [returnBank] nvarchar(9) NOT NULL,
    [returnAcct] nvarchar(16) NOT NULL,
    CONSTRAINT [PK_ReturnInfo] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ReturnInfo_ReturnCheckInfo_ReturnCheckInfoId] FOREIGN KEY ([ReturnCheckInfoId]) REFERENCES [ReturnCheckInfo] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [UserSignedSignaturePayload] (
    [Id] bigint NOT NULL IDENTITY,
    [UserSignedInfoId] bigint NULL,
    CONSTRAINT [PK_UserSignedSignaturePayload] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_UserSignedSignaturePayload_UserSignedInfo_UserSignedInfoId] FOREIGN KEY ([UserSignedInfoId]) REFERENCES [UserSignedInfo] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [BankCheck] (
    [Id] bigint NOT NULL IDENTITY,
    [UserUnsignedDataId] bigint NOT NULL,
    [applicationName] nvarchar(1068) NOT NULL,
    [applicationID] nvarchar(10) NOT NULL,
    [applicationPurpCod] nvarchar(2) NOT NULL,
    [applicationPurpDesc] nvarchar(200) NOT NULL,
    CONSTRAINT [PK_BankCheck] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_BankCheck_UserUnsignedData_UserUnsignedDataId] FOREIGN KEY ([UserUnsignedDataId]) REFERENCES [UserUnsignedData] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [Bonds] (
    [Id] bigint NOT NULL IDENTITY,
    [UserUnsignedDataId] bigint NOT NULL,
    [tender] nvarchar(30) NOT NULL,
    [tenderingCode] nvarchar(30) NOT NULL,
    [tenderingID] nvarchar(10) NOT NULL,
    [tenderNo] nvarchar(2) NOT NULL,
    [bidders] nvarchar(10) NOT NULL,
    [biddersName] nvarchar(80) NOT NULL,
    [biddersAccount] nvarchar(16) NOT NULL,
    [applicationID] nvarchar(10) NOT NULL,
    [applicationName] nvarchar(1068) NOT NULL,
    CONSTRAINT [PK_Bonds] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Bonds_UserUnsignedData_UserUnsignedDataId] FOREIGN KEY ([UserUnsignedDataId]) REFERENCES [UserUnsignedData] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [CheckInfo] (
    [Id] bigint NOT NULL IDENTITY,
    [UserUnsignedDataId] bigint NOT NULL,
    [payeeOnly] bit NOT NULL,
    [payingPlace] nvarchar(5) NOT NULL,
    [payingBkName] nvarchar(80) NOT NULL,
    [payingBkTel] nvarchar(20) NOT NULL,
    [drwr] nvarchar(1068) NOT NULL,
    [drwrPlace] nvarchar(5) NOT NULL,
    [maskName] nvarchar(1068) NOT NULL,
    CONSTRAINT [PK_CheckInfo] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_CheckInfo_UserUnsignedData_UserUnsignedDataId] FOREIGN KEY ([UserUnsignedDataId]) REFERENCES [UserUnsignedData] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [DiscntInfo] (
    [Id] bigint NOT NULL IDENTITY,
    [UserUnsignedDataId] bigint NOT NULL,
    [discntBkCod] nvarchar(9) NOT NULL,
    [discntAcctNo] nvarchar(16) NOT NULL,
    [discntID] nvarchar(10) NOT NULL,
    CONSTRAINT [PK_DiscntInfo] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_DiscntInfo_UserUnsignedData_UserUnsignedDataId] FOREIGN KEY ([UserUnsignedDataId]) REFERENCES [UserUnsignedData] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [EndorsementHistory] (
    [Id] bigint NOT NULL IDENTITY,
    [UserUnsignedDataId] bigint NOT NULL,
    [trnsfDate] nvarchar(8) NOT NULL,
    [userSigValue] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_EndorsementHistory] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EndorsementHistory_UserUnsignedData_UserUnsignedDataId] FOREIGN KEY ([UserUnsignedDataId]) REFERENCES [UserUnsignedData] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [Proof] (
    [Id] bigint NOT NULL IDENTITY,
    [UserUnsignedDataId] bigint NOT NULL,
    [proofName] nvarchar(80) NOT NULL,
    [proofNumber] nvarchar(50) NOT NULL,
    [proofDate] nvarchar(8) NOT NULL,
    [attachFile] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_Proof] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Proof_UserUnsignedData_UserUnsignedDataId] FOREIGN KEY ([UserUnsignedDataId]) REFERENCES [UserUnsignedData] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [ProofAttachFiles] (
    [Id] bigint NOT NULL IDENTITY,
    [ProofId] bigint NOT NULL,
    [FileContent] nvarchar(max) NOT NULL,
    [FileOrder] int NOT NULL,
    [CreateDateTime] datetimeoffset NOT NULL,
    CONSTRAINT [PK_ProofAttachFiles] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ProofAttachFiles_ProofDBs_ProofId] FOREIGN KEY ([ProofId]) REFERENCES [ProofDBs] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [CheckBaseInfoForEndorser] (
    [Id] bigint NOT NULL IDENTITY,
    [EndorserSignedSignaturePayloadId] bigint NOT NULL,
    [checkNo] nvarchar(9) NOT NULL,
    [checkD] nvarchar(8) NOT NULL,
    [currCod] nvarchar(3) NOT NULL,
    [amt] bigint NOT NULL,
    [checkType] nvarchar(2) NOT NULL,
    [payingBkCod] nvarchar(9) NOT NULL,
    [drwrAcctNo] nvarchar(9) NOT NULL,
    CONSTRAINT [PK_CheckBaseInfoForEndorser] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_CheckBaseInfoForEndorser_EndorserSignedSignaturePayload_EndorserSignedSignaturePayloadId] FOREIGN KEY ([EndorserSignedSignaturePayloadId]) REFERENCES [EndorserSignedSignaturePayload] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [EndorseeInfo] (
    [Id] bigint NOT NULL IDENTITY,
    [EndorserSignedSignaturePayloadId] bigint NOT NULL,
    [endorseeBkCod] nvarchar(9) NOT NULL,
    [endorseeAcctInfo] nvarchar(16) NOT NULL,
    [endorseeNo] nvarchar(2) NOT NULL,
    [endorseeIdNo] nvarchar(1068) NOT NULL,
    CONSTRAINT [PK_EndorseeInfo] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EndorseeInfo_EndorserSignedSignaturePayload_EndorserSignedSignaturePayloadId] FOREIGN KEY ([EndorserSignedSignaturePayloadId]) REFERENCES [EndorserSignedSignaturePayload] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [EndorserInfo] (
    [Id] bigint NOT NULL IDENTITY,
    [EndorserSignedSignaturePayloadId] bigint NOT NULL,
    [endorserName] nvarchar(1068) NOT NULL,
    [endorserBank] nvarchar(9) NOT NULL,
    [endorserAcct] nvarchar(16) NOT NULL,
    [trnsfDate] nvarchar(8) NOT NULL,
    CONSTRAINT [PK_EndorserInfo] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EndorserInfo_EndorserSignedSignaturePayload_EndorserSignedSignaturePayloadId] FOREIGN KEY ([EndorserSignedSignaturePayloadId]) REFERENCES [EndorserSignedSignaturePayload] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [CheckBaseInfoForUserSigned] (
    [Id] bigint NOT NULL IDENTITY,
    [UserSignedSignaturePayloadId] bigint NOT NULL,
    [checkNo] nvarchar(9) NOT NULL,
    [checkD] nvarchar(8) NOT NULL,
    [currCod] nvarchar(3) NOT NULL,
    [amt] bigint NOT NULL,
    [checkType] nvarchar(2) NOT NULL,
    [payingBkCod] nvarchar(9) NOT NULL,
    [drwrAcctNo] nvarchar(9) NOT NULL,
    CONSTRAINT [PK_CheckBaseInfoForUserSigned] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_CheckBaseInfoForUserSigned_UserSignedSignaturePayload_UserSignedSignaturePayloadId] FOREIGN KEY ([UserSignedSignaturePayloadId]) REFERENCES [UserSignedSignaturePayload] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [PayeeInfo] (
    [Id] bigint NOT NULL IDENTITY,
    [UserSignedSignaturePayloadId] bigint NOT NULL,
    [payeeBkCod] nvarchar(9) NOT NULL,
    [payeeAcctInfo] nvarchar(16) NOT NULL,
    [payeeNo] nvarchar(2) NOT NULL,
    [payeeIdNo] nvarchar(1068) NOT NULL,
    CONSTRAINT [PK_PayeeInfo] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_PayeeInfo_UserSignedSignaturePayload_UserSignedSignaturePayloadId] FOREIGN KEY ([UserSignedSignaturePayloadId]) REFERENCES [UserSignedSignaturePayload] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [HistoryEndorseeInfo] (
    [Id] bigint NOT NULL IDENTITY,
    [EndorsementHistoryId] bigint NOT NULL,
    [endorseeBkCod] nvarchar(9) NOT NULL,
    [endorseeAcctInfo] nvarchar(16) NOT NULL,
    [maskName] nvarchar(1068) NOT NULL,
    [endorseeMemo] nvarchar(100) NOT NULL,
    CONSTRAINT [PK_HistoryEndorseeInfo] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_HistoryEndorseeInfo_EndorsementHistory_EndorsementHistoryId] FOREIGN KEY ([EndorsementHistoryId]) REFERENCES [EndorsementHistory] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [HistoryEndorserInfo] (
    [Id] bigint NOT NULL IDENTITY,
    [EndorsementHistoryId] bigint NOT NULL,
    [endorserName] nvarchar(1068) NOT NULL,
    [endorserBank] nvarchar(9) NOT NULL,
    [endorserAcct] nvarchar(16) NOT NULL,
    CONSTRAINT [PK_HistoryEndorserInfo] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_HistoryEndorserInfo_EndorsementHistory_EndorsementHistoryId] FOREIGN KEY ([EndorsementHistoryId]) REFERENCES [EndorsementHistory] ([Id]) ON DELETE CASCADE
);

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Key', N'Value', N'Volumn') AND [object_id] = OBJECT_ID(N'[NIDictionary]'))
    SET IDENTITY_INSERT [NIDictionary] ON;
INSERT INTO [NIDictionary] ([Id], [Key], [Value], [Volumn])
VALUES (CAST(-2 AS bigint), N'user', N'uu', N'AddRoles'),
(CAST(-1 AS bigint), N'uu', N'super', N'AddRoles');
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Key', N'Value', N'Volumn') AND [object_id] = OBJECT_ID(N'[NIDictionary]'))
    SET IDENTITY_INSERT [NIDictionary] OFF;

CREATE INDEX [IX_AliasDBs_BankInfoDBId] ON [AliasDBs] ([BankInfoDBId]);

CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);

CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL;

CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);

CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);

CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);

CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);

CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL;

CREATE UNIQUE INDEX [IX_BankCheck_UserUnsignedDataId] ON [BankCheck] ([UserUnsignedDataId]);

CREATE INDEX [IX_BondDBs_CheckInfoDBId] ON [BondDBs] ([CheckInfoDBId]);

CREATE UNIQUE INDEX [IX_Bonds_UserUnsignedDataId] ON [Bonds] ([UserUnsignedDataId]);

CREATE UNIQUE INDEX [IX_CheckBaseInfoForDeposit_DepositCheckInfoId] ON [CheckBaseInfoForDeposit] ([DepositCheckInfoId]);

CREATE UNIQUE INDEX [IX_CheckBaseInfoForEndorser_EndorserSignedSignaturePayloadId] ON [CheckBaseInfoForEndorser] ([EndorserSignedSignaturePayloadId]);

CREATE UNIQUE INDEX [IX_CheckBaseInfoForReturn_ReturnCheckInfoId] ON [CheckBaseInfoForReturn] ([ReturnCheckInfoId]);

CREATE UNIQUE INDEX [IX_CheckBaseInfoForUserSigned_UserSignedSignaturePayloadId] ON [CheckBaseInfoForUserSigned] ([UserSignedSignaturePayloadId]);

CREATE INDEX [IX_CheckDBEx_CheckNo] ON [CheckDBExs] ([checkNo]);

CREATE INDEX [IX_CheckDBEx_DrwrAcctNo] ON [CheckDBExs] ([drwrAcctNo]);

CREATE INDEX [IX_CheckDBEx_PayingBkCod] ON [CheckDBExs] ([payingBkCod]);

CREATE UNIQUE INDEX [IX_CheckInfo_UserUnsignedDataId] ON [CheckInfo] ([UserUnsignedDataId]);

CREATE INDEX [IX_CheckInfoBase_drwrAcctNo] ON [CheckInfoDBs] ([drwrAcctNo]);

CREATE INDEX [IX_ControllerTraceId_Index1] ON [ControllerTrace] ([Index1]);

CREATE INDEX [IX_ControllerTraceId_Index2] ON [ControllerTrace] ([Index2]);

CREATE UNIQUE INDEX [IX_DepositCheckInfo_CheckDBExId] ON [DepositCheckInfo] ([CheckDBExId]) WHERE [CheckDBExId] IS NOT NULL;

CREATE UNIQUE INDEX [IX_DiscntInfo_UserUnsignedDataId] ON [DiscntInfo] ([UserUnsignedDataId]);

CREATE UNIQUE INDEX [IX_EndorseeInfo_EndorserSignedSignaturePayloadId] ON [EndorseeInfo] ([EndorserSignedSignaturePayloadId]);

CREATE INDEX [IX_EndorsementDBs_CheckInfoDBId] ON [EndorsementDBs] ([CheckInfoDBId]);

CREATE INDEX [IX_EndorsementExtendedDBs_CheckInfoDBId] ON [EndorsementExtendedDBs] ([CheckInfoDBId]);

CREATE INDEX [IX_EndorsementHistory_UserUnsignedDataId] ON [EndorsementHistory] ([UserUnsignedDataId]);

CREATE UNIQUE INDEX [IX_EndorserInfo_EndorserSignedSignaturePayloadId] ON [EndorserInfo] ([EndorserSignedSignaturePayloadId]);

CREATE UNIQUE INDEX [IX_EndorserSignedSignaturePayload_EndorseSignedInfoId] ON [EndorserSignedSignaturePayload] ([EndorseSignedInfoId]) WHERE [EndorseSignedInfoId] IS NOT NULL;

CREATE UNIQUE INDEX [IX_EndorseSignedInfo_CheckDBExId] ON [EndorseSignedInfo] ([CheckDBExId]) WHERE [CheckDBExId] IS NOT NULL;

CREATE UNIQUE INDEX [IX_HistoryEndorseeInfo_EndorsementHistoryId] ON [HistoryEndorseeInfo] ([EndorsementHistoryId]);

CREATE UNIQUE INDEX [IX_HistoryEndorserInfo_EndorsementHistoryId] ON [HistoryEndorserInfo] ([EndorsementHistoryId]);

CREATE UNIQUE INDEX [IX_HolderInfo_DepositCheckInfoId] ON [HolderInfo] ([DepositCheckInfoId]);

CREATE INDEX [IX_NIDictionary_Key] ON [NIDictionary] ([Key]);

CREATE INDEX [IX_NIDictionary_Volumn] ON [NIDictionary] ([Volumn]);

CREATE UNIQUE INDEX [IX_PayeeInfo_UserSignedSignaturePayloadId] ON [PayeeInfo] ([UserSignedSignaturePayloadId]);

CREATE INDEX [IX_PayeeReferences_drwrAcctNo_payingBkCod_holderName] ON [PayeeReferences] ([drwrAcctNo], [payingBkCod], [holderName]) INCLUDE ([refCount], [lastRef]);

CREATE UNIQUE INDEX [IX_Unique_Payee_Reference] ON [PayeeReferences] ([holderName], [payeeAcctInfo], [payeeNo], [payeeIdNo], [payeeBkCod], [drwrAcctNo], [payingBkCod]);

CREATE INDEX [IX_PendingIssuanceDB_AccountId] ON [PendingIssuanceDBs] ([AccountId]);

CREATE INDEX [IX_PendingIssuanceDB_Status] ON [PendingIssuanceDBs] ([Status]);

CREATE INDEX [IX_PendingIssuanceEventDBs_PendingIssuanceDBId] ON [PendingIssuanceEventDBs] ([PendingIssuanceDBId]);

CREATE UNIQUE INDEX [IX_PendingIssuanceSignerDB_Order] ON [PendingIssuanceSignerDBs] ([PendingIssuanceDBId], [Order]);

CREATE INDEX [IX_Proof_UserUnsignedDataId] ON [Proof] ([UserUnsignedDataId]);

CREATE UNIQUE INDEX [IX_ProofAttachFiles_ProofId_FileOrder] ON [ProofAttachFiles] ([ProofId], [FileOrder]);

CREATE INDEX [IX_ProofDBs_CheckInfoDBId] ON [ProofDBs] ([CheckInfoDBId]);

CREATE UNIQUE INDEX [IX_RefundInfoDBs_CheckInfoDBId] ON [RefundInfoDBs] ([CheckInfoDBId]);

CREATE UNIQUE INDEX [IX_ReturnCheckInfo_CheckDBExId] ON [ReturnCheckInfo] ([CheckDBExId]) WHERE [CheckDBExId] IS NOT NULL;

CREATE UNIQUE INDEX [IX_ReturnInfo_ReturnCheckInfoId] ON [ReturnInfo] ([ReturnCheckInfoId]);

CREATE UNIQUE INDEX [IX_TxListItem_SignedDataMsgDBId] ON [TxListItem] ([SignedDataMsgDBId]);

CREATE INDEX [IX_URLParam_ControllerTraceId] ON [URLParam] ([ControllerTraceId]);

CREATE UNIQUE INDEX [IX_UserSignedInfo_CheckDBExId] ON [UserSignedInfo] ([CheckDBExId]) WHERE [CheckDBExId] IS NOT NULL;

CREATE UNIQUE INDEX [IX_UserSignedSignaturePayload_UserSignedInfoId] ON [UserSignedSignaturePayload] ([UserSignedInfoId]) WHERE [UserSignedInfoId] IS NOT NULL;

CREATE UNIQUE INDEX [IX_UserUnsignedData_CheckDBExId] ON [UserUnsignedData] ([CheckDBExId]) WHERE [CheckDBExId] IS NOT NULL;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20260928014510_rev81', N'10.0.9');

COMMIT;
GO

