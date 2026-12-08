using AutoMapper;
using NIECheck.Models;
using NIECheckCommon.Data;
using NIECheckCommon.Models;
using NIECheckCommon.Models.ECheckModels;
using NIECheckCommon.Models.ECheckModelsG.MapEx;
using NIECheckCommon.shared;
using System.Collections.Generic;
using MapEx = NIECheckCommon.Models.ECheckModelsG.MapEx;
using MapV06 = NIECheckCommon.Models;
namespace NIECheckCommon.Common
{
    /// <summary>
    /// AutoMapper 配置檔 - 定義所有資料模型之間的映射關係
    /// </summary>
    public class AutoMapperProfile : Profile
    {
        public AutoMapperProfile()
        {
            ConfigureGlobalSettings();
            ConfigureBasicMappings();
            ConfigureGenericMappings();
            ConfigureCheckInfoMappings();
            ConfigureCheckInfoReverseMappings();
            ConfigureFTPRecordMappings();

            CreateMapUnsignedPayloadToCheckInfoDB<UnsignedDataPayload1_1>();
            CreateMapUnsignedPayloadToCheckInfoDB<UnsignedDataPayload1_2>();


            ConfigureV09Mappings();
        }

        #region Global Settings

        /// <summary>
        /// 設定全域映射規則
        /// </summary>
        private void ConfigureGlobalSettings()
        {
            // 全域設定：忽略 null 值映射
            AllowNullCollections = true;
            AllowNullDestinationValues = true;
        }

        #endregion

        #region Basic Entity Mappings

        /// <summary>
        /// 基本實體雙向映射 (Domain ↔ DB)
        /// </summary>
        private void ConfigureBasicMappings()
        {
            // DTO ↔ Domain
            CreateMap<UserSignedPayload, UnsignedDataPayload0>();
            CreateMap<SignatureDto, Signature>().ReverseMap();

            // BranchInfo -> BankInfoDB
            CreateMap<BranchInfo, BankInfoDB>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.FullCode))
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.BranchName))
                .ForMember(dest => dest.bankTel, opt => opt.MapFrom(src => src.Phone))
                .ForMember(dest => dest.bankPlace, opt => opt.MapFrom(src => ResolvePlaceCodeFromAddress(src.Address)))
                .ForMember(dest => dest.listAliasDB, opt => opt.Ignore());



            // Domain ↔ DB (雙向，忽略 null)
            CreateBidirectionalMapWithNullCondition<Endorsement, EndorsementDB>();
            CreateBidirectionalMapWithNullCondition<EndorsementExtended, EndorsementExtendedDB>();
            //CreateBidirectionalMapWithNullCondition<Proof, ProofDB>();
            CreateBidirectionalMapWithNullCondition<Bond, BondDB>();
            CreateBidirectionalMapWithNullCondition<RefundInfo, RefundInfoDB>();
            CreateBidirectionalMapWithNullCondition<UnsignedDataPayload8_1, UnsignedData8DB>();
            // InGoingController.ConfirmPresent01 calls _mapper.Map<UnsignedData8DB>(payloadObj) where payloadObj
            // is request.TransData.userUnsignedData, typed ECheck.Models.API09.UserUnsignedData - an unrelated
            // class to UnsignedDataPayload8_1 above, even though it carries the exact same 8 fields
            // (prsnClrgN/prsnClrgTotal/prsnClrgD/payeeBkCod/prsnClrgFTP/prsnClrgFile/prsnClrgFileTime/comment).
            // No map existed for that source type, so the call threw AutoMapperMappingException at runtime.
            CreateMap<ECheck.Models.API09.UserUnsignedData, UnsignedData8DB>()
                .ApplyNullCondition();
            CreateBidirectionalMapWithNullCondition<UnsignedDataPayload10_1, UnsignedData10DB>();

            CreateMap<ECheck.Models.API11.UserUnsignedData, UnsignedData10DB>()
             .ApplyNullCondition();

            //CreateBidirectionalMapWithNullCondition<Dispatch, DispatchDto>();
            // Dispatch ↔ DispatchDto
            CreateMap<Dispatch, DispatchDto>()
                .ForMember(dest => dest.genericDecision,
                    opt => opt.MapFrom(src => src.genericDecision ?? new GenericDecision()))
                .ReverseMap()
                .ForMember(dest => dest.genericDecision,
                    opt => opt.MapFrom(src => src.genericDecision ?? new GenericDecision()))
                .ApplyNullCondition();

            CreateBidirectionalMapWithNullCondition<PaidFTPRecord, PaidFTPRecordDB>();
            // 特殊的 Endorsement 映射
            CreateMap<EndorsementExtendedDB, Endorsement>();
            CreateMap<Endorsement, EndorsementExtended>();
            CreateMap<EndorsementDB, Endorsement>();
            CreateMap<Endorsement, EndorsementDB>();

            // SignedDataMsg 映射
            CreateMap<SignedDataMsg, SignedData2_1Msg>()
                .ForMember(d => d.signedData, opt => opt.Ignore());

            CreateMap<SignedDataMsg, SignedDataResponseMsg>()
                .ForMember(d => d.txNo, opt => opt.MapFrom(s => s.txNo))
                .ForMember(d => d.time, opt => opt.Ignore());

            // ✅ 新增：ProofDTO ↔ ProofDB
            //CreateMap<ProofDTO, ProofDB>()
            //    .ForMember(dest => dest.Id, opt => opt.Ignore())
            //    .ForMember(dest => dest.ProofDate, opt => opt.Ignore())
            //    .ReverseMap()
            //    .ApplyNullCondition();

            CreateMap<ProofDTO, ProofDB>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.ProofDate, opt => opt.MapFrom(_ => DateTimeOffset.Now.ToString("yyyyMMdd")))
            .ForMember(dest => dest.listAttachFiles, opt => opt.MapFrom(src =>
                (src.AttachFiles ?? new List<string>())
                    .Select((file, index) => new ProofAttachFileDB
                    {
                        FileContent = file,
                        FileOrder = index,
                        CreateDateTime = DateTimeOffset.Now
                    })
                    .ToList()))
            .ReverseMap()
            .ForMember(dest => dest.AttachFiles, opt => opt.MapFrom(src =>
                (src.listAttachFiles ?? new List<ProofAttachFileDB>())
                    .OrderBy(x => x.FileOrder)
                    .Select(x => x.FileContent)
                    .ToList()))
            .ApplyNullCondition();

            // ✅ 新增：Proof ↔ ProofDB
            //CreateMap<Proof, ProofDB>()
            //   .ForMember(dest => dest.Id, opt => opt.Ignore())
            //   .ForMember(dest => dest.ProofDate, opt => opt.Ignore())
            //   .ReverseMap()
            //   .ApplyNullCondition();

            CreateMap<MapV06.Proof, ProofDB>()
             .ForMember(dest => dest.Id, opt => opt.Ignore())
             .ForMember(dest => dest.ProofDate, opt => opt.MapFrom(_ => DateTimeOffset.Now.ToString("yyyyMMdd")))
             .ForMember(dest => dest.listAttachFiles, opt => opt.MapFrom(src =>
                 (src.AttachFiles ?? new List<string>())
                     .Select((file, index) => new ProofAttachFileDB
                     {
                         FileContent = file,
                         FileOrder = index,
                         CreateDateTime = DateTimeOffset.Now
                     })
                     .ToList()))
             .ReverseMap()
             .ForMember(dest => dest.AttachFiles, opt => opt.MapFrom(src =>
                 (src.listAttachFiles ?? new List<ProofAttachFileDB>())
                     .OrderBy(x => x.FileOrder)
                     .Select(x => x.FileContent)
                     .ToList()))
             .ApplyNullCondition();


            // ✅ 新增：BondDTO ↔ BondDB
            CreateMap<BondDTO, BondDB>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.BondDate, opt => opt.MapFrom(_ => DateTimeOffset.Now.ToString("yyyyMMdd")))
                .ReverseMap()
                .ApplyNullCondition();

            
        }

        #endregion

        #region Generic Type Mappings

        /// <summary>
        /// 泛型類型映射
        /// </summary>
        private void ConfigureGenericMappings()
        {
            // 開放泛型對應 - 支援所有泛型組合
            CreateMap(typeof(SignedDataMultiSignatureDto<>), typeof(SignedDataMultiSignature<>))
                .ReverseMap();
        }

        #endregion

        #region ConfigureV09Mappings
        private void ConfigureV09Mappings()
        {

           // CreateMap<ECheck.Models.API01.UserSignedSignaturePayload, MapEx.UserSignedSignaturePayload >()
           //.ReverseMap()
           //.ApplyNullCondition();

          //  CreateMap<ECheck.Models.API02.UserSignedInfo, MapEx.UserSignedInfo>()
          //.ForMember(dest => dest.signedPayload, opt => opt.MapFrom(src => src.signedPayload))
          //.ReverseMap()
          //.ApplyNullCondition();

            // MapEx.UserSignedInfo.signedPayload is declared "new MapEx.UserSignedSignaturePayload?" (a
            // subclass of API02.UserSignedSignaturePayload - see CheckDBMapEx.cs), so mapping the
            // UserSignedInfo map above into that member needs its own API02 -> MapEx map for the nested
            // payload type. Only an API01 -> MapEx.UserSignedSignaturePayload map existed (below) - wrong
            // source type for this path - so mapping API02.UserSignedInfo -> MapEx.UserSignedInfo (e.g.
            // OutGoingController.SendCheck's checkInfoDB.userSignedInfo = _mapper.Map<MapEx.UserSignedInfo>(...))
            // threw AutoMapperMappingException "Error mapping types" on the signedPayload destination member.
            CreateMap<ECheck.Models.API02.UserSignedSignaturePayload, MapEx.UserSignedSignaturePayload>()
          .ForMember(dest => dest.checkBaseInfo, opt => opt.MapFrom(src => src.checkBaseInfo))
          .ForMember(dest => dest.payeeInfo, opt => opt.MapFrom(src => src.payeeInfo))
          .ReverseMap()
          .ApplyNullCondition();


            CreateMap<ECheck.Models.API02.UserSignedInfo, MapEx.UserSignedInfo>()
        .ForMember(dest => dest.signedPayload, opt => opt.MapFrom(src => src.signedPayload))
        .ReverseMap()
        .ApplyNullCondition();

            // depAccount-only sibling type (API2.cs UserSignedInfoDepAccount) -> MapEx.UserSignedInfo.
            // Same config as the shared UserSignedInfo map above, just with the depAccount-only
            // source type (userSigndValue not required). Used by IssueController's DepAccount
            // rollback/resend paths and InGoingController.ConfirmCheck02.
            CreateMap<ECheck.Models.API02.UserSignedInfoDepAccount, MapEx.UserSignedInfo>()
        .ForMember(dest => dest.signedPayload, opt => opt.MapFrom(src => src.signedPayload))
        .ReverseMap()
        .ApplyNullCondition();

            // BUGFIX: sibling-to-sibling map between the two UserSignedInfo shapes above was never
            // registered, even though they have identical member names/types (signedPayload,
            // userSignedSignature, userSigndValue - only userSigndValue's [Required]/nullability
            // differs). IssueController.UsrSigndCheck's DepAccount branch does
            // transData.userSignedInfo = _mapper.Map<API02.UserSignedInfoDepAccount>(userSignedInfo)
            // where userSignedInfo is the shared API02.UserSignedInfo built by
            // TransData<T>.ToUserSignedInfo() - with no map configured for this exact
            // (UserSignedInfo -> UserSignedInfoDepAccount) pair, that threw
            // AutoMapperMappingException "Missing type map configuration or unsupported mapping."
            // ReverseMap so the (less common) DepAccount -> plain direction also resolves, for
            // symmetry with the two maps above.
            CreateMap<ECheck.Models.API02.UserSignedInfo, ECheck.Models.API02.UserSignedInfoDepAccount>()
        .ReverseMap()
        .ApplyNullCondition();

            // MapEx.UserSignedSignaturePayload (just mapped above) itself "new"s checkBaseInfo/payeeInfo as
            // MapEx.CheckBaseInfoForUserSigned?/MapEx.PayeeInfo? (subclasses of API02.CheckBaseInfo/PayeeInfo
            // - see CheckDBMapEx.cs), each needing its own explicit map for the same reason as
            // signedPayload above. Only an API01 -> MapEx.CheckBaseInfoForUserSigned map existed (below,
            // wrong source type for this path); MapEx.PayeeInfo previously only had a map from
            // API07.QryPayeeInfo (a different, unrelated source type - see QueryPayeeInfo further down).
            CreateMap<ECheck.Models.API02.CheckBaseInfo, MapEx.CheckBaseInfoForUserSigned>()
          .ReverseMap()
          .ApplyNullCondition();

            CreateMap<ECheck.Models.API02.PayeeInfo, MapEx.PayeeInfo>()
          .ReverseMap()
          .ApplyNullCondition();

            CreateMap<ECheck.Models.API01.UserSignedSignaturePayload, ECheck.Models.API02.UserSignedSignaturePayload>()
            .ReverseMap()
            .ApplyNullCondition();

            CreateMap<ECheck.Models.API01.UserSignedSignaturePayload, ECheck.Models.API02.UserSignedSignaturePayload>()
              .ReverseMap()
              .ApplyNullCondition();

            // EndorseCheck (InGoingController.cs, txType=02 inbound notification) calls
            // ToTxListItem (API1.cs), which maps request.TransData (API01.EndorserSignedSignaturePayload)
            // through to this EndorserSignedSignaturePayload -> EndorserSignedSignaturePayload pair -
            // which by convention also needs a nested-member map for
            // EndorserSignedSignaturePayload.endorserInfo (API01.EndorserInfo) -> endorserInfo
            // (API02.EndorserInfo). Only the outer payload pairing was configured, so this nested pair
            // was missing - AutoMapper threw "Missing type map configuration or unsupported mapping."
            // (wrapped as "Error mapping types.") the moment it tried to build the execution plan for
            // the outer EndorserSignedSignaturePayload map. ECheck.Models.API01.EndorserInfo's 3rd field
            // is also named differently from API02.EndorserInfo ("endorserAcctInfo" vs "endorserAcct") -
            // an explicit ForMember is required both ways or that field would silently map to nothing.
            CreateMap<ECheck.Models.API01.EndorserInfo, ECheck.Models.API02.EndorserInfo>()
              .ForMember(dest => dest.endorserAcct, opt => opt.MapFrom(src => src.endorserAcctInfo))
              .ReverseMap()
              .ForMember(dest => dest.endorserAcctInfo, opt => opt.MapFrom(src => src.endorserAcct))
              .ApplyNullCondition();

            // Same outer map, next nested member: EndorserSignedSignaturePayload.endorseeInfo
            // (API01.EndorseeInfo -> API02.EndorseeInfo) had the identical gap as endorserInfo above -
            // ToEndorseSignedInfo (Request.cs) threw "Missing type map configuration or unsupported
            // mapping." on this member next, once endorserInfo's own map was added. Unlike
            // EndorserInfo, every field here already matches by name (endorseeBkCod/endorseeAcctInfo/
            // endorseeNo/endorseeIdNo are spelled the same in both API01 and API02), so no ForMember
            // is needed.
            CreateMap<ECheck.Models.API01.EndorseeInfo, ECheck.Models.API02.EndorseeInfo>()
              .ReverseMap()
              .ApplyNullCondition();

            CreateMap<ECheck.Models.API01.EndorserSignedSignaturePayload, ECheck.Models.API02.EndorserSignedSignaturePayload>()
             .ReverseMap()
             .ApplyNullCondition();

            CreateMap<ECheck.Models.API01.CheckBaseInfo, MapEx.CheckBaseInfoForUserSigned>()
            .ReverseMap()
            .ApplyNullCondition();

            CreateMap<ECheck.Models.API01.CheckBaseInfo, MapEx.CheckBaseInfoForEndorser>()
           .ReverseMap()
           .ApplyNullCondition();

            CreateMap<ECheck.Models.API01.CheckBaseInfo, MapEx.CheckBaseInfoForDeposit>()
          .ReverseMap()
          .ApplyNullCondition();


            CreateMap<ECheck.Models.API05.CheckBaseInfo, MapEx.CheckBaseInfoForDeposit>()
        .ReverseMap()
        .ApplyNullCondition();

            CreateMap<ECheck.Models.API01.CheckBaseInfo, ECheck.Models.API02.CheckBaseInfo>()
            .ReverseMap()
            .ApplyNullCondition();

            // Sibling of the CheckBaseInfo map above - both are nested inside UserSignedSignaturePayload
            // (API01.UserSignedSignaturePayload.payeeInfo / API02...payeeInfo). Without this, mapping
            // UserSignedSignaturePayload API01 -> API02 (e.g. TransData<T>.ToUserSignedInfo in Request.cs)
            // throws AutoMapperMappingException "Error mapping types" on the payeeInfo destination member,
            // since AutoMapper has no configured map for the nested PayeeInfo type even though the two
            // PayeeInfo classes are structurally identical.
            CreateMap<ECheck.Models.API01.PayeeInfo, ECheck.Models.API02.PayeeInfo>()
            .ReverseMap()
            .ApplyNullCondition();

            CreateMap<ECheck.Models.API02.CheckBaseInfo, ECheck.Models.API05.CheckBaseInfo>()
            .ReverseMap()
            .ApplyNullCondition();

            // BUGFIX: checkInfoDBNew.userSignedInfo.signedPayload.checkBaseInfo (IssueController.cs
            // AlterCheck01) is statically MapEx.CheckBaseInfoForUserSigned - MapEx.UserSignedInfo "new"s
            // signedPayload as MapEx.UserSignedSignaturePayload, which itself "new"s checkBaseInfo as
            // MapEx.CheckBaseInfoForUserSigned (see CheckDBMapEx.cs). The map above is keyed on the
            // exact source type ECheck.Models.API02.CheckBaseInfo, which Map<TDestination>(object source)
            // resolves by source.GetType() at runtime - it does not cover this derived type, so mapping
            // checkInfoDBNew.userSignedInfo.signedPayload.checkBaseInfo straight to
            // ECheck.Models.API05.CheckBaseInfo throws AutoMapperMappingException "Missing type map
            // configuration or unsupported mapping." without this explicit map, same as the
            // CheckBaseInfoForUserSigned maps above for the same underlying reason.
            CreateMap<MapEx.CheckBaseInfoForUserSigned, ECheck.Models.API05.CheckBaseInfo>()
            .ReverseMap()
            .ApplyNullCondition();

            CreateMap<ECheck.Models.API02.CheckBaseInfo, MapEx.CheckDBEx>()
           .ReverseMap()
           .ApplyNullCondition();

            CreateMap<MapEx.CheckBaseInfoForUserSigned, MapEx.CheckDBEx>()
             .ReverseMap()
             .ApplyNullCondition();
           
            CreateMap<ECheck.Models.API01.BankCheck, ECheck.Models.API02.BankCheck>().ReverseMap().ApplyNullCondition();
            CreateMap<ECheck.Models.API01.Bonds, ECheck.Models.API02.Bonds>().ReverseMap().ApplyNullCondition();
            CreateMap<ECheck.Models.API01.Proof, ECheck.Models.API02.Proof>().ReverseMap().ApplyNullCondition();

            CreateMap<ECheck.Models.API01.BankCheck, MapEx.BankCheck>().ReverseMap().ApplyNullCondition();
            CreateMap<ECheck.Models.API01.Bonds, MapEx.Bonds>().ReverseMap().ApplyNullCondition();
            CreateMap<ECheck.Models.API01.Proof, MapEx.Proof>().ReverseMap().ApplyNullCondition();

            CreateMap<ECheck.Models.API02.Proof, MapEx.Proof>().ReverseMap().ApplyNullCondition();

            CreateMap<ECheck.Models.API01.UserUnsignedData, MapEx.UserUnsignedData>()
            .ReverseMap()
            .ApplyNullCondition();

           

            // MapEx.UserUnsignedData (below, ConfigureCheckDBExMappings) "new"s checkInfo as MapEx.CheckInfo?
            // (a subclass of API02.CheckInfo - see CheckDBMapEx.cs), needing its own explicit map for the
            // same reason bonds/proofs/bankCheck above do. Only an API07.ResCheckInfo -> MapEx.CheckInfo map
            // existed (below) - wrong source type for this path (API01.UserUnsignedData.checkInfo, which is
            // [Required] and always present) - so mapping API01.UserUnsignedData -> MapEx.UserUnsignedData
            // (e.g. IssueController.UsrSigndCheck's checkDBEx.userUnsignedData =
            // _mapper.Map<MapEx.UserUnsignedData>(request.TransData.userUnsignedData)) threw
            // AutoMapperMappingException "Error mapping types" on the checkInfo destination member.
            CreateMap<ECheck.Models.API01.CheckInfo, MapEx.CheckInfo>().ReverseMap().ApplyNullCondition();

            CreateMap<ECheck.Models.API01.UserUnsignedData, MapEx.CheckDBEx>()
            .ReverseMap()
            .ApplyNullCondition();



            // MapEx.CheckInfo -> API02.CheckInfo (distinct from the API01 -> MapEx map above / its
            // ReverseMap, which only covers MapEx -> API01): needed by call sites that map a *persisted*
            // MapEx.CheckInfo (loaded off a CheckDBEx.userUnsignedData.checkInfo) into a plain API02.CheckInfo
            // - e.g. IssueController's ...checkInfoDBNew.userUnsignedData.checkInfo usage.
            CreateMap<MapEx.CheckInfo, ECheck.Models.API02.CheckInfo>().ApplyNullCondition();

            // API02.CheckInfo -> MapEx.CheckInfo (the missing other direction): needed because
            // MapEx.UserUnsignedData "new"s checkInfo as MapEx.CheckInfo (see CheckDBMapEx.cs), so mapping
            // an API02.UserUnsignedData -> MapEx.UserUnsignedData (below) has to resolve this nested member
            // too - without it, AutoMapper throws "Error mapping types" on the checkInfo destination member,
            // same failure mode already hit and fixed for the API01 path above.
            CreateMap<ECheck.Models.API02.CheckInfo, MapEx.CheckInfo>().ApplyNullCondition();

          
            CreateMap<ECheck.Models.API04.Proof, MapEx.Proof>().ReverseMap().ApplyNullCondition();
            CreateMap<ECheck.Models.API01.CheckInfo, ECheck.Models.API02.CheckInfo>()
            .ReverseMap()
            .ApplyNullCondition();

            CreateMap<ECheck.Models.API02.BankCheck, MapEx.BankCheck>().ReverseMap().ApplyNullCondition();
            CreateMap<ECheck.Models.API02.Bonds, MapEx.Bonds>().ReverseMap().ApplyNullCondition();
            CreateMap<ECheck.Models.API02.Proof, MapEx.Proof>().ReverseMap().ApplyNullCondition();
            //CreateMap<ECheck.Models.API02.HistoryEndorseeInfo, MapEx.HistoryEndorseeInfo>().ReverseMap().ApplyNullCondition();
            //CreateMap<ECheck.Models.API02.HistoryEndorserInfo, MapEx.HistoryEndorserInfo>().ReverseMap().ApplyNullCondition();
            //CreateMap<ECheck.Models.API02.EndorsementHistory, MapEx.EndorsementHistory>().ReverseMap().ApplyNullCondition();
            


            // Same gap as the API01.EndorserInfo -> API02.EndorserInfo pair added above, one level
            // deeper: MapEx.EndorserSignedSignaturePayload (CheckDBMapEx.cs) shadows checkBaseInfo/
            // endorserInfo/endorseeInfo to its own MapEx.CheckBaseInfoForEndorser/EndorserInfo/
            // EndorseeInfo sub-entity types (one-to-one -> their own table), so the
            // API02.EndorserSignedSignaturePayload -> MapEx.EndorserSignedSignaturePayload map below
            // needs all three nested pairs configured too, or it throws the same "Missing type map
            // configuration or unsupported mapping." the first time EndorseSignedCheck/EndorseCheck's
            // DB-persist path actually maps one. Unlike the API01.EndorserInfo pair, MapEx.EndorserInfo/
            // EndorseeInfo/CheckBaseInfoForEndorser only add Id/FK/navigation members on top of their
            // API02 base class (no shadowed/renamed fields), so these three need no ForMember.
            CreateMap<ECheck.Models.API02.EndorserInfo, MapEx.EndorserInfo>()
              .ReverseMap()
              .ApplyNullCondition();

            CreateMap<ECheck.Models.API02.EndorseeInfo, MapEx.EndorseeInfo>()
              .ReverseMap()
              .ApplyNullCondition();

            CreateMap<ECheck.Models.API02.CheckBaseInfo, MapEx.CheckBaseInfoForEndorser>()
              .ReverseMap()
              .ApplyNullCondition();

            CreateMap<ECheck.Models.API02.EndorserSignedSignaturePayload, MapEx.EndorserSignedSignaturePayload>()
               .ReverseMap()
               .ApplyNullCondition();

            CreateMap<ECheck.Models.API02.EndorseSignedInfo, MapEx.EndorseSignedInfo>()
                .ReverseMap()
                .ApplyNullCondition();

            // depAccount-only sibling type (API2.cs EndorseSignedInfoDepAccount) -> MapEx.EndorseSignedInfo.
            // Same config as the shared EndorseSignedInfo map above, just with the depAccount-only
            // source type (exUserSigndValue not required). Used by IssueController's DepAccount
            // rollback/resend paths and InGoingController.ConfirmCheck02.
            CreateMap<ECheck.Models.API02.EndorseSignedInfoDepAccount, MapEx.EndorseSignedInfo>()
                .ReverseMap()
                .ApplyNullCondition();

            CreateMap<ECheck.Models.API02.HistoryEndorserInfo, MapEx.HistoryEndorserInfo>()
               .ReverseMap()
               .ApplyNullCondition();
            CreateMap<ECheck.Models.API02.HistoryEndorseeInfo, MapEx.HistoryEndorseeInfo>()
              .ReverseMap()
              .ApplyNullCondition();

            CreateMap<ECheck.Models.API02.EndorsementHistory, MapEx.EndorsementHistory>()
              .ReverseMap()
              .ApplyNullCondition();

            CreateMap<ECheck.Models.API02.UserUnsignedData, MapEx.CheckDBEx>()
           .ApplyNullCondition()
           .ReverseMap()
           .ApplyNullCondition();



            CreateMap<ECheck.Models.API06.CheckBaseInfo, MapEx.CheckDBEx>()
            .ReverseMap()
            .ApplyNullCondition();

            CreateMap<ECheck.Models.API07.QryCheckBaseInfo, MapEx.CheckDBEx>()
                .ReverseMap()
                .ApplyNullCondition();  // drwrname, drwrPlace

            // TxCheckBaseInfo (單一電子支票交易歷程查詢 CheckTxResult.checkBaseInfo) is the same
            // shape as QryCheckBaseInfo above plus checkStatus (which CheckDBEx already has directly,
            // so the convention map picks it up for free) - this was missing entirely (IssueController.
            // QueryCheck01txType02 called _mapper.Map<TxCheckBaseInfo>(firstCheck) with no CreateMap
            // backing it at all, throwing AutoMapper's "Missing type map configuration" at runtime).
            // Same drwrName/drwrPlace gap as QryCheckBaseInfo - IssueController hand-patches those two
            // after calling Map(), same as ToQryCheckBaseInfo does for QryCheckBaseInfo.
            CreateMap<ECheck.Models.API07.TxCheckBaseInfo, MapEx.CheckDBEx>()
                .ReverseMap()
                .ApplyNullCondition();  // drwrName, drwrPlace

            CreateMap<ECheck.Models.API07.QryPayeeInfo, MapEx.PayeeInfo>()
               .ReverseMap()
               .ApplyNullCondition();

            CreateMap<ECheck.Models.API07.ResCheckInfo, MapEx.CheckInfo>()
              .ReverseMap()
              .ApplyNullCondition();

            CreateMap<ECheck.Models.API07.Bonds, MapEx.Bonds>()
             .ReverseMap()
             .ApplyNullCondition();

            CreateMap<ECheck.Models.API07.BankCheck, MapEx.BankCheck>()
            .ReverseMap()
            .ApplyNullCondition();

            CreateMap<ECheck.Models.API07.DiscntInfo, MapEx.DiscntInfo>()
            .ReverseMap()
            .ApplyNullCondition();


            // Both needed by AlterCheck01 (IssueController.cs) mapping ECheck.Models.API04.UserUnsignedData
            // (退回/作廢/融資註記/etc. action requests) into ECheck.Models.API05.UserUnsignedData for the
            // outgoing 訊息通知 (msg/msgECheck) call it makes on success - AutoMapper compiles the whole
            // UserUnsignedData map eagerly, so its nested checkBaseInfo/discntInfo members need their own
            // CreateMap<> too, even when the actual instance is null at runtime ("missing type map
            // configuration" otherwise, on the very first Map<API05.UserUnsignedData>(...) call).
            // API04.CheckBaseInfo has no currCod/amt (unlike API05.CheckBaseInfo, which requires them) -
            // those two are left at their type defaults (currCod="TWD", amt=0) by this map, since the
            // source action requests never carry them.
            CreateMap<ECheck.Models.API04.CheckBaseInfo, ECheck.Models.API05.CheckBaseInfo>()
              .ReverseMap()
              .ApplyNullCondition();


            CreateMap<MapEx.DepositCheckInfo, ECheck.Models.API05.CheckBaseInfo>()
             .ReverseMap()
             .ApplyNullCondition();


            CreateMap<ECheck.Models.API04.DiscntInfo,MapEx.DiscntInfo >()
              .ReverseMap()
              .ApplyNullCondition();

            CreateMap<ECheck.Models.API04.DiscntInfo, ECheck.Models.API05.DiscntInfo>()
              .ReverseMap()
              .ApplyNullCondition();

            // Needed because CreateMap<API04.UserUnsignedData, API05.UserUnsignedData> (below) now has
            // a payeeInfo member on both sides (V4 item 9/11: operECheck/msgECheck payeeInfo, txType=10
            // 利益償還 only) - AutoMapper compiles that map's whole member list eagerly, so this nested
            // PayeeInfo<->PayeeInfo map must exist too, even though both sides are usually null at runtime.
            CreateMap<ECheck.Models.API04.PayeeInfo, ECheck.Models.API05.PayeeInfo>()
              .ReverseMap()
              .ApplyNullCondition();

            CreateMap<ECheck.Models.API04.UserUnsignedData, ECheck.Models.API05.UserUnsignedData>()
              .ReverseMap()
              .ApplyNullCondition();
        
            CreateMap<ECheck.Models.API07.TxListItem, TxListItem>()
             .ReverseMap()
             .ApplyNullCondition();

            CreateMap<ECheck.Models.API07.TxListItem, MapEx.CheckDBEx>()
               .ReverseMap()
               .ApplyNullCondition();

            CreateMap<ECheck.Models.API07.TxListItem, CheckInfoTrace>()
              .ReverseMap()
              .ApplyNullCondition();

            // Explicit self-map: every ToTxListItem(...) overload in API1.cs/API2.cs/API4.cs is
            // declared to return ECheck.Models.API07.TxListItem? but actually "new CheckInfoTrace()"
            // internally and returns that upcast (see the BUGFIX comments on those methods) - so
            // every "checkInfoTrace = _mapper.Map<CheckInfoTrace>(request.ToTxListItem(...))" call
            // site in IssueController.cs passes an object whose STATIC/declared type is the base
            // TxListItem but whose RUNTIME type is already CheckInfoTrace. Without this self-map,
            // AutoMapper's runtime-type resolution (MapperConfiguration.GetTypeMap walking the
            // source type's inheritance chain) finds no exact (CheckInfoTrace, CheckInfoTrace) map,
            // falls back to the base-type pair, and silently uses the
            // CreateMap<ECheck.Models.API07.TxListItem, CheckInfoTrace>() map above instead - which
            // only knows the base class's own members (txTransType/txDate/issueBkCod/.../comment).
            // checkNo/checkD/checkType/payingBkCod/drwrAcctNo/prsnClrgD (CheckInfoTrace-only members)
            // are never read off the source object at all, so they get reset to CheckInfoTrace's
            // property defaults (empty string / "99999999") in the result - no exception, just a
            // silently wrong/partial object. This explicit identical-type map takes priority (it's
            // an exact match, found before the inheritance walk even runs) and maps CheckInfoTrace's
            // full member set, inherited members included.
            CreateMap<CheckInfoTrace, CheckInfoTrace>()
              .ApplyNullCondition();

            // NEW: API4.cs's OperECheckRequest<T>.ToTxListItem(request, checkDBEx, mapper) (used by
            // NIECheck's IssueController.cs SendAlter/rollback flow) does
            // "mapper.Map<ECheck.Models.API07.TxListItem>(checkDBEx)" as its first step - but no
            // CreateMap<CheckDBEx, *> targeting TxListItem or CheckInfoTrace was ever configured, so
            // that call always threw AutoMapperMappingException, silently swallowed by that method's
            // own catch-and-return-null, producing the same "ToTxListItem returns null -> caller
            // dereferences it -> NullReferenceException two hops away" failure mode documented on the
            // other ToTxListItem overloads in API1.cs/API2.cs. CheckDBEx (via CheckDBExEx) already has
            // flat checkNo/checkD/checkType/payingBkCod/drwrAcctNo string properties with the exact
            // same names/meaning as CheckInfoTrace's own required columns, so a straight name-matched
            // map picks those up directly - Id is safe to leave unmapped here since CheckInfoTrace
            // itself declares no Id property (only the derived TxListItem entity does), so there's no
            // risk of a stray CheckDBEx.Id landing on a NEW TxListItem row's Identity column.
            CreateMap<MapEx.CheckDBEx, CheckInfoTrace>()
              .ApplyNullCondition();

            CreateMap<TxListItem, MapEx.CheckDBEx>()
           .ReverseMap()
           .ApplyNullCondition();

            CreateMap<TxListItem, CheckInfoTrace>()
             .ReverseMap()
             .ApplyNullCondition();

            CreateMap<TxListItem, CheckBaseInfoForUserSigned>()
            .ReverseMap()
            .ApplyNullCondition();

            CreateMap<TxListItem, CheckBaseInfoForEndorser>()
            .ReverseMap()
            .ApplyNullCondition();

            CreateMap<TxListItem, CheckBaseInfoForDeposit>()
            .ReverseMap()
            .ApplyNullCondition();

            CreateMap<TxListItem, CheckBaseInfoForDeposit>()
            .ReverseMap()
            .ApplyNullCondition();

            CreateMap<TxListItem, ECheck.Models.API04.CheckBaseInfo>()
            .ReverseMap()
            .ApplyNullCondition();

            CreateMap<TxListItem, ECheck.Models.API07.QryCheckBaseInfo>()
           .ReverseMap()
           .ApplyNullCondition();


            CreateMap<ECheck.Models.API07.EndorsementHistory, MapEx.EndorsementHistory>()
             .ReverseMap()
             .ApplyNullCondition();

            CreateMap< MapEx.EndorserInfo, MapEx.HistoryEndorserInfo>()
              .ReverseMap()
              .ApplyNullCondition();

            CreateMap<MapEx.EndorseeInfo, MapEx.HistoryEndorseeInfo>()
           .ReverseMap()
           .ApplyNullCondition();


            CreateMap<ECheck.Models.API02.HolderInfo, MapEx.HolderInfo>()
              .ReverseMap()
              .ApplyNullCondition();

            // ConfirmCheck02 (InGoingController.cs, DepAccount/改存 inbound notification) maps
            // ECheck.Models.API01.DepositCheckInfo -> MapEx.DepositCheckInfo (see the explicit self-map
            // pair below), which by convention also needs a nested-member map for
            // DepositCheckInfo.holderinfo (API01.HolderInfo) -> DepositCheckInfo.holderInfo (MapEx.HolderInfo).
            // Only the API02.HolderInfo pairing above was configured, so this nested pair was missing -
            // AutoMapper threw "Missing type map configuration or unsupported mapping." (wrapped as
            // "Error mapping types.") the moment it tried to build the execution plan for the outer
            // DepositCheckInfo map. ECheck.Models.API01.HolderInfo's 4th field is also named differently
            // from both API02.HolderInfo and MapEx.HolderInfo ("holderAcctInfo" vs "holderAcctNo") - an
            // explicit ForMember is required both ways or that field would silently map to nothing.
            CreateMap<ECheck.Models.API01.HolderInfo, MapEx.HolderInfo>()
              .ForMember(dest => dest.holderAcctNo, opt => opt.MapFrom(src => src.holderAcctInfo))
              .ReverseMap()
              .ForMember(dest => dest.holderAcctInfo, opt => opt.MapFrom(src => src.holderAcctNo))
              .ApplyNullCondition();

            CreateMap<ECheck.Models.API02.DepositCheckInfo, MapEx.DepositCheckInfo>()
              .ReverseMap()
              .ApplyNullCondition();

            // depAccount-only sibling type (API2.cs DepositCheckInfoDepAccount) -> MapEx.DepositCheckInfo.
            // Same config as the shared DepositCheckInfo map above, just with the depAccount-only
            // source type (exUserSigndValue not required).
            CreateMap<ECheck.Models.API02.DepositCheckInfoDepAccount, MapEx.DepositCheckInfo>()
              .ReverseMap()
              .ApplyNullCondition();

            CreateMap<ECheck.Models.API01.DepositCheckInfo, MapEx.DepositCheckInfo>()
                   .ReverseMap()
                   .ApplyNullCondition();

            CreateMap<ECheck.Models.API01.DepositCheckInfo, ECheck.Models.API02.DepositCheckInfo>()
                   .ReverseMap()
                   .ApplyNullCondition();

            // Needed by IssueController.cs's DepositSignedCheck (depECheck/API01 改存 flow) when it
            // builds the depAccount-shaped notification it sends to another bank via DepAccount() - it maps
            // request.TransData.depositCheckInfo (API01.DepositCheckInfo) into
            // ECheck.Models.API02.TransData.depositCheckInfo, which is DepositCheckInfoDepAccount (the
            // depAccount-only sibling type, item 4 of the V4 upgrade). Mirrors the
            // ECheck.Models.API01.HolderInfo -> MapEx.HolderInfo map below: same field-rename ForMember
            // (holderAcctInfo -> holderAcctNo), since DepositCheckInfoDepAccount's HolderInfo uses the
            // API02 field name just like MapEx.HolderInfo does.
            CreateMap<ECheck.Models.API01.HolderInfo, ECheck.Models.API02.HolderInfo>()
              .ForMember(dest => dest.holderAcctNo, opt => opt.MapFrom(src => src.holderAcctInfo))
              .ReverseMap()
              .ForMember(dest => dest.holderAcctInfo, opt => opt.MapFrom(src => src.holderAcctNo))
              .ApplyNullCondition();

            CreateMap<ECheck.Models.API01.DepositCheckInfo, ECheck.Models.API02.DepositCheckInfoDepAccount>()
                   .ReverseMap()
                   .ApplyNullCondition();


            CreateMap<ECheck.Models.API01.CheckBaseInfo, ECheck.Models.API02.CheckBaseInfo>()
                   .ReverseMap()
                   .ApplyNullCondition();

            ConfigureCheckDBExMappings();

        }


        private void ConfigureCheckDBExMappings()
        {
            CreateMap<ECheck.Models.API01.UserUnsignedData, MapEx.UserUnsignedData>()
                  .ReverseMap()
                  .ApplyNullCondition();

            // API02.UserUnsignedData -> MapEx.UserUnsignedData: same map as above but for the API02-typed
            // inbound flows (e.g. NIBankECheck InGoingController.ConfirmCheck02's
            // DepAccountRequest<API02.UserUnsignedData>) - was missing entirely, which is why
            // checkInfoDB.userUnsignedData = _mapper.Map<MapEx.UserUnsignedData>(request.TransData.userUnsignedData)
            // threw AutoMapperMappingException there and had to be left unassigned.
            CreateMap<ECheck.Models.API02.UserUnsignedData, MapEx.UserUnsignedData>()
                  .ApplyNullCondition();
           
        }
        /// <summary>
        /// CheckInfoDB 轉換到其他模型 (Forward Mapping)
        /// </summary>
        private void ConfigureCheckInfoMappings()
        {
            // CheckInfo 系列 (API 請求/回應模型)
            CreateMapFromCheckInfoDB<CheckInfo2_1>();
            CreateMapFromCheckInfoDB<CheckInfo3_1>();
            CreateMapFromCheckInfoDB<CheckInfo4_1>();
            CreateMapFromCheckInfoDB<CheckInfo5_1>();
            CreateMapFromCheckInfoDB<CheckInfo6_1>();

            // CheckInfo6_2 特殊處理 (含集合映射)
            CreateMap<CheckInfoDB, CheckInfo6_2>()
                .ForMember(dest => dest.listEndorsement/*Extended*/,
                           //opt => opt.MapFrom(src => src.listEndorsementExtendedDB ?? new List<EndorsementExtendedDB>()))
                           opt => opt.MapFrom(src => src.listEndorsementDB ?? new List<EndorsementDB>()))
                .ForMember(dest => dest.listBondBase,
                          opt => opt.MapFrom(src => src.listBondDB ?? new List<BondDB>()))
                .ApplyNullCondition();

            // CheckInfo 特殊處理 (含 endorsement 集合)
            CreateMap<CheckInfoDB, MapV06.CheckInfo>()
                .ForMember(dest => dest.endorsement,
                          opt => opt.MapFrom(src => src.listEndorsementDB ?? new List<EndorsementDB>()));

            // UnsignedDataPayload 系列
            CreateMapFromCheckInfoDB<UnsignedDataPayload7_1>();
            CreateMapFromCheckInfoDB<UnsignedDataPayload8_1>();
            CreateMapFromCheckInfoDB<UnsignedDataPayload9_1>();
            CreateMapFromCheckInfoDB<UnsignedDataPayload10_1>();
            CreateMapFromCheckInfoDB<UnsignedDataPayload11_1>();
            CreateMapFromCheckInfoDB<UnsignedDataPayload11_3>();
            CreateMapFromCheckInfoDB<UnsignedDataPayload12_1>();


            CreateMap<RetrieveReturnedCheckDetailRecordDB, RetrieveReturnedCheckDetailRecord>()
               .ApplyNullCondition();

            CreateMap<CheckInfoDB, UnsignedDataPayload2_1>()
                .ApplyNullCondition();

            CreateMap<CheckInfoDB, UnsignedDataPayload>()
                .ApplyNullCondition();

            CreateMap<CheckInfoDB, UnsignedDataPayload1DTO>();

            // Payload 系列
            CreateMap<CheckInfoDB, UserSignedPayload>()
                .ApplyNullCondition();

            CreateMap<CheckInfoDB, UserSignedPayload1_1>()
                .ApplyNullCondition();
            

            CreateMap<CheckInfoDB, EndrserSignedPayload>()
                .ApplyNullCondition();

            CreateMap<CheckInfoDB, EndrserSignedPayload1_2>()
                .ApplyNullCondition();

            // Endorsement 相關
            CreateMap<CheckInfoDB, EndorsementDB>()
                .ApplyNullCondition();

            CreateMap<CheckInfoDB, EndorsementExtendedDB>()
                .ApplyNullCondition();

            CreateMap<CheckInfoDB, UnsignedDataPayload3_1>()
            .ForMember(dest => dest.checkInfo3_1,
                opt => opt.MapFrom(src => src))
            .ForMember(dest => dest.proofs,
                opt => opt.MapFrom(src => src.listProofDB ?? new List<ProofDB>()))
            .ForMember(dest => dest.proofsCount,
                opt => opt.MapFrom(src => (src.listProofDB ?? new List<ProofDB>()).Count))
            .ForMember(dest => dest.comment,
                opt => opt.MapFrom(src => src.comment ?? string.Empty))
            .ApplyNullCondition();

            CreateMap<CheckInfoDB, UnsignedDataPayload3_1>()
             .ForMember(dest => dest.checkInfo3_1,
                 opt => opt.MapFrom(src => src))
             .ForMember(dest => dest.proofs,
                 opt => opt.MapFrom(src => src.listProofDB ?? new List<ProofDB>()))
             .ForMember(dest => dest.proofsCount,
                 opt => opt.MapFrom(src => (src.listProofDB ?? new List<ProofDB>()).Count))
             .ForMember(dest => dest.comment,
                 opt => opt.MapFrom(src => src.comment ?? string.Empty))
             .ApplyNullCondition();


            // 先定義巢狀 checkInfo3_1 -> CheckInfoDB
            CreateMap<CheckInfo3_1, CheckInfoDB>()
                .ForMember(dest => dest.RowRevision, opt => opt.Ignore())
                .ApplyNullCondition();

            // UnsignedDataPayload3_1 -> CheckInfoDB（reverse）
            CreateMap<UnsignedDataPayload3_1, CheckInfoDB>()
                .IncludeMembers(src => src.checkInfo3_1)
                .ForMember(dest => dest.listProofDB,
                           opt => opt.MapFrom(src => src.proofs ?? new List<MapV06.Proof>()))
                .ForMember(dest => dest.comment,
                           opt => opt.MapFrom(src => src.comment ?? string.Empty))
                .ForMember(dest => dest.RowRevision, opt => opt.Ignore())
                .ApplyNullCondition();

            CreateMap<CheckInfoDB, UnsignedDataPayload4_1>()
                .ForMember(dest => dest.checkInfo4_1,
                    opt => opt.MapFrom(src => src))
                .ForMember(dest => dest.checkstatus,
                    opt => opt.MapFrom(src => src.checkstatus3 ?? "N/A"))
                .ForMember(dest => dest.refundInfo,
                    opt => opt.MapFrom(src => src.refundInfoDB ?? new RefundInfoDB()))
                .ForMember(dest => dest.comment,
                    opt => opt.MapFrom(src => src.comment ?? string.Empty))
                .ApplyNullCondition();

            CreateMap<CheckInfo4_1, CheckInfoDB>()
                .ForMember(dest => dest.RowRevision, opt => opt.Ignore())
                .ApplyNullCondition();

            CreateMap<UnsignedDataPayload4_1, CheckInfoDB>()
                .IncludeMembers(src => src.checkInfo4_1)
                .ForMember(dest => dest.checkstatus3,
                    opt => opt.MapFrom(src => src.checkstatus ?? "N/A"))
                .ForMember(dest => dest.refundInfoDB,
                    opt => opt.MapFrom(src => src.refundInfo ?? new RefundInfo()))
                .ForMember(dest => dest.comment,
                    opt => opt.MapFrom(src => src.comment ?? string.Empty))
                .ForMember(dest => dest.RowRevision, opt => opt.Ignore())
                .ApplyNullCondition();
        }

        #endregion

        #region Other Models → CheckInfoDB

        /// <summary>
        /// 其他模型轉換到 CheckInfoDB (Reverse Mapping)
        /// </summary>
        private void ConfigureCheckInfoReverseMappings()
        {
            // CheckInfo → CheckInfoDB
            CreateMap<MapV06.CheckInfo, CheckInfoDB>()
                .ForMember(dest => dest.listEndorsementDB,
                          opt => opt.MapFrom(src => src.endorsement))
                ;

            // Payload → CheckInfoDB (忽略 RowRevision，套用 null 條件)
            CreateMapToCheckInfoDB<UserSignedPayload>();
            CreateMapToCheckInfoDB<UserSignedPayload1_1>();
            CreateMapToCheckInfoDB<EndrserSignedPayload>();
            CreateMapToCheckInfoDB<EndrserSignedPayload1_2>();
            //CreateMapToCheckInfoDB<UnsignedDataPayload>();
            //CreateMapToCheckInfoDB<UnsignedDataPayload1_1>();
            //CreateMapToCheckInfoDB<UnsignedDataPayload1_2>();
            CreateMapToCheckInfoDB<UnsignedDataPayload1DTO>();


            CreateMapToCheckInfoDB<UnsignedDataPayload2_1>();

            //CreateMap<UnsignedDataPayload2_1, CheckInfoDB>()
            //   .ForMember(dest => dest.RowRevision, opt => opt.Ignore())
            //   .ApplyNullCondition();


            // ✅ 步驟 1：建立 CheckInfo2_1 → CheckInfoDB 的基礎映射
            CreateMap<CheckInfo2_1, CheckInfoDB>()
                .ForMember(dest => dest.RowRevision, opt => opt.Ignore())
                .ApplyNullCondition();

            CreateMap<MapV06.CheckInfo, CheckInfoDB>()  //CheckInfo: CheckInfo2_1
               .ForMember(dest => dest.RowRevision, opt => opt.Ignore())
               .ApplyNullCondition();

            // ✅ 步驟 2：將 UnsignedDataPayload2_1.checkInfo 映射到 CheckInfoDB
            //CreateMap<UnsignedDataPayload2_1, CheckInfoDB>()
            //    .IncludeMembers(src => src.checkInfo)
            //    .ForMember(dest => dest.listBondDB,
            //               opt => opt.MapFrom(src => src.bonds ?? new List<Bond>()))
            //    .ForMember(dest => dest.listProofDB,
            //               opt => opt.MapFrom(src => src.proofs ?? new List<Proof>()))
            //    .ForMember(dest => dest.RowRevision, opt => opt.Ignore())
            //    .ApplyNullCondition();


            CreateMap<UnsignedDataPayload2_1, CheckInfoDB>()
                .IncludeMembers(src => src.checkInfo)
                .ForMember(dest => dest.listBondDB,
                           opt => opt.MapFrom(src => src.bonds ?? new List<Bond>()))
                .ForMember(dest => dest.listProofDB,
                           opt => opt.MapFrom(src => src.proofs ?? new List<MapV06.Proof>()))
                .ForMember(dest => dest.RowRevision, opt => opt.Ignore())
                .ReverseMap()
                .ForMember(dest => dest.checkInfo,
                           opt => opt.MapFrom(src => src))
                .ForMember(dest => dest.bonds,
                           opt => opt.MapFrom(src => src.listBondDB ?? new List<BondDB>()))
                .ForMember(dest => dest.proofs,
                           opt => opt.MapFrom(src => src.listProofDB ?? new List<ProofDB>()))
                .ForMember(dest => dest.proofsCount,
                           opt => opt.MapFrom(src => src.listProofDB != null ? src.listProofDB.Count : 0))
                .ForMember(dest => dest.comment,
                           opt => opt.MapFrom(src => src.comment))
                .ApplyNullCondition();

            // CheckInfo6_2 → CheckInfoDB (特殊處理集合)
            CreateMap<CheckInfo6_2, CheckInfoDB>()
                .ForMember(dest => dest.endorsement,
                          opt => opt.MapFrom(src => src.listEndorsement/*Extended*/ ?? new List<Endorsement/*Extended*/>()))
                .ForMember(dest => dest.listBondDB,
                          opt => opt.MapFrom(src => src.listBondBase ?? new List<BondBase>()))
                .ApplyNullCondition();

            // EndrserSignedPayload → CheckInfo
            CreateMap<EndrserSignedPayload, MapV06.CheckInfo>()
                .ApplyNullCondition();

            
        }

        #endregion

        #region FTP Record Mappings

        /// <summary>
        /// FTP 記錄模型映射 (含銀行代碼轉換)
        /// </summary>
        private void ConfigureFTPRecordMappings()
        {
            CreateMap<PaidFTPRecord, PresentFTPRecord>()
                .ForMember(dest => dest.checkD, opt => opt.MapFrom(src => src.exDate))
                .ApplyNullCondition()
                .ReverseMap()
                .ForMember(dest => dest.exDate, opt => opt.MapFrom(src => src.checkD))
                .ApplyNullCondition();

            CreateMap<PaidFTPRecord, PresentFTPRecordToPay>()
               .ForMember(dest => dest.checkD, opt => opt.MapFrom(src => src.exDate))
               .ApplyNullCondition()
               .ReverseMap()
               .ForMember(dest => dest.exDate, opt => opt.MapFrom(src => src.checkD))
               .ApplyNullCondition();

            // PresentFTPRecordToPay has one member PresentFTPRecord doesn't: result (交換結果). The
            // raw 提出交換票據資料檔 content this type is usually built from has no such field, so
            // without this ForMember it would default to null on every mapped record. Initialize it to
            // the literal "ok" instead, so a freshly-mapped record reads as not-yet-failed by default
            // (callers that later learn an exchange actually failed are expected to overwrite it).
            CreateMap<PresentFTPRecord, PresentFTPRecordToPay>()
            .ForMember(dest => dest.result, opt => opt.MapFrom(src => "ok"))
            .ReverseMap()
            .ApplyNullCondition();


            // CheckInfoDB → PresentFTPRecord (9碼轉8碼，checkNo 9碼轉7碼 - 2026-10-22 新增，
            // 見 BankCodeConverter.ConvertCheckNo9To7 自己的註解：在這之前 checkNo 完全沒有
            // ForMember，靠序列化端 Substring(0,7) 預設截斷前段，會錯誤保留英文字軌、丟掉真正的
            // 數字尾段)
            CreateMap<CheckInfoDB, PresentFTPRecord>()
                .ForMember(dest => dest.payingBkCod,
                          opt => opt.MapFrom(src => BankCodeConverter.ConvertPayingBKCod9To8_ForMap(src.payingBkCod)))
                .ForMember(dest => dest.payeeBkCod,
                          opt => opt.MapFrom(src => BankCodeConverter.ConvertPayeeBKCod7To8_ForMap(src.payingPlace, src.payeeBkCod)))
                .ForMember(dest => dest.checkNo,
                          opt => opt.MapFrom(src => BankCodeConverter.ConvertCheckNo9To7_ForMap(src.checkNo)))
                .ApplyNullCondition();

           
            // CheckInfoDB → PaidFTPRecord (9碼轉8碼，checkNo 9碼轉7碼 - 2026-10-22 新增，同上)
            CreateMap<CheckInfoDB, PaidFTPRecord>()
                .ForMember(dest => dest.payingBkCod,
                          opt => opt.MapFrom(src => BankCodeConverter.ConvertPayingBKCod9To8_ForMap(src.payingBkCod)))
                .ForMember(dest => dest.payeeBkCod,
                          opt => opt.MapFrom(src => BankCodeConverter.ConvertPayeeBKCod7To8_ForMap(src.payingPlace, src.payeeBkCod)))
                .ForMember(dest => dest.checkNo,
                          opt => opt.MapFrom(src => BankCodeConverter.ConvertCheckNo9To7_ForMap(src.checkNo)))
                .ApplyNullCondition();
            // PresentFTPRecord → CheckInfoDB (8碼轉9碼/7碼)
            CreateMap<PresentFTPRecord, CheckInfoDB>()
                .ForMember(dest => dest.payingBkCod,
                          opt => opt.MapFrom(src => BankCodeConverter.ConvertPayingBKCod8To9_ForMap(src.payingBkCod)))
                .ForMember(dest => dest.payeeBkCod,
                          opt => opt.MapFrom(src => BankCodeConverter.ConvertPayeeBKCod8To7_ForMap(src.payingBkCod)))
                .ApplyNullCondition();

            // PaidFTPRecord → CheckInfoDB (8碼轉9碼/7碼)
            CreateMap<PaidFTPRecord, CheckInfoDB>()
                .ForMember(dest => dest.payingBkCod,
                          opt => opt.MapFrom(src => BankCodeConverter.ConvertPayingBKCod8To9_ForMap(src.payingBkCod)))
                .ForMember(dest => dest.payeeBkCod,
                          opt => opt.MapFrom(src => BankCodeConverter.ConvertPayeeBKCod8To7_ForMap(src.payingBkCod)))
                .ApplyNullCondition();
            //+++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
            // CheckDBEx → PaidFTPRecord (9碼轉8碼，checkNo 9碼轉7碼 - 2026-10-22 新增，同上)
            CreateMap<CheckDBEx, PaidFTPRecord>()
                .ForMember(dest => dest.payingBkCod,
                          opt => opt.MapFrom(src => BankCodeConverter.ConvertPayingBKCod9To8_ForMap(src.payingBkCod)))
                .ForMember(dest => dest.payeeBkCod,
                          opt => opt.MapFrom(src => ResolveCheckDBExPayeeBkCod8(src)))
                .ForMember(dest => dest.checkNo,
                          opt => opt.MapFrom(src => BankCodeConverter.ConvertCheckNo9To7_ForMap(src.checkNo)))
                .ApplyNullCondition();

            // CheckDBEx → PresentFTPRecord (9碼轉8碼，checkNo 9碼轉7碼 - 2026-10-22 新增，同上)
            CreateMap<CheckDBEx, PresentFTPRecord>()
                .ForMember(dest => dest.payingBkCod,
                          opt => opt.MapFrom(src => BankCodeConverter.ConvertPayingBKCod9To8_ForMap(src.payingBkCod)))
                .ForMember(dest => dest.payeeBkCod,
                          opt => opt.MapFrom(src => ResolveCheckDBExPayeeBkCod8(src)))
                .ForMember(dest => dest.checkNo,
                          opt => opt.MapFrom(src => BankCodeConverter.ConvertCheckNo9To7_ForMap(src.checkNo)))
                .ApplyNullCondition();
            // 反向：PaidFTPRecord -> CheckDBEx
            CreateMap<PaidFTPRecord, CheckDBEx>()
                .ForMember(dest => dest.payingBkCod,
                    opt => opt.MapFrom(src => BankCodeConverter.ConvertPayingBKCod8To9_ForMap(src.payingBkCod)))
                .ForMember(dest => dest.userUnsignedData, opt => opt.Ignore())
                .ForMember(dest => dest.depositCheckInfo, opt => opt.Ignore())
                .ForMember(dest => dest.endorseSignedInfo, opt => opt.Ignore())
                .ForMember(dest => dest.userSignedInfo, opt => opt.Ignore())
                .AfterMap((src, dest) =>
                {
                    // 依你的業務規則，把 payeeBkCod 放回對應的來源結構
                    // 這裡只是範例，實際要看你要還原成哪一種 CheckDBEx 型態

                    if (dest.depositCheckInfo != null)
                    {
                        dest.depositCheckInfo.holderInfo.holderBkCod =
                            BankCodeConverter.ConvertPayeeBKCod8To7_ForMap(src.payeeBkCod);
                    }
                    else if (dest.endorseSignedInfo != null)
                    {
                        dest.endorseSignedInfo.signedPayload.endorseeInfo.endorseeBkCod =
                            BankCodeConverter.ConvertPayeeBKCod8To7_ForMap(src.payeeBkCod);
                    }
                    else if (dest.userSignedInfo != null)
                    {
                        dest.userSignedInfo.signedPayload.payeeInfo.payeeBkCod =
                            BankCodeConverter.ConvertPayeeBKCod8To7_ForMap(src.payeeBkCod);
                    }
                });
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// 建立雙向映射，並套用 null 條件到所有成員
        /// </summary>
        private void CreateBidirectionalMapWithNullCondition<TSource, TDestination>()
        {
            CreateMap<TSource, TDestination>()
                .ReverseMap()
                .ApplyNullCondition();
        }

        /// <summary>
        /// 建立從 CheckInfoDB 到目標類型的映射
        /// </summary>
        private void CreateMapFromCheckInfoDB<TDestination>()
        {
            CreateMap<CheckInfoDB, TDestination>();
        }

        /// <summary>
        /// 建立從來源類型到 CheckInfoDB 的映射 (忽略 RowRevision，套用 null 條件)
        /// </summary>
        private void CreateMapToCheckInfoDB<TSource>()
        {
            CreateMap<TSource, CheckInfoDB>()
                .ForMember(dest => dest.RowRevision, opt => opt.Ignore())
                .ApplyNullCondition();
        }

        // 加在 Helper Methods 區塊
        //private void CreateMapUnsignedPayloadToCheckInfoDB<TSource>()
        //    where TSource : UnsignedDataPayload
        //{
        //    CreateMap<TSource, CheckInfoDB>()
        //        .IncludeMembers(src => src.checkInfo) // 把 checkInfo.* 映射到 CheckInfoDB
        //        .ForMember(dest => dest.listEndorsementDB,
        //            opt => opt.MapFrom(src => src.endorsement ?? new List<Endorsement>()))
        //        .ForMember(dest => dest.listBondDB,
        //            opt => opt.MapFrom(src => src.bonds ?? new List<Bond>()))
        //        .ForMember(dest => dest.listProofDB,
        //            opt => opt.MapFrom(src => src.proofs ?? new List<Proof>()))
        //        .ForMember(dest => dest.RowRevision, opt => opt.Ignore())
        //        .ApplyNullCondition();
        //}

        private void CreateMapUnsignedPayloadToCheckInfoDB<TSource>()
        where TSource : UnsignedDataPayload
        {
            CreateMap<TSource, CheckInfoDB>()
                .IncludeMembers(src => src.checkInfo)
                .ForMember(dest => dest.listEndorsementDB,
                    opt => opt.MapFrom(src => src.endorsement ?? new List<Endorsement>()))
                .ForMember(dest => dest.listBondDB,
                    opt => opt.MapFrom(src => src.bonds ?? new List<Bond>()))

                // ✅ 不要用 MapFrom 覆蓋，改成 AfterMap append
                .ForMember(dest => dest.listProofDB, opt => opt.Ignore())

                .ForMember(dest => dest.RowRevision, opt => opt.Ignore())
                .ApplyNullCondition()
                .AfterMap((src, dest, ctx) =>
                {
                    dest.listProofDB ??= new List<ProofDB>();

                    if (src.proofs != null && src.proofs.Count > 0)
                    {
                        var mappedProofs = ctx.Mapper.Map<List<ProofDB>>(src.proofs);
                        dest.listProofDB.AddRange(mappedProofs);
                    }
                });
        }


        private static readonly IReadOnlyDictionary<string, string> PlaceCodeMap =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["宜蘭縣"] = "10002",
        ["新竹縣"] = "10004",
        ["苗栗縣"] = "10005",
        ["彰化縣"] = "10007",
        ["南投縣"] = "10008",
        ["雲林縣"] = "10009",
        ["嘉義縣"] = "10010",
        ["屏東縣"] = "10013",
        ["臺東縣"] = "10014",
        ["花蓮縣"] = "10015",
        ["澎湖縣"] = "10016",
        ["基隆市"] = "10017",
        ["新竹市"] = "10018",
        ["嘉義市"] = "10020",
        ["連江縣"] = "09007",
        ["金門縣"] = "09020",
        ["臺北市"] = "63000",
        ["高雄市"] = "64000",
        ["新北市"] = "65000",
        ["臺中市"] = "66000",
        ["臺南市"] = "67000",
        ["桃園市"] = "68000"
    };

        private static string? ResolvePlaceCodeFromAddress(string? address)
        {
            if (string.IsNullOrWhiteSpace(address)) return null;

            var normalized = address.Trim().Replace("台", "臺");

            // 你的規則：前 3 字是地名
            var key3 = normalized.Length >= 3 ? normalized[..3] : normalized;

            if (PlaceCodeMap.TryGetValue(key3, out var code))
                return code;

            // 保底：有些地址可能不是嚴格 3 字起頭，做 startsWith 掃描
            foreach (var kv in PlaceCodeMap)
            {
                if (normalized.StartsWith(kv.Key, StringComparison.OrdinalIgnoreCase))
                    return kv.Value;
            }

            return null;
        }

        /// <summary>
        /// 安全解析 CheckDBEx 的提示行代號 (payeeBkCod, 8 碼)。
        /// CheckDBEx 的 userUnsignedData / depositCheckInfo / endorseSignedInfo / userSignedInfo
        /// 皆為可為 null 的巢狀物件 (例如由用戶端僅提供部分欄位時)，逐層使用 null 條件運算子，
        /// 避免拋出 NullReferenceException；若必要欄位缺失，改拋出有明確訊息的
        /// <see cref="CheckDBExPayeeBankCodeMissingException"/>，而不是悄悄回傳空字串。
        /// </summary>
        /// <exception cref="CheckDBExPayeeBankCodeMissingException">
        /// 當 userUnsignedData.checkInfo.payingPlace 或 depositCheckInfo/endorseSignedInfo/userSignedInfo
        /// 三者皆無法提供提示行代號 (7 碼) 時拋出。
        /// </exception>
        private static string ResolveCheckDBExPayeeBkCod8(CheckDBEx src)
        {
            var payingPlace = src?.userUnsignedData?.checkInfo?.payingPlace;

            // holderBkCod / endorseeBkCod / payeeBkCod are stored as 9 碼 codes: 2 碼交換區 + 7 碼銀行+分行
            // (see [StringLength(9, MinimumLength = 9)] on PayeeInfo.payeeBkCod / EndorseeInfo.endorseeBkCod /
            // HolderInfo.holderBkCod in API2.cs - the same 9 碼 format the baseQuery filter in
            // IssueController.PresentOneBank strips with .Substring(2, 7) when comparing against the
            // caller-supplied 7 碼 payeeBkCod). ConvertPayeeBKCod7To8_ForMap expects only the 7 碼 portion,
            // so apply the same extraction here before calling it.
            var payeeBkCod9 =
                src?.depositCheckInfo?.holderInfo?.holderBkCod
                ?? src?.endorseSignedInfo?.signedPayload?.endorseeInfo?.endorseeBkCod
                ?? src?.userSignedInfo?.signedPayload?.payeeInfo?.payeeBkCod;

            var payeeBkCod7 = payeeBkCod9?.Length == 9 ? payeeBkCod9.Substring(2, 7) : payeeBkCod9;

            if (string.IsNullOrWhiteSpace(payingPlace) || string.IsNullOrWhiteSpace(payeeBkCod7))
            {
                throw new CheckDBExPayeeBankCodeMissingException(
                    src?.checkNo,
                    payingPlaceMissing: string.IsNullOrWhiteSpace(payingPlace),
                    payeeBkCod7Missing: string.IsNullOrWhiteSpace(payeeBkCod7));
            }

            return BankCodeConverter.ConvertPayeeBKCod7To8_ForMap(payingPlace, payeeBkCod7);
        }

        #endregion

    }

    #region AutoMapper Extensions
    /// <summary>
    /// AutoMapper 擴充方法
    /// </summary>
    public static class AutoMapperExtensions
    {
        /// <summary>
        /// 套用 null 條件到所有成員 (來源為 null 時不覆寫目標)
        /// </summary>
        /// <typeparam name="TSource">來源類型</typeparam>
        /// <typeparam name="TDestination">目標類型</typeparam>
        /// <param name="mappingExpression">映射表達式</param>
        /// <returns>映射表達式 (支援鏈式呼叫)</returns>
        public static IMappingExpression<TSource, TDestination> ApplyNullCondition<TSource, TDestination>(
            this IMappingExpression<TSource, TDestination> mappingExpression)
        {
            mappingExpression.ForAllMembers(opt =>
                opt.Condition((src, dest, srcMember) => srcMember != null));

            return mappingExpression;
        }

        /// <summary>
        /// 忽略指定的成員並套用 null 條件到其他成員
        /// </summary>
        /// <typeparam name="TSource">來源類型</typeparam>
        /// <typeparam name="TDestination">目標類型</typeparam>
        /// <typeparam name="TMember">成員類型</typeparam>
        /// <param name="mappingExpression">映射表達式</param>
        /// <param name="destinationMember">要忽略的成員</param>
        /// <returns>映射表達式 (支援鏈式呼叫)</returns>
        public static IMappingExpression<TSource, TDestination> IgnoreMemberAndApplyNullCondition<TSource, TDestination, TMember>(
            this IMappingExpression<TSource, TDestination> mappingExpression,
            System.Linq.Expressions.Expression<System.Func<TDestination, TMember>> destinationMember)
        {
            mappingExpression
                .ForMember(destinationMember, opt => opt.Ignore())
                .ForAllMembers(opt => opt.Condition((src, dest, srcMember) => srcMember != null));

            return mappingExpression;
        }
    }
        
    #endregion

    #region Mapping Exceptions

    /// <summary>
    /// 當 CheckDBEx 無法解析出提示行代號 (payeeBkCod) 時拋出 -
    /// 亦即 userUnsignedData.checkInfo.payingPlace，或 depositCheckInfo / endorseSignedInfo /
    /// userSignedInfo 三者皆未能提供 7 碼提示行代號。取代先前「悄悄回傳 string.Empty」的行為，
    /// 讓呼叫端 (例如 IssueController.PresentOneBank / PresentOneBankList) 能在日誌中
    /// 清楚看到是哪一筆記錄、缺少哪個欄位，而不是產生一筆看似成功、但 payeeBkCod 是空字串的 FTP 記錄。
    /// </summary>
    public class CheckDBExPayeeBankCodeMissingException : InvalidOperationException
    {
        /// <summary>發生問題的記錄的支票號碼 (checkNo)，若來源記錄本身為 null 則為 null。</summary>
        public string? CheckNo { get; }

        /// <summary>true 表示 userUnsignedData.checkInfo.payingPlace 缺失。</summary>
        public bool PayingPlaceMissing { get; }

        /// <summary>true 表示 depositCheckInfo / endorseSignedInfo / userSignedInfo 三者皆未提供 payeeBkCod7。</summary>
        public bool PayeeBkCod7Missing { get; }

        public CheckDBExPayeeBankCodeMissingException(string? checkNo, bool payingPlaceMissing, bool payeeBkCod7Missing)
            : base(BuildMessage(checkNo, payingPlaceMissing, payeeBkCod7Missing))
        {
            CheckNo = checkNo;
            PayingPlaceMissing = payingPlaceMissing;
            PayeeBkCod7Missing = payeeBkCod7Missing;
        }

        private static string BuildMessage(string? checkNo, bool payingPlaceMissing, bool payeeBkCod7Missing)
        {
            var missingParts = new List<string>();
            if (payingPlaceMissing)
                missingParts.Add("userUnsignedData.checkInfo.payingPlace");
            if (payeeBkCod7Missing)
                missingParts.Add("depositCheckInfo.holderInfo.holderBkCod / endorseSignedInfo.signedPayload.endorseeInfo.endorseeBkCod / userSignedInfo.signedPayload.payeeInfo.payeeBkCod (全部缺失)");

            return $"無法解析 CheckDBEx (checkNo={checkNo ?? "<null>"}) 的提示行代號 (payeeBkCod)：缺少 {string.Join(" 以及 ", missingParts)}。";
        }
    }

    #endregion
}