using FCB_BroadCast_Api.Common;
using FCB_BroadCast_Api.Hubs;
using FCB_BroadCast_Api.Models;
using Microsoft.EntityFrameworkCore;
using NLog.Web;

var builder = WebApplication.CreateBuilder(args);
//Nlog
builder.Logging.ClearProviders();
builder.Logging.SetMinimumLevel(Microsoft.Extensions.Logging.LogLevel.Information);
builder.Host.UseNLog();



builder.Services.AddDbContext<FCB_BroadCastContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("FCB_BroadCastContext")));

//builder.Services.AddControllers();
builder.Services.AddControllersWithViews();
//builder.Services.AddSignalR();//SignalR
string RedisUrl = new MySetting().RedisUrl;
//builder.Services.AddSignalR().AddStackExchangeRedis(RedisUrl);
if (RedisUrl != null && RedisUrl.Length > 0)
{
    builder.Services.AddSignalR()
      .AddStackExchangeRedis(RedisUrl, options =>
      {
          options.Configuration.ChannelPrefix = "MyApp";
      });
}


builder.Services.AddEndpointsApiExplorer();
//builder.Services.AddSwaggerGen();

var app = builder.Build();
// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    //app.UseSwagger();
    //app.UseSwaggerUI();
    app.UseDeveloperExceptionPage();
}

app.UseStaticFiles();

app.UseRouting();
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

//app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);
app.MapHub<BroadCastHub>("/broadcast");

app.Run();
