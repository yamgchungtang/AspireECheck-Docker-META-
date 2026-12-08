using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using System;
using System.Collections.Generic;

namespace FCB_BroadCast_Api.Models
{
    public partial class NIBASEFBKContext : DbContext
    {
        public NIBASEFBKContext()
        {
        }

        public NIBASEFBKContext(DbContextOptions<NIBASEFBKContext> options)
            : base(options)
        {
        }

        public virtual DbSet<Accessto> Accesstos { get; set; } = null!;
        public virtual DbSet<AppendixDoc> AppendicesDoc { get; set; } = null!;
        public virtual DbSet<BatchDatasystem> BatchDatasystems { get; set; } = null!;
        public virtual DbSet<BkNiuser> BkNiusers { get; set; } = null!;
        public virtual DbSet<BusinessidDocMapping> BusinessidDocMappings { get; set; } = null!;
        public virtual DbSet<BusinessidMapping> BusinessidMappings { get; set; } = null!;
        public virtual DbSet<CompanyidMapping> CompanyidMappings { get; set; } = null!;
        public virtual DbSet<DbconfigMapping> DbconfigMappings { get; set; } = null!;
        public virtual DbSet<Doc> Docs { get; set; } = null!;
        public virtual DbSet<Docsystem> Docsystems { get; set; } = null!;
        public virtual DbSet<DoctypeMapping> DoctypeMappings { get; set; } = null!;
        public virtual DbSet<ErrorcodeMapping> ErrorcodeMappings { get; set; } = null!;
        public virtual DbSet<FtpMapping> FtpMappings { get; set; } = null!;
        public virtual DbSet<Hjourtotl> Hjourtotls { get; set; } = null!;
        public virtual DbSet<Hjourtotlc> Hjourtotlcs { get; set; } = null!;
        public virtual DbSet<Hjourtotlj> Hjourtotljs { get; set; } = null!;
        public virtual DbSet<Jourtotl> Jourtotls { get; set; } = null!;
        public virtual DbSet<JourtotlDoc> JourtotlDocs { get; set; } = null!;
        public virtual DbSet<Jourtotlc> Jourtotlcs { get; set; } = null!;
        public virtual DbSet<Jourtotlcn> Jourtotlcns { get; set; } = null!;
        public virtual DbSet<Jourtotlj> Jourtotljs { get; set; } = null!;
        public virtual DbSet<Jourtotlv> Jourtotlvs { get; set; } = null!;
        public virtual DbSet<Mmalmp> Mmalmps { get; set; } = null!;
        public virtual DbSet<Nigroup> Nigroups { get; set; } = null!;
        public virtual DbSet<Nimmalid> Nimmalids { get; set; } = null!;
        public virtual DbSet<Nipdatum> Nipdata { get; set; } = null!;
        public virtual DbSet<Niserial> Niserials { get; set; } = null!;
        public virtual DbSet<Niuser> Niusers { get; set; } = null!;
        public virtual DbSet<Prop> Props { get; set; } = null!;
        public virtual DbSet<QueryipcheckMapping> QueryipcheckMappings { get; set; } = null!;
        public virtual DbSet<Sendmessage> Sendmessages { get; set; } = null!;
        public virtual DbSet<UserCheckConfig> UserCheckConfigs { get; set; } = null!;
        public virtual DbSet<Userpcdata> Userpcdatas { get; set; } = null!;

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see http://go.microsoft.com/fwlink/?LinkId=723263.
                optionsBuilder.UseSqlServer("Data Source=192.168.1.211;Initial Catalog=NIBASE-FBK;User ID=sa;Password=REDACTED_CONFIGURE_LOCALLY;Connect Timeout=30;Encrypt=False;TrustServerCertificate=False;ApplicationIntent=ReadWrite;MultiSubnetFailover=False");
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AppendixDoc>(entity =>
            {
                entity.HasKey(e => new { e.Nilobid, e.ImageName })
                    .HasName("PK_appendix_doc_1");
            });

            modelBuilder.Entity<BkNiuser>(entity =>
            {
                entity.HasKey(e => e.Uid)
                    .HasName("bk_niusers_PK_01");
            });

            modelBuilder.Entity<BusinessidDocMapping>(entity =>
            {
                entity.HasKey(e => e.Mcode)
                    .HasName("businessIDDoc_code");
            });

            modelBuilder.Entity<BusinessidMapping>(entity =>
            {
                entity.HasKey(e => e.Code)
                    .HasName("businessID_code");
            });

            modelBuilder.Entity<CompanyidMapping>(entity =>
            {
                entity.Property(e => e.Printcount).IsFixedLength();
            });

            modelBuilder.Entity<Doc>(entity =>
            {
                entity.HasKey(e => new { e.Nilobid, e.Niver })
                    .HasName("PK_doc_1");
            });

            modelBuilder.Entity<Docsystem>(entity =>
            {
                entity.HasKey(e => new { e.Nilobid, e.Niver });
            });

            modelBuilder.Entity<Mmalmp>(entity =>
            {
                entity.HasKey(e => new { e.Nislid, e.Nimainid, e.Niformat })
                    .HasName("PK_slmap");
            });

            modelBuilder.Entity<Nimmalid>(entity =>
            {
                entity.HasKey(e => new { e.Slpersonid, e.Slmainid, e.Res2 });
            });

            modelBuilder.Entity<Niserial>(entity =>
            {
                entity.HasKey(e => new { e.Companyno, e.Accountno, e.Serialno });
            });

            modelBuilder.Entity<Niuser>(entity =>
            {
                entity.HasKey(e => e.Uid)
                    .HasName("niusers_PK_01");
            });

            modelBuilder.Entity<Prop>(entity =>
            {
                entity.HasKey(e => new { e.Nitype, e.Nitypename })
                    .HasName("PK_type");
            });

            modelBuilder.Entity<Userpcdata>(entity =>
            {
                entity.HasKey(e => e.MachineName)
                    .HasName("PK_UserData");
            });

            OnModelCreatingPartial(modelBuilder);
        }

        partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
    }
}
