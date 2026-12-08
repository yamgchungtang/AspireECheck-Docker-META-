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
            {
                string arg1 = "";
                string arg2 = "";

                IConfiguration configuration0 = new ConfigurationBuilder().AddJsonFile("appsettings.json", true, true).Build();
                YTBConfig ytb4Config = new YTBConfig(configuration0);
                string connectionString0 = /*configuration0*/ytb4Config.GetConnectionString("YTDB_Connection");

                var list = connectionString0.Split(";");
                foreach (var item in list)
                {
                    if (item.StartsWith("Data Source="))
                    {
                        int len = "Data Source=".Length;
                        arg1 = item.Substring(len);
                    }
                    else if (item.StartsWith("Server="))
                    {
                        int len = "Server=".Length;
                        arg1 = item.Substring(len);
                    }
                    else if (item.StartsWith("User Id="))
                    {
                        int len = "User Id=".Length;
                        arg2 = item.Substring(len);
                    }
                }

                string ps = YTBUserInfo.UserInfo.GetUserValue(arg1, arg2);

                string outSt = "";
                foreach (var item in list)
                {
                    if (item.StartsWith("Abc="))
                    {
                        string newone = "Password=" + ps;
                        outSt += newone + ";";
                    }
                    else
                    {
                        outSt += item + ";";
                    }
                }
                //outSt = "Server=192.168.1.211,1433;User ID=sa;Password=REDACTED_CONFIGURE_LOCALLY;Connect Timeout=30;Integrated Security=false;database=ESS; TrustServerCertificate=true";
                optionsBuilder.UseSqlServer(outSt);
            }

            //if (!optionsBuilder.IsConfigured)
            //{
            //    IConfiguration configuration = new ConfigurationBuilder().AddJsonFile("appsettings.json", true, true).Build();
            //    string connectionString = configuration.GetConnectionString("Identity_Connection");
            //    optionsBuilder.UseSqlServer(connectionString);
            //}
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
        
        //public DbSet<ProofAttachDB> ProofAttachDBs { get; set; } = default!;
        #endregion NICheck
    }

}