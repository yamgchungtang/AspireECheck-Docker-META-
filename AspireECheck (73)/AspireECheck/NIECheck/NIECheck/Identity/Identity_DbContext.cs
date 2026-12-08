using Elfie.Serialization;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NIECheckCommon.Models;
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
using System.Text.Json;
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

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            //if (!optionsBuilder.IsConfigured)
            //{
            //    string arg1 = "";
            //    string arg2 = "";

            //    IConfiguration configuration0 = new ConfigurationBuilder().AddJsonFile("appsettings.json", true, true).Build();
            //    YTBConfig ytb4Config = new YTBConfig(configuration0);
            //    string connectionString0 = /*configuration0*/ytb4Config.GetConnectionString("YTDB_Connection");

            //    var list = connectionString0.Split(";");
            //    foreach (var item in list)
            //    {
            //        if (item.StartsWith("Data Source="))
            //        {
            //            int len = "Data Source=".Length;
            //            arg1 = item.Substring(len);
            //        }
            //        else if (item.StartsWith("Server="))
            //        {
            //            int len = "Server=".Length;
            //            arg1 = item.Substring(len);
            //        }
            //        else if (item.StartsWith("User Id="))
            //        {
            //            int len = "User Id=".Length;
            //            arg2 = item.Substring(len);
            //        }
            //    }

            //    string ps = YTBUserInfo.UserInfo.GetUserValue(arg1, arg2);

            //    string outSt = "";
            //    foreach (var item in list)
            //    {
            //        if (item.StartsWith("Abc="))
            //        {
            //            string newone = "Password=" + ps;
            //            outSt += newone + ";";
            //        }
            //        else
            //        {
            //            outSt += item + ";";
            //        }
            //    }
            //    //outSt = "Server=192.168.1.211,1433;User ID=sa;Password=REDACTED_CONFIGURE_LOCALLY;Connect Timeout=30;Integrated Security=false;database=ESS; TrustServerCertificate=true";
            //    optionsBuilder.UseSqlServer(outSt);
            //}

            // ✅ 恢復 IsConfigured 檢查：若 DI 已注入連線字串則跳過（用於 runtime）
            // 只在沒有被 DI 設定時才執行（例如 EF migrations CLI）
            if (!optionsBuilder.IsConfigured)
            {
                IConfiguration configuration0 = new ConfigurationBuilder()
                    .AddJsonFile("appsettings.json", true, true)
                    .Build();
                YTBConfig ytb4Config = new YTBConfig(configuration0);
                string connectionString0 = ytb4Config.GetConnectionString("YTDB_Connection");

                var list = connectionString0.Split(";");
                string arg1 = "";
                string arg2 = "";

                foreach (var item in list)
                {
                    if (item.StartsWith("Data Source="))
                        arg1 = item.Substring("Data Source=".Length);
                    else if (item.StartsWith("Server="))
                        arg1 = item.Substring("Server=".Length);
                    else if (item.StartsWith("User Id="))
                        arg2 = item.Substring("User Id=".Length);
                }

                string ps = YTBUserInfo.UserInfo.GetUserValue(arg1, arg2);

                string outSt = "";
                foreach (var item in list)
                {
                    outSt += item.StartsWith("Abc=")
                        ? "Password=" + ps + ";"
                        : item + ";";
                }

                optionsBuilder.UseSqlServer(outSt,
                    sqlOptions =>
                    {
                        sqlOptions.CommandTimeout(120);
                        // Same resiliency already applied to NIBankECheck's DbContexts (see that project's
                        // Program.cs) - without this, a transient SQL Server connectivity blip (TCP timeout/
                        // reset, seen in this service's own log as Error Number 10054/10060) surfaces as
                        // "An exception has been raised that is likely due to a transient failure..." and can
                        // leave the pooled connection in a broken state, so the *next* command on it throws
                        // "作業無效。已經關閉連接。" (InvalidOperationException: connection already closed)
                        // instead of being retried.
                        sqlOptions.EnableRetryOnFailure(
                            maxRetryCount: 5,
                            maxRetryDelay: TimeSpan.FromSeconds(30),
                            errorNumbersToAdd: null);
                    });
            }
        }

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


            //builder.Entity<ProofItemDB>()
            //  .HasOne(d => d.proofDB)
            //  .WithMany(c => c.proofItems)
            //  .HasForeignKey(d => d.ProofDBId)
            //  //.IsRequired()
            //  .OnDelete(DeleteBehavior.Cascade/*.Cascade*//*Restrict*//*.NoAction*/);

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

            //builder.Entity<ProofDB>(entity =>
            //{
            //    // ✅ 关键：配置 AttachFiles 的 JSON 转换
            //    entity.Property(e => e.AttachFiles)
            //        .HasColumnType("nvarchar(max)")
            //        .HasConversion(
            //            v => JsonSerializer.Serialize(v, (JsonSerializerOptions)null),
            //            v => JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions)null)
            //        );
            //});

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
            builder.Entity<NIECheckCommon.Models.ECheckModelsG.MapEx.EndorsementHistory>(entity =>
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
            }
            );

            // ── RetrieveReturnDB ─────────────────────────────────────
            builder.Entity<RetrieveReturnDB>(entity =>
            {
                entity.HasMany(e => e.ListRetrieveReturnDBProcesseds)
                    .WithOne(p => p.retrieveReturnDB)
                    .HasForeignKey(p => p.RetrieveReturnDBId)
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
        public DbSet<RefundInfoDB> RefundInfoDBs { get; set; } = default!;
        public DbSet<PaidFTPRecordDB> PaidFTPRecordDBs { get; set; } = default!;

        public DbSet<RetrieveReturnDB> RetrieveReturnDBs { get; set; } = default!;
        public DbSet<RetrieveReturnDBProcessed> RetrieveReturnDBProcesseds { get; set; } = default!;
        public DbSet<RetrieveReturnedCheckDetailRecordDB> RetrieveReturnedCheckDetailRecordDBs { get; set; } = default!;
        

        public DbSet<NIECheckCommon.Models.ECheckModelsG.MapEx.CheckDBEx> CheckDBExs { get; set; } = default!;

        public DbSet<DailySeqCounter> DailySeqCounters { get; set; } = default!;

        //public DbSet<ProofAttachDB> ProofAttachDBs { get; set; } = default!;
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
    }

}