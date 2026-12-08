using Elfie.Serialization;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NIAdminV1.Common;
using NIAdminV1.Identity.Models;
using NIAdminV1.Models;
using NIAdminV1.Models;
using NIAdminV1.Models;
using NIAdminV1.SignModels;
using StackExchange.Redis;
using System;
using System.Configuration;
using System.Linq;
using System.Reflection.Emit;
using static System.Runtime.InteropServices.JavaScript.JSType;
using NIAdminV1.Identity.MegaModels;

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
        
        #endregion borderCollie 
        #region NIAdminV1
        public DbSet<GenericDecision> GenericDecisions { get; set; } = default!;
		//----------//----------//----------//----------//----------//
		public DbSet<NISoftRequest> NISoftRequests { get; set; } = default!;
		//----------//----------//----------//
		public DbSet<NISoftRequestProperty> NISoftRequestProperties { get; set; } = default!;
		public DbSet<NISoftRequestExLog> NISoftRequestExLogs { get; set; } = default!; //20250121_David
		public DbSet<NISoftRequestApproveLog> NISoftRequestApproveLogs { get; set; } = default!; //20250103_David
        #endregion NIAdminV1
		#region form uploading
		public DbSet<GenericFormCode> GenericFormCodes { get; set; } = default!;
		//----------//----------//----------//
		public DbSet<GenericFormProperty> GenericFormProperties { get; set; } = default!;
		public DbSet<GenericFormApproveLog> GenericFormApproveLogs { get; set; } = default!; //20250103_David
        #endregion form uploading
        #region RegularMaintenance
        public DbSet<DeviceNameClass> DeviceNameClasses { get; set; } = default!;
		//----------//----------//----------//
		//public DbSet<CustomerDevice> CustomerDevices { get; set; } = default!;
		//----------//----------//----------//----------//----------//
		public DbSet<CustomerBank> CustomerBanks { get; set; } = default!; //20241025_David
		public DbSet<Customer> Customers { get; set; } = default!;
		//----------//----------//----------//
		public DbSet<CustomerDevice> CustomerDevices { get; set; } = default!; //20240925_David
		//----------
		//public DbSet<RegMaintContract> RegMaintContracts { get; set; } = default!; //20240925_David
		//----------//----------//----------//----------//----------//
		public DbSet<ContractType> ContractTypes { get; set; } = default!;
		//----------//----------//----------//----------//
		public DbSet<RegMaintContract> RegMaintContracts { get; set; } = default!;
		//----------//----------//----------//
		//public DbSet<Customer> Customers { get; set; } = default!; //20240925_David
		//----------
		//public DbSet<ContractType> ContractTypes { get; set; } = default!; //20240925_David
		//-----
		public DbSet<RegMaintPayment> RegMaintPayments { get; set; } = default!;
		public DbSet<RegMaintRpt> RegMaintRpts { get; set; } = default!;
        public DbSet<NIAdminV1.Identity.MegaModels.Dispatch> Dispatch { get; set; } = default!;
        #endregion RegularMaintenance
    }
}
