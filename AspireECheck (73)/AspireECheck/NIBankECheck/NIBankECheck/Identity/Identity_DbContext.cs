using Elfie.Serialization;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Fido2NetLib;
using Fido2NetLib.Objects;
using NIECheckCommon.Models;
using Microsoft.IdentityModel.Tokens;
using NIGateV3._1.Common;
using NIGateV3._1.Identity.Models;
using NIGateV3._1.Models;
using NIGateV3._1.Models;
using NIGateV3._1.Models;
using NIGateV3._1.SignModels;
using System;
using System.Configuration;
using System.Linq;
using System.Reflection.Emit;
using static System.Runtime.InteropServices.JavaScript.JSType;

#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解
namespace NIGateV3._1.Identity
{
    public class Identity_DbContext : IdentityDbContext<Custom_IdentityUser>
    {
        #region initial
        public Identity_DbContext() { }

        public static Identity_DbContext Create()
        {
            return new Identity_DbContext();
        }
        public Identity_DbContext(DbContextOptions<Identity_DbContext> options)
            : base(options)
        {
        }

        //protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        //{
        //    //if (!optionsBuilder.IsConfigured)
        //    {
        //        string arg1 = "";
        //        string arg2 = "";

        //        IConfiguration configuration0 = new ConfigurationBuilder().AddJsonFile("appsettings.json", true, true).Build();
        //        YTBConfig ytb4Config = new YTBConfig(configuration0);
        //        string connectionString0 = /*configuration0*/ytb4Config.GetConnectionString("YTDB_Connection");

        //        var list = connectionString0.Split(";");
        //        foreach (var item in list)
        //        {
        //            if (item.StartsWith("Data Source="))
        //            {
        //                int len = "Data Source=".Length;
        //                arg1 = item.Substring(len);
        //            }
        //            else if (item.StartsWith("Server="))
        //            {
        //                int len = "Server=".Length;
        //                arg1 = item.Substring(len);
        //            }
        //            else if (item.StartsWith("User Id="))
        //            {
        //                int len = "User Id=".Length;
        //                arg2 = item.Substring(len);
        //            }
        //        }

        //        string ps = YTBUserInfo.UserInfo.GetUserValue(arg1, arg2);

        //        string outSt = "";
        //        foreach (var item in list)
        //        {
        //            if (item.StartsWith("Abc="))
        //            {
        //                string newone = "Password=" + ps;
        //                outSt += newone + ";";
        //            }
        //            else
        //            {
        //                outSt += item + ";";
        //            }
        //        }
        //        //outSt = "Server=192.168.1.211,1433;User ID=sa;Password=REDACTED_CONFIGURE_LOCALLY;Connect Timeout=30;Integrated Security=false;database=ESS; TrustServerCertificate=true";
        //        optionsBuilder.UseSqlServer(outSt);
        //    }

        //protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        //{
        //    // 不做任何事，讓 Program.cs 中的配置優先
        //    // 這樣可以確保使用 AddDbContext 中提供的連線字串
        //}

            //if (!optionsBuilder.IsConfigured)
            //{
            //    IConfiguration configuration = new ConfigurationBuilder().AddJsonFile("appsettings.json", true, true).Build();
            //    string connectionString = configuration.GetConnectionString("Identity_Connection");
            //    optionsBuilder.UseSqlServer(connectionString);
            //}
        //}

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            // Customize the ASP.NET Identity model and override the defaults if needed.
            // For example, you can rename the ASP.NET Identity table names and more.
            // Add your customizations after calling base.OnModelCreating(builder);

            builder.Entity<NIDictionary>().HasData(new NIDictionary { Id = -1, Volumn = "AddRoles", Key = "uu", Value = "super" });
            builder.Entity<NIDictionary>().HasData(new NIDictionary { Id = -2, Volumn = "AddRoles", Key = "user", Value = "uu" });

            // one to many  from many side
            builder.Entity<EndorsementDB>()
                .HasOne(d => d.checkInfoDB)
                .WithMany(c => c.listEndorsementDB)
                .HasForeignKey(d => d.CheckInfoDBId)
                //.IsRequired()
                .OnDelete(DeleteBehavior.Cascade/*.Cascade*//*Restrict*//*.NoAction*/);

            builder.Entity<EndorsementExtendedDB>()
               .HasOne(d => d.checkInfoDB)
               .WithMany(c => c.listEndorsementExtendedDB)
               .HasForeignKey(d => d.CheckInfoDBId)
               //.IsRequired()
               .OnDelete(DeleteBehavior.Cascade/*.Cascade*//*Restrict*//*.NoAction*/);

            // one to many  from many side
            builder.Entity<BondDB>()
               .HasOne(d => d.checkInfoDB)
               .WithMany(c => c.listBondDB)
               .HasForeignKey(d => d.CheckInfoDBId)
               //.IsRequired()
               .OnDelete(DeleteBehavior.Cascade/*.Cascade*//*Restrict*//*.NoAction*/);

            // one to many  from many side
            builder.Entity<ProofDB>()
               .HasOne(d => d.checkInfoDB)
               .WithMany(c => c.listProofDB)
               .HasForeignKey(d => d.CheckInfoDBId)
               //.IsRequired()
               .OnDelete(DeleteBehavior.Cascade/*.Cascade*//*Restrict*//*.NoAction*/);

            // one to many  from many side
            //builder.Entity<ProofAttachDB>()
            //   .HasOne(d => d.checkInfoDB)
            //   .WithMany(c => c.listProofAttachDB)
            //   .HasForeignKey(d => d.CheckInfoDBId)
            //   //.IsRequired()
            //   .OnDelete(DeleteBehavior.Cascade/*.Cascade*//*Restrict*//*.NoAction*/);

            // one-many  from one side
            builder.Entity<BankInfoDB>()
           .HasMany(a => a.listAliasDB)
           .WithOne(b => b.bankInfoDB)
           .HasForeignKey(b => b.BankInfoDBId)
           .OnDelete(DeleteBehavior.Cascade); // Optional: Defines cascade delete

            builder.Entity<GenericFormCode>()
              .HasMany(a => a.listGenericFormProperties)
              .WithOne(b => b.genericFormCode)
              .HasForeignKey(b => b.GenericFormCodeId)
              .OnDelete(DeleteBehavior.Cascade); // Optional: Defines cascade delete

            builder.Entity<GenericFormCode>()
              .HasMany(a => a.listGenericFormApproveLogs)
              .WithOne(b => b.genericFormCode)
              .HasForeignKey(b => b.GenericFormCodeId)
              .OnDelete(DeleteBehavior.Cascade); // Optional: Defines cascade delete

            // one-one
            builder.Entity<RefundInfoDB>()
              .HasOne(d => d.checkInfoDB)
              .WithOne(c => c.refundInfoDB)
              .HasForeignKey<RefundInfoDB>(r => r.CheckInfoDBId)  // ✅ 加上這行！
                                                                  //.IsRequired()
              .OnDelete(DeleteBehavior.Cascade/*.Cascade*//*Restrict*//*.NoAction*/);

            builder.Entity<ProofDB>(entity =>
            {
                entity.HasMany(e => e.listAttachFiles)
                    .WithOne(a => a.Proof)
                    .HasForeignKey(a => a.ProofId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<ProofAttachFileDB>(entity =>
            {
                entity.HasIndex(e => new { e.ProofId, e.FileOrder })
                    .IsUnique();
            });

            builder.Entity<FidoStoredCredential>(entity =>
            {
                entity.HasIndex(e => e.Username);
                entity.HasIndex(e => e.CredentialId)
                    .IsUnique();
            });

            builder.Entity<FidoAuditLog>(entity =>
            {
                entity.HasIndex(e => e.User);
                entity.HasIndex(e => e.Timestamp);
            });

            // 多個 Dispatch → 同一個 GenericDecision（多對一）
            builder.Entity<Dispatch>()
                .HasOne(d => d.genericDecision)
                .WithMany()                          // GenericDecision 不需要反向集合
                .HasForeignKey(d => d.GenericDecisionId)
                .OnDelete(DeleteBehavior.SetNull)    // 刪除 GenericDecision 時，FK 設為 null
                .IsRequired(false);

            #region CheckDBEx 聚合根 mapping（全部獨立資料表，無 OwnsOne）
            // 命名空間別名
            // using Map = NIECheckCommon.Models.ECheckModelsG.Map;  ← 加至檔案頂端

            // ── CheckDBEx（聚合根）────────────────────────────────────────
            builder.Entity<NIECheckCommon.Models.ECheckModelsG.MapEx.CheckDBEx>(entity =>
            {
                entity.ToTable("CheckDBExs");
                entity.HasKey(e => e.Id);

                entity.HasOne(e => e.userSignedInfo)
                    .WithOne(c => c.checkDBEx)
                    .HasForeignKey<NIECheckCommon.Models.ECheckModelsG.MapEx.UserSignedInfo>("CheckDBExId")
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);

                //entity.HasOne(e => e.endorseSignedInfo)
                //    .WithOne(c => c.checkDBEx)
                //    .HasForeignKey<NIECheckCommon.Models.ECheckModelsG.MapEx.EndorseSignedInfo>("CheckDBExId")                                                                                                                                               EndorseSignedInfo >("CheckDBExId")
                //    .IsRequired(false)
                //    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.endorseSignedInfo)
                   .WithOne(c => c.checkDBEx)
                   .HasForeignKey<NIECheckCommon.Models.ECheckModelsG.MapEx.EndorseSignedInfo>("CheckDBExId")
                   .IsRequired(false)
                   .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.depositCheckInfo)
                    .WithOne(c => c.checkDBEx)
                    .HasForeignKey<NIECheckCommon.Models.ECheckModelsG.MapEx.DepositCheckInfo>("CheckDBExId")
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.returnCheckInfo)
                    .WithOne(c => c.checkDBEx)
                    .HasForeignKey<NIECheckCommon.Models.ECheckModelsG.MapEx.ReturnCheckInfo>("CheckDBExId")
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.userUnsignedData)
                    .WithOne(c => c.checkDBEx)
                    .HasForeignKey<NIECheckCommon.Models.ECheckModelsG.MapEx.UserUnsignedData>("CheckDBExId")
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // ── UserSignedInfo ────────────────────────────────────────────
            builder.Entity<NIECheckCommon.Models.ECheckModelsG.MapEx.UserSignedInfo>(entity =>
            {
                entity.HasOne(e => e.signedPayload)
                    .WithOne(p => p.userSignedInfo)
                    .HasForeignKey<NIECheckCommon.Models.ECheckModelsG.MapEx.UserSignedSignaturePayload>("UserSignedInfoId")
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // ── UserSignedSignaturePayload ─────────────────────────────────
            builder.Entity<NIECheckCommon.Models.ECheckModelsG.MapEx.UserSignedSignaturePayload>(entity =>
            {
                entity.HasOne(e => e.checkBaseInfo)
                    .WithOne(c => c.userSignedSignaturePayload)
                    .HasForeignKey<NIECheckCommon.Models.ECheckModelsG.MapEx.CheckBaseInfoForUserSigned>(c => c.UserSignedSignaturePayloadId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.payeeInfo)
                    .WithOne(p => p.userSignedSignaturePayload)
                    .HasForeignKey<NIECheckCommon.Models.ECheckModelsG.MapEx.PayeeInfo>(p => p.UserSignedSignaturePayloadId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // ── EndorseSignedInfo ─────────────────────────────────────────
            builder.Entity<NIECheckCommon.Models.ECheckModelsG.MapEx.EndorseSignedInfo>(entity =>
            {
                entity.HasOne(e => e.signedPayload)
                    .WithOne(p => p.endorseSignedInfo)
                    .HasForeignKey<NIECheckCommon.Models.ECheckModelsG.MapEx.EndorserSignedSignaturePayload>("EndorseSignedInfoId")
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // ── EndorserSignedSignaturePayload ────────────────────────────
            builder.Entity<NIECheckCommon.Models.ECheckModelsG.MapEx.EndorserSignedSignaturePayload>(entity =>
            {
                entity.HasOne(e => e.checkBaseInfo)
                    .WithOne(c => c.endorserSignedSignaturePayload)
                    .HasForeignKey<NIECheckCommon.Models.ECheckModelsG.MapEx.CheckBaseInfoForEndorser>(c => c.EndorserSignedSignaturePayloadId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.endorserInfo)
                    .WithOne(c => c.endorserSignedSignaturePayload)
                    .HasForeignKey<NIECheckCommon.Models.ECheckModelsG.MapEx.EndorserInfo>(c => c.EndorserSignedSignaturePayloadId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.endorseeInfo)
                    .WithOne(c => c.endorserSignedSignaturePayload)
                    .HasForeignKey<NIECheckCommon.Models.ECheckModelsG.MapEx.EndorseeInfo>(c => c.EndorserSignedSignaturePayloadId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // ── DepositCheckInfo ──────────────────────────────────────────
            builder.Entity<NIECheckCommon.Models.ECheckModelsG.MapEx.DepositCheckInfo>(entity =>
            {
                entity.HasOne(e => e.checkBaseInfo)
                    .WithOne(c => c.depositCheckInfo)
                    .HasForeignKey<NIECheckCommon.Models.ECheckModelsG.MapEx.CheckBaseInfoForDeposit>(c => c.DepositCheckInfoId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.holderInfo)
                    .WithOne(h => h.depositCheckInfo)
                    .HasForeignKey<NIECheckCommon.Models.ECheckModelsG.MapEx.HolderInfo>(h => h.DepositCheckInfoId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // ── ReturnCheckInfo ───────────────────────────────────────────
            builder.Entity<NIECheckCommon.Models.ECheckModelsG.MapEx.ReturnCheckInfo>(entity =>
            {
                entity.HasOne(e => e.checkBaseInfo)
                    .WithOne(c => c.returnCheckInfo)
                    .HasForeignKey<NIECheckCommon.Models.ECheckModelsG.MapEx.CheckBaseInfoForReturn>(c => c.ReturnCheckInfoId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.returnInfo)
                    .WithOne(r => r.returnCheckInfo)
                    .HasForeignKey<NIECheckCommon.Models.ECheckModelsG.MapEx.ReturnInfo>(r => r.ReturnCheckInfoId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // ── UserUnsignedData ──────────────────────────────────────────
            builder.Entity<NIECheckCommon.Models.ECheckModelsG.MapEx.UserUnsignedData>(entity =>
            {
                entity.HasOne(e => e.checkInfo)
                    .WithOne(c => c.userUnsignedData)
                    .HasForeignKey<NIECheckCommon.Models.ECheckModelsG.MapEx.CheckInfo>(c => c.UserUnsignedDataId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.bonds)
                    .WithOne(b => b.userUnsignedData)
                    .HasForeignKey<NIECheckCommon.Models.ECheckModelsG.MapEx.Bonds>(b => b.UserUnsignedDataId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.bankCheck)
                    .WithOne(b => b.userUnsignedData)
                    .HasForeignKey<NIECheckCommon.Models.ECheckModelsG.MapEx.BankCheck>(b => b.UserUnsignedDataId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(e => e.endorsement)
                    .WithOne(e => e.userUnsignedData)
                    .HasForeignKey(e => e.UserUnsignedDataId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(e => e.proofs)
                    .WithOne(p => p.userUnsignedData)
                    .HasForeignKey(p => p.UserUnsignedDataId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);
            }); 

            // ── EndorsementHistory ────────────────────────────────────────
            builder.Entity< NIECheckCommon.Models.ECheckModelsG.MapEx.EndorsementHistory >(entity =>
            {   
                entity.HasOne(e => e.endorserInfo)
                    .WithOne(r => r.endorsementHistory)
                    .HasForeignKey<NIECheckCommon.Models.ECheckModelsG.MapEx.HistoryEndorserInfo>(r => r.EndorsementHistoryId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.endorseeInfo)
                    .WithOne(r => r.endorsementHistory)
                    .HasForeignKey<NIECheckCommon.Models.ECheckModelsG.MapEx.HistoryEndorseeInfo>(r => r.EndorsementHistoryId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);
            });
            // ── SignedDataMsgDB ─────────────────────────────────────
            builder.Entity<SignedDataMsgDB>(entity =>
            {
                entity.HasOne(e => e.txListItem)
                    .WithOne(c => c.signedDataMsgDB)
                    .HasForeignKey<TxListItem>(c => c.SignedDataMsgDBId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);
            });
            #endregion CheckDBEx 聚合根 mapping

            #region EC Common Data (EC01-EC08) 自然鍵唯一索引
            builder.Entity<Ec01BankDetailDB>().HasIndex(e => e.BankCode).IsUnique();
            builder.Entity<Ec02BranchDetailDB>().HasIndex(e => e.BranchCode).IsUnique();
            builder.Entity<Ec03FeeCodeDetailDB>().HasIndex(e => e.FeeCode).IsUnique();
            builder.Entity<Ec04ErrorCodeDetailDB>().HasIndex(e => new { e.TxCategoryCode, e.StatusCode, e.TxErrorCode }).IsUnique();
            builder.Entity<Ec05PurposeCodeDetailDB>().HasIndex(e => e.PurposeCode).IsUnique();
            // CHANGED (2026-10-29): widened from ExchangeZoneCode alone to the composite
            // (ExchangeZoneCode, ExchangeZoneName) - NIECheckCommon's EcZoneAndCitySeedData.ExchangeZones
            // was restructured to one row PER CITY (several cities can legitimately share the same
            // ExchangeZoneCode), so ExchangeZoneCode alone can no longer be unique. The matching
            // Create/Update duplicate checks in Ec06ExchangeZoneDetailsController were widened the same
            // way. NOTE: this requires a real EF migration (Add-Migration/Update-Database) to actually
            // drop the old single-column unique index and create the new composite one in the DB - not
            // done here, no DB/compiler access from this session.
            builder.Entity<Ec06ExchangeZoneDetailDB>().HasIndex(e => new { e.ExchangeZoneCode, e.ExchangeZoneName }).IsUnique();
            builder.Entity<Ec07CityCodeDetailDB>().HasIndex(e => e.CityCode).IsUnique();
            builder.Entity<Ec08MemberDetailDB>().HasIndex(e => e.MemberCode).IsUnique();
            #endregion EC Common Data (EC01-EC08) 自然鍵唯一索引

            #region API9-API11
            builder.Entity<UnsignedData8DB>(entity =>
            {
                entity.HasMany(e => e.ListUnsignedData8DBProcesseds)
                    .WithOne(p => p.unsignedData8DB)
                    .HasForeignKey(p => p.UnsignedData8DBId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<SubmitReturnedDB>(entity =>
            {
                entity.HasMany(e => e.ListSubmitReturnedDBProcesseds)
                    .WithOne(p => p.submitReturnedDB)
                    .HasForeignKey(p => p.SubmitReturnedDBId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            #endregion API9-API11
            //#region TransDataDB 聚合根 mapping
            //// ════════════════════════════════════════════════════════
            //// TransDataDB 聚合根 mapping
            //// ════════════════════════════════════════════════════════
            //builder.Entity<NIECheckCommon.Models.ECheckModelsG.Map.TransDataDB>(entity =>
            //{
            //    entity.ToTable("TransDataDBs");
            //    entity.HasKey(e => e.Id);

            //    // one-to-one → UserSignedInfoDB
            //    entity.HasOne(e => e.userSignedInfo)
            //        .WithOne(c => c.transDataDB)
            //        .HasForeignKey<NIECheckCommon.Models.ECheckModelsG.Map.UserSignedInfoDB>(c => c.TransDataDBId)
            //        .IsRequired(false)
            //        .OnDelete(DeleteBehavior.Cascade);

            //    // one-to-one → EndorseSignedInfoDB
            //    entity.HasOne(e => e.endorseSignedInfo)
            //        .WithOne(c => c.transDataDB)
            //        .HasForeignKey<NIECheckCommon.Models.ECheckModelsG.Map.EndorseSignedInfoDB>(c => c.TransDataDBId)
            //        .IsRequired(false)
            //        .OnDelete(DeleteBehavior.Cascade);

            //    // one-to-one → DepositCheckInfo（共用已有 Map 子類別）
            //    entity.HasOne(e => e.depositCheckInfo)
            //        .WithOne()                          // DepositCheckInfo 已有 checkDBEx 反向導覽，這裡另開一條
            //        .HasForeignKey<NIECheckCommon.Models.ECheckModelsG.Map.DepositCheckInfo>("TransDataDBId_Dep")
            //        .IsRequired(false)
            //        .OnDelete(DeleteBehavior.Cascade);

            //    // one-to-one → ReturnCheckInfo（共用已有 Map 子類別）
            //    entity.HasOne(e => e.returnCheckInfo)
            //        .WithOne()
            //        .HasForeignKey<NIECheckCommon.Models.ECheckModelsG.Map.ReturnCheckInfo>("TransDataDBId_Ret")
            //        .IsRequired(false)
            //        .OnDelete(DeleteBehavior.Cascade);

            //    // one-to-one → UserUnsignedData（共用已有 Map 子類別）
            //    entity.HasOne(e => e.userUnsignedData)
            //        .WithOne()
            //        .HasForeignKey<NIECheckCommon.Models.ECheckModelsG.Map.UserUnsignedData>("TransDataDBId_Uud")
            //        .IsRequired(false)
            //        .OnDelete(DeleteBehavior.Cascade);
            //});

            //// ── UserSignedInfoDB：signedPayload 巢狀 OwnsOne 展平 ──
            //builder.Entity<NIECheckCommon.Models.ECheckModelsG.Map.UserSignedInfoDB>(entity =>
            //{
            //    // signedPayload → OwnsOne 展平
            //    entity.OwnsOne(e => e.signedPayload, payload =>
            //    {
            //        // signedPayload.checkBaseInfo → 再往下一層 OwnsOne
            //        payload.OwnsOne(p => p.checkBaseInfo);

            //        // signedPayload.payeeInfo → OwnsOne 展平
            //        payload.OwnsOne(p => p.payeeInfo);
            //    });
            //});

            //// ── EndorseSignedInfoDB：signedPayload 巢狀 OwnsOne 展平
            //builder.Entity<NIECheckCommon.Models.ECheckModelsG.Map.EndorseSignedInfoDB>(entity =>
            //{
            //    entity.OwnsOne(e => e.signedPayload, payload =>
            //    {
            //        // signedPayload.checkBaseInfo
            //        payload.OwnsOne(p => p.checkBaseInfo);

            //        // signedPayload.endorserInfo
            //        payload.OwnsOne(p => p.endorserInfo);

            //        // signedPayload.endorseeInfo
            //        payload.OwnsOne(p => p.endorseeInfo);
            //    });
            //});
            //#endregion TransDataDB 聚合根 mapping
        }

        #endregion initial

        #region BorderCollie 
        public DbSet<ControllerTrace> ControllerTraces { get; set; } = default!;
        public DbSet<URLParam> URLParams { get; set; } = default!;

        public DbSet<NIDictionary> NIDictionaries { get; set; } = default!;
        #endregion borderCollie 

       
        #region NICheck
        public DbSet<BankInfoDB> BankInfoDBs { get; set; } = default!;
        public DbSet<SignedDataMsgDB> SignedDataMsgDBs { get; set; } = default!;
        public DbSet<AliasDB> AliasDBs { get; set; } = default!;
        public DbSet<CheckInfoDB> CheckInfoDBs { get; set; } = default!;
        public DbSet<EndorsementDB> EndorsementDBs { get; set; } = default!;
        public DbSet<EndorsementExtendedDB> EndorsementExtendedDBs { get; set; } = default!;
        public DbSet<ProofDB> ProofDBs { get; set; } = default!;
        public DbSet<BondDB> BondDBs { get; set; } = default!;
        //public DbSet<ProofAttachDB> ProofAttachDBs { get; set; } = default!;
        public DbSet<RefundInfoDB> RefundInfoDBs { get; set; } = default!;
        public DbSet<CheckAccountInfoDB> CheckAccountInfoDBs { get; set; } = default!;
        public DbSet<NIECheckCommon.Models.GenericFormCode> GenericFormCode { get; set; } = default!;

        public DbSet<UnsignedData8DB> UnsignedData8DBs { get; set; } = default!;
        public DbSet<UnsignedData8DBProcessed> UnsignedData8DBProcesseds { get; set; } = default!;

        public DbSet<SubmitReturnedDB> SubmitReturnedDBs { get; set; } = default!;
        public DbSet<SubmitReturnedDBProcessed> SubmitReturnedDBProcesseds { get; set; } = default!;

        public DbSet<NIECheckCommon.Models.GenericDecision> GenericDecisions { get; set; } = default!;

        public DbSet<NIECheckCommon.Models.ECheckModelsG.MapEx.CheckDBEx> CheckDBExs { get; set; } = default!;

        // Was missing here (present in NIECheck's own Identity_DbContext.cs), which is why SeqNoGenerator.
        // GenerateAsync's _db.Set<DailySeqCounter>() threw "Cannot create a DbSet for 'DailySeqCounter'
        // because this type is not included in the model for the context." - EF Core only discovers an
        // entity type via a DbSet<T> property (or an explicit modelBuilder.Entity<T>() call), and nothing
        // else in this context's model graph references DailySeqCounter, so without this property it was
        // never added to the model at all. Every API08/OutGoing/InGoing call that goes through
        // SendMessageWrapperAsync (which calls SeqNoGenerator.GenerateAsync for the message's seqNo) hit
        // this. NOTE: adding the DbSet only fixes the C#-side model - the physical "DailySeqCounters" table
        // (BizDate nvarchar(8) PK, LastValue int) also needs to exist in this project's actual SQL Server
        // database; NIBankECheck has no Migrations folder/mechanism (unlike NIECheck, whose rev38 migration
        // created this same table), so that table must be created manually - see NIECheck's rev38 migration
        // for the exact schema if a CREATE TABLE script is needed here too.
        public DbSet<DailySeqCounter> DailySeqCounters { get; set; } = default!;

        //public DbSet<NIECheckCommon.Models.ECheckModelsG.Map.TransDataDB> TransDataDBs { get; set; } = default!;

        #endregion NICheck

        #region EC Common Data (EC01-EC08) tables
        // EC01-EC08（V4 規格「共用資料檔」）的 DB 版本，見 NIECheckCommon/Models/EcCommonDataDBModels.cs
        // 的說明（為何是獨立的 *DB 衍生類別，而不是直接改 EcCommonDataModels.cs 的 8 個原始類別）。
        public DbSet<Ec01BankDetailDB> Ec01BankDetails { get; set; } = default!;
        public DbSet<Ec02BranchDetailDB> Ec02BranchDetails { get; set; } = default!;
        public DbSet<Ec03FeeCodeDetailDB> Ec03FeeCodeDetails { get; set; } = default!;
        public DbSet<Ec04ErrorCodeDetailDB> Ec04ErrorCodeDetails { get; set; } = default!;
        public DbSet<Ec05PurposeCodeDetailDB> Ec05PurposeCodeDetails { get; set; } = default!;
        public DbSet<Ec06ExchangeZoneDetailDB> Ec06ExchangeZoneDetails { get; set; } = default!;
        public DbSet<Ec07CityCodeDetailDB> Ec07CityCodeDetails { get; set; } = default!;
        public DbSet<Ec08MemberDetailDB> Ec08MemberDetails { get; set; } = default!;
        #endregion EC Common Data (EC01-EC08) tables

        #region Fido2 tables
        public DbSet<FidoStoredCredential> FidoStoredCredentials { get; set; } = default!;
        public DbSet<FidoAuditLog> FidoAuditLogs { get; set; } = default!;
        #endregion Fido2 tables

        #region TaskFlow tables
        public DbSet<Dispatch> Dispatches { get; set; } = default!;
        public DbSet<TaskFlow> TaskFlows { get; set; } = default!;
        #endregion TaskFlow tables

        #region Fido2 functions
        public List<PublicKeyCredentialDescriptor> GetUserCredentials(string username)
        {
            return FidoStoredCredentials
                .AsNoTracking()
                .Where(x => x.Username == username)
                .Select(x => new PublicKeyCredentialDescriptor(x.CredentialId))
                .ToList();
        }

        public FidoStoredCredential? GetCredentialById(string credentialId)
        {
            var credentialIdBytes = Base64UrlEncoder.DecodeBytes(credentialId);

            return FidoStoredCredentials
                .FirstOrDefault(x => x.CredentialId.SequenceEqual(credentialIdBytes));
        }

        public async Task<bool> IsCredentialIdUniqueToUserAsync(byte[] credentialId, CancellationToken cancellationToken = default)
        {
            return !await FidoStoredCredentials
                .AsNoTracking()
                .AnyAsync(x => x.CredentialId.SequenceEqual(credentialId), cancellationToken);
        }

        public void UpdateSignatureCounter(int id, uint counter)
        {
            var credential = FidoStoredCredentials.FirstOrDefault(x => x.Id == id);
            if (credential is null)
                return;

            credential.SignatureCounter = counter;
            SaveChanges();
        }

        public void SaveAuditLog(FidoAuditLog auditLog)
        {
            FidoAuditLogs.Add(auditLog);
            SaveChanges();
        }

        public async Task SaveAuditLogAsync(FidoAuditLog auditLog, CancellationToken cancellationToken = default)
        {
            FidoAuditLogs.Add(auditLog);
            await SaveChangesAsync(cancellationToken);
        }
        #endregion Fido2 functions
    }

}