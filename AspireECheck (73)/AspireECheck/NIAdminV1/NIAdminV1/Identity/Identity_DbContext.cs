using Elfie.Serialization;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NIAdminV1.Common;
using NIAdminV1.Identity.Models;
using NIAdminV1.Models;
using NIAdminV1.Models;
using NIAdminV1.Models;
//using NIAdminV1.SignModels;
using StackExchange.Redis;
using System;
using System.Configuration;
using System.Linq;
using System.Reflection.Emit;
using static System.Runtime.InteropServices.JavaScript.JSType;
//using NIAdminV1.Identity.MegaModels;

#pragma warning disable CS1591 // 遺漏公用可見類型或成員的 XML 註解
namespace NIAdminV1.Identity
{
    public class Identity_DbContext : IdentityDbContext<Custom_IdentityUser>
    {
        #region initial
        public Identity_DbContext() { }
		//----------//----------//----------//----------//
        public static Identity_DbContext Create()
        {
            return new Identity_DbContext();
        }
		//----------//----------//----------//
        public Identity_DbContext(DbContextOptions<Identity_DbContext> options) : base(options)
        {
			//Code Enter Here
        }
		//----------//----------//----------//----------//
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            //if (!optionsBuilder.IsConfigured)
            //{
				//IConfiguration configuration = new ConfigurationBuilder().AddJsonFile("appsettings.json", true, true).Build();
				//-----
				//string connectionString = configuration.GetConnectionString("Identity_Connection");
				
				
				//optionsBuilder.UseSqlServer(connectionString);
            //}
            //if (!optionsBuilder.IsConfigured)
            //{
                string arg1 = "";
                string arg2 = "";
				//----------
                IConfiguration configuration0 = new ConfigurationBuilder().AddJsonFile("appsettings.json", true, true).Build();
				//----------
                YTBConfig ytb4Config = new YTBConfig(configuration0);
				//----------
                string connectionString0 = /*configuration0*/ytb4Config.GetConnectionString("YTDB_Connection");
				//-----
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
				//----------//----------//----------//----------//----------//
                string ps = YTBUserInfo.UserInfo.GetUserValue(arg1, arg2);
				//----------
                string outSt = "";
				
				
                foreach (var item in list)
                {
                    if (item.StartsWith("Abc="))
                    {
                        string newone = "Password=" + ps;
						
						
                        outSt += newone + ";";
                    }
                    else
                        outSt += item + ";";
                }
                //outSt = "Server=192.168.1.211,1433;User ID=sa;Password=REDACTED_CONFIGURE_LOCALLY;Connect Timeout=30;Integrated Security=false;database=ESS; TrustServerCertificate=true";
				
                optionsBuilder.UseSqlServer(outSt);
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
            // FIDO2/passkey credentials + step-up signing intents (see Identity/Models/
            // WebAuthnCredential.cs and SigningIntent.cs) - loose FK on UserId, same
            // convention as UserSession above (no navigation property, no DB-level FK
            // constraint to AspNetUsers).
            builder.Entity<WebAuthnCredential>().HasIndex(c => c.UserId);
            builder.Entity<WebAuthnCredential>().HasIndex(c => c.CredentialId).IsUnique();
            builder.Entity<SigningIntent>().HasIndex(s => s.UserId);
            // Sequential (multi-signer) organization signing - see Identity/Models/SequentialSigning.cs.
            // History must survive an organization being deactivated, so requests restrict deletes.
            builder.Entity<SigningRequest>()
                .HasOne(r => r.Organization).WithMany().HasForeignKey(r => r.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
            // Same reasoning extends to a request's own Steps/Events: this is the non-repudiation
            // audit trail for a signed check, so a SigningRequest deletion must never cascade-delete
            // them (nothing in this codebase deletes a SigningRequest today - SweepExpiredAsync only
            // marks it Expired - but Restrict makes that a hard guarantee rather than an accident of
            // current code). Restrict (NO ACTION) also sidesteps SQL Server's restriction on cascading
            // referential actions into/out of a system-versioned temporal table, which SigningRequest*
            // become immediately below.
            builder.Entity<SigningRequestStep>()
                .HasOne(s => s.SigningRequest).WithMany(r => r.Steps).HasForeignKey(s => s.SigningRequestId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.Entity<SigningRequestEvent>()
                .HasOne(e => e.SigningRequest).WithMany(r => r.Events).HasForeignKey(e => e.SigningRequestId)
                .OnDelete(DeleteBehavior.Restrict);

            // NOTE: system-versioned temporal tables (SYSTEM_VERSIONING/IsTemporal) were tried here for
            // the SigningRequest*/audit-trail tables, for the same non-repudiation reasoning as the
            // Restrict FKs above, but removed again: this environment's SQL Server is 2014 (engine
            // major version 12), and temporal tables require 2016+ (major version 13) - there is no
            // compatibility-level setting that unlocks it on 2014, it's a hard engine-version floor.
            // Revisit this if/when the instance is upgraded to SQL Server 2016+; see the worklist doc
            // for the other non-repudiation options that don't require a newer SQL Server.
        	//----------//----------//----------//----------//----------//
			//one to many
			//builder.Entity<GenericFormCode>()
			   //.HasMany(a => a.GenericFormProperties)
			   //.WithOne(b => b.GenericFormCode)
			   //.HasForeignKey(b => b.GenericFormCodeId)
			   //.OnDelete(DeleteBehavior.Cascade); // Optional: Defines cascade delete
        	//----------//----------//----------//
			//one to many
			//builder.Entity<NISoftRequest>()
			   //.HasMany(a => a.NISoftRequestProperties)
			   //.WithOne(b => b.NISoftRequest)
			   //.HasForeignKey(b => b.NISoftRequestId)
			   //.OnDelete(DeleteBehavior.Cascade); // Optional: Defines cascade delete
        	//----------//----------//----------//
			//many to one
		    //builder.Entity<CustomerDevice>()
				//.HasOne(o => o.DeviceNameClass)
				//.WithMany(c => c.CustomerDevices)
				//.HasForeignKey(o => o.DeviceNameClassId)
				//.OnDelete(DeleteBehavior.Restrict); // Optional: Set cascade delete behavior
        	//----------//----------//
        	//----------//----------//
            //one to many
            //builder.Entity<RegMaintContract>()
				//.HasMany(a => a.RegMaintPayments)
				//.WithOne(b => b.RegMaintContract)
				//.HasForeignKey(b => b.RegMaintContractId)
				//.OnDelete(DeleteBehavior.Cascade); // Optional: Defines cascade delete
			//one to many
			//builder.Entity<RegMaintContract>()
			   //.HasMany(a => a.RegMaintRpts)
			   //.WithOne(b => b.RegMaintContract)
			   //.HasForeignKey(b => b.RegMaintContractId)
			   //.OnDelete(DeleteBehavior.Cascade); // Optional: Defines cascade delete
        }
        #endregion initial
		//----------//----------//----------//----------//----------//
		#region BorderCollie 
		public DbSet<ControllerTrace> ControllerTraces { get; set; } = default!;
		public DbSet<URLParam> URLParams { get; set; } = default!;
		public DbSet<NIDictionary> NIDictionaries { get; set; } = default!;
        public DbSet<UserSession> UserSessions { get; set; } = default!;
        public DbSet<WebAuthnCredential> WebAuthnCredentials { get; set; } = default!;
        public DbSet<SigningIntent> SigningIntents { get; set; } = default!;
        public DbSet<Organization> Organizations { get; set; } = default!;
        public DbSet<OrganizationAccount> OrganizationAccounts { get; set; } = default!;
        public DbSet<OrganizationSigner> OrganizationSigners { get; set; } = default!;
        public DbSet<SigningRequest> SigningRequests { get; set; } = default!;
        public DbSet<SigningRequestStep> SigningRequestSteps { get; set; } = default!;
        public DbSet<SigningRequestEvent> SigningRequestEvents { get; set; } = default!;
        public DbSet<UserNotification> UserNotifications { get; set; } = default!;
        
        #endregion borderCollie 
        
		
       
    }
}
