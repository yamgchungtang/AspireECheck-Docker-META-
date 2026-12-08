using BlazorSelfHostingV1Try.Controllers;
using BlazorSelfHostingV1Try.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BlazorSelfHostingV1Try
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        // This method gets called by the runtime. Use this method to add services to the container.
        // For more information on how to configure your application, visit https://go.microsoft.com/fwlink/?LinkID=398940
        public void ConfigureServices(IServiceCollection services)
        {
            // 1. Add services for Web API controllers
            services.AddControllers();

            // Add your existing Blazor services below...
            //services.AddRazorComponents() // Or AddServerSideBlazor() depending on your version
            //    .AddInteractiveServerComponents();



            services.AddRazorPages();
            services.AddServerSideBlazor();   // ← 舊版 Blazor Server 正確用法
            services.AddTelerikBlazor();
            services.AddScoped<EmployeeService>();
            services.AddScoped<ProjectsService>();

            //services.AddSingleton<PlugInController>();
            services.AddSingleton<MessageItemService>();
            
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();


            //app.UseAntiforgery(); // Required for .NET 8+ Blazor Web Apps

            // 2. Map the Web API controller routes
            //app.MapControllers();

            // Map your existing Blazor hubs/components
            //app.MapRazorComponents<App>()
            //    .AddInteractiveServerRenderMode();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapDefaultControllerRoute();
                endpoints.MapControllers();

                //endpoints.MapRazorComponents<App>()
                //.AddInteractiveServerRenderMode();

                endpoints.MapBlazorHub();              // ← SignalR Hub
                endpoints.MapFallbackToPage("/_Host"); // ← HTML shell
            });
        }
    }
}
