using Elfie.Serialization;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NIECheckCommon.Models;
using NIGateV3._1.Common;
using NIGateV3._1.Identity.Models;
using NIGateV3._1.Models;
using NIGateV3._1.SignModels;
using System;
using System.Configuration;
using System.Linq;
using System.Reflection.Emit;
using static System.Runtime.InteropServices.JavaScript.JSType;
using NIECheckCommon.Models.ECheckModels;

#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解
namespace NIGateV3._1.Identity
{
    public class Identity_DbContextOut : IdentityDbContext<Custom_IdentityUser>
    {
        #region initial
        public Identity_DbContextOut() { }

        public static Identity_DbContextOut Create()
        {
            return new Identity_DbContextOut();
        }

        public Identity_DbContextOut(DbContextOptions<Identity_DbContextOut> options)
            : base(options)
        {
        }

        // ✅ 完全移除 OnConfiguring - 讓 Program.cs 控制所有配置
        // protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        // {
        //     // 不做任何事，讓 Program.cs 中的配置優先
        // }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<NIDictionary>().HasData(new NIDictionary { Id = -1, Volumn = "AddRoles", Key = "uu", Value = "super" });
            builder.Entity<NIDictionary>().HasData(new NIDictionary { Id = -2, Volumn = "AddRoles", Key = "user", Value = "uu" });

            builder.Entity<EndorsementDB>()
                .HasOne(d => d.checkInfoDB)
                .WithMany(c => c.listEndorsementDB)
                .HasForeignKey(d => d.CheckInfoDBId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<EndorsementExtendedDB>()
               .HasOne(d => d.checkInfoDB)
               .WithMany(c => c.listEndorsementExtendedDB)
               .HasForeignKey(d => d.CheckInfoDBId)
               .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<BondDB>()
               .HasOne(d => d.checkInfoDB)
               .WithMany(c => c.listBondDB)
               .HasForeignKey(d => d.CheckInfoDBId)
               .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ProofDB>()
               .HasOne(d => d.checkInfoDB)
               .WithMany(c => c.listProofDB)
               .HasForeignKey(d => d.CheckInfoDBId)
               .OnDelete(DeleteBehavior.Cascade);

            //builder.Entity<ProofAttachDB>()
            //   .HasOne(d => d.checkInfoDB)
            //   .WithMany(c => c.listProofAttachDB)
            //   .HasForeignKey(d => d.CheckInfoDBId)
            //   .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<BankInfoDB>()
           .HasMany(a => a.listAliasDB)
           .WithOne(b => b.bankInfoDB)
           .HasForeignKey(b => b.BankInfoDBId)
           .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<PayeeReference>()
                .HasIndex(p => new {
                    p.holderName,
                    p.payeeAcctInfo,
                    p.payeeNo,
                    p.payeeIdNo,
                    p.payeeBkCod,
                    p.drwrAcctNo,
                    p.payingBkCod
                })
                .IsUnique()
                .HasDatabaseName("IX_Unique_Payee_Reference");

            builder.Entity<PayeeReference>()
                .HasIndex(p => new { p.drwrAcctNo, p.payingBkCod, p.holderName })
                .IncludeProperties(p => new { p.refCount, p.lastRef }); // If using SQL Server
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
            });
            // ── PendingIssuanceDB / co-signature staging (multi-signature, strict order) ──
            builder.Entity<NIECheckCommon.Models.ECheckModelsG.PendingIssuanceDB>(entity =>
            {
                entity.Property(e => e.Status).HasConversion<string>();
            });

            builder.Entity<NIECheckCommon.Models.ECheckModelsG.PendingIssuanceSignerDB>(entity =>
            {
                entity.Property(e => e.Status).HasConversion<string>();
            });

            builder.Entity<NIECheckCommon.Models.ECheckModelsG.PendingIssuanceSignerDB>()
                .HasOne(d => d.pendingIssuanceDB)
                .WithMany(p => p.listPendingIssuanceSignerDB)
                .HasForeignKey(d => d.PendingIssuanceDBId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<NIECheckCommon.Models.ECheckModelsG.PendingIssuanceEventDB>()
                .HasOne(d => d.pendingIssuanceDB)
                .WithMany(p => p.listPendingIssuanceEventDB)
                .HasForeignKey(d => d.PendingIssuanceDBId)
                .OnDelete(DeleteBehavior.Cascade);

            // ── AccountRequiredSignerDB / 帳戶角色名冊 (供 CreatePendingIssuance 未指定
            // RequiredSigners 時的預設來源，只有 IsActive 項目參與此唯一約束) ──
            builder.Entity<NIECheckCommon.Models.ECheckModelsG.AccountRequiredSignerDB>(entity =>
            {
                entity.HasIndex(e => new { e.AccountId, e.Order })
                    .HasDatabaseName("IX_AccountRequiredSignerDB_AccountId_Order_Active")
                    .IsUnique()
                    .HasFilter("[IsActive] = 1");
            });
            #endregion CheckDBEx 聚合根 mapping


            #region API9-API11
            builder.Entity<UnsignedData10DB>(entity =>
            {
                entity.HasMany(e => e.ListUnsignedData10DBProcesseds)
                    .WithOne(p => p.unsignedData10DB)
                    .HasForeignKey(p => p.UnsignedData10DBId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<RetrieveReturnDB>(entity =>
            {
                entity.HasMany(e => e.ListRetrieveReturnDBProcesseds)
                    .WithOne(p => p.retrieveReturnDB)
                    .HasForeignKey(p => p.RetrieveReturnDBId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);
            }); 
            #endregion API9-API11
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

        public DbSet<UnsignedData10DB> UnsignedData10DBs { get; set; } = default!;
        public DbSet<UnsignedData10DBProcessed> UnsignedData10DBProcesseds { get; set; } = default!;
        public DbSet<RetrieveReturnDB> RetrieveReturnDBs { get; set; } = default!;
        public DbSet<RetrieveReturnDBProcessed> RetrieveReturnDBProcesseds   { get; set; } = default!;

        public DbSet<RefundInfoDB> RefundInfoDBs { get; set; } = default!;
        //public DbSet<ProofAttachDB> ProofAttachDBs { get; set; } = default!;
        public DbSet<NIECheckCommon.Models.ECheckModels.PayeeReference> PayeeReferences { get; set; } = default!;
        public DbSet<NIECheckCommon.Models.ECheckModelsG.MapEx.CheckDBEx> CheckDBExs { get; set; } = default!;
        public DbSet<NIECheckCommon.Models.ECheckModelsG.PendingIssuanceDB> PendingIssuanceDBs { get; set; } = default!;
        public DbSet<NIECheckCommon.Models.ECheckModelsG.PendingIssuanceSignerDB> PendingIssuanceSignerDBs { get; set; } = default!;
        public DbSet<NIECheckCommon.Models.ECheckModelsG.PendingIssuanceEventDB> PendingIssuanceEventDBs { get; set; } = default!;
        public DbSet<NIECheckCommon.Models.ECheckModelsG.AccountRequiredSignerDB> AccountRequiredSignerDBs { get; set; } = default!;

        
        #endregion NICheck
    }
}