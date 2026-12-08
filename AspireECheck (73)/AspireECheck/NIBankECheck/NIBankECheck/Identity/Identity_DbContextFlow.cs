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
    public class Identity_DbContextFlow : IdentityDbContext<Custom_IdentityUser>
    {
        #region initial
        public Identity_DbContextFlow() { }

        public static Identity_DbContextFlow Create()
        {
            return new Identity_DbContextFlow();
        }
        public Identity_DbContextFlow(DbContextOptions<Identity_DbContextFlow> options)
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
            #endregion CheckDBEx 聚合根 mapping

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
        public DbSet<NIECheckCommon.Models.GenericDecision> GenericDecisions { get; set; } = default!;

        public DbSet<NIECheckCommon.Models.ECheckModelsG.MapEx.CheckDBEx> CheckDBExs { get; set; } = default!;

        #endregion NICheck
        #region Fido2 tables
        public DbSet<FidoStoredCredential> FidoStoredCredentials { get; set; } = default!;
        public DbSet<FidoAuditLog> FidoAuditLogs { get; set; } = default!;
        #endregion Fido2 tables

        #region TaskFlow tables
        public DbSet<Dispatch> Dispatches { get; set; } = default!;
        public DbSet<TaskFlow> TaskFlows { get; set; } = default!;
        public DbSet<GenericAccountGroup> GenericAccountGroups { get; set; } = default!;
        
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