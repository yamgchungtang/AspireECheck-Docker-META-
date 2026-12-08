using Quartz;
using Quartz.Logging;
using System.IO;
//using NIAdminV1.Identity.FubonModels;
using LogLevel = Quartz.Logging.LogLevel;
using System.Globalization;
using NIAdminV1.Common;


using System;
using System.Net.Http;
using System.Threading.Tasks;
using System.Reflection;
using System.Linq;
using Quartz.Impl;
using Microsoft.DotNet.Scaffolding.Shared.CodeModifier.CodeChange;
using NIAdminV1.Common;
using Microsoft.Extensions.DependencyInjection;


namespace NIAdminV1.Common
{
    //public interface IMyScheduleService
    //{
    //    public void Start();
    //    public void Shutdown();
    //}

    //public class MyScheduleService : IMyScheduleService
    //{
    //    private ISchedulerFactory _schedulerFactory;
    //    private IScheduler _scheduler;

    //    public MyScheduleService(ISchedulerFactory schedulerFactory)
    //    {
    //        _schedulerFactory = schedulerFactory;
    //        _scheduler = _schedulerFactory.GetScheduler().Result;

    //        LogProvider.SetCurrentLogProvider(new ConsoleLogProvider());
    //    }

    //    public async void Start()
    //    {
    //        await _scheduler.Start();
    //    }

    //    public async void Shutdown()
    //    {
    //        await _scheduler.Shutdown();
    //    }

    //    public async void AddJobTrigger<T>(T data) where T : NIController
    //    {
    //        // Job and Trigger setup as per previous example

    //        Type type = typeof(T);
            

    //        IJobDetail job = JobBuilder.Create()
    //            .WithIdentity(/*data.Schedule*/type.Name, "group1")
    //            .UsingJobData(new JobDataMap { { "action", action } })
    //            .Build();

    //        if (data.Schedule != "0" && data.Schedule.Contains(" ")) // cron expression
    //        {
    //            ITrigger trigger = TriggerBuilder.Create()
    //                .WithIdentity(data.Schedule, "group1")
    //                .WithCronSchedule(data.Schedule)
    //                .ForJob(data.Name, "group1")
    //                .Build();

    //            await _scheduler.ScheduleJob(job, trigger);
    //        }
    //        else if (data.Schedule != "0")
    //        {
    //            int seconds;
    //            if (int.TryParse(data.Schedule, out seconds))
    //            {
    //                ITrigger trigger2 = TriggerBuilder.Create()
    //                    .WithIdentity(type.Name, "group1")
    //                    .StartNow()
    //                    .WithSimpleSchedule(x => x
    //                        .WithIntervalInSeconds(seconds)
    //                        .RepeatForever())
    //                    .ForJob(data.Name, "group1")
    //                    .Build();

    //                await _scheduler.ScheduleJob(job, trigger2);
    //            }
    //        }
    //        else if(data.BatchTime != null)
    //        {
    //            var hr = data.BatchTime.Value.Hour;
    //            var mi = data.BatchTime.Value.Minute;
    //            string cron = $"0 {mi} {hr} ? * * *";
    //            ITrigger trigger = TriggerBuilder.Create()
    //                .WithIdentity(type.Name, "group1")
    //                .WithCronSchedule(cron)
    //                .ForJob(data.Name, "group1")
    //                .Build();
    //            await _scheduler.ScheduleJob(job, trigger);
    //        }
    //    }
    //}

    //public class ConsoleLogProvider : ILogProvider
    //{
    //    public Logger GetLogger(string name)
    //    {
    //        return (level, func, exception, parameters) =>
    //        {
    //            if (level >= LogLevel.Info && func != null)
    //            {
    //                Console.WriteLine("[" + DateTime.Now.ToLongTimeString() + "] [" + level + "] " + func(), parameters);
    //            }
    //            return true;
    //        };
    //    }

    //    public IDisposable OpenNestedContext(string message)
    //    {
    //        throw new NotImplementedException();
    //    }

    //    public IDisposable OpenMappedContext(string key, object value, bool destructure = false)
    //    {
    //        throw new NotImplementedException();
    //    }
    //}

    //public class LogOffJob : IJob
    //{
    //    private readonly LoginService _loginService;
    //    //private readonly NICommon.IYTBConfig _config/*_ytbConfig*/;
    //    private readonly /*IConfiguration*/IYTBConfig _config;
    //    public LogOffJob(LoginService loginService, /*NICommon.IYTBConfig*/ IYTBConfig config)
    //    {
    //        _loginService = loginService;
    //        _config = config;
    //    }

    //    public async Task Execute(IJobExecutionContext context)
    //    {
    //        using (var httpClient = new HttpClient())
    //        {
    //            try
    //            {
    //                string actionIdleTimeSecond = _config["ActionIdleTimeSecond"];

    //                var t = await _loginService.LastOKActionInSeconds(int.Parse(actionIdleTimeSecond));
    //                if(t != null)
    //                {
    //                    _loginService.Logout();
    //                }
    //                //var response = await httpClient.PostAsync("https://localhost:5001/api/login/logoff", null);
    //                //if (response.IsSuccessStatusCode)
    //                //{
    //                //    Console.WriteLine($"LogOff action triggered at {DateTime.Now}");
    //                //}
    //                //else
    //                //{
    //                //    Console.WriteLine($"Failed to trigger LogOff action: {response.StatusCode}");
    //                //}
    //            }
    //            catch (Exception ex)
    //            {
    //                Console.WriteLine($"Error triggering LogOff action: {ex.Message}");
    //            }
    //        }
    //    }
    //}


    //Step 1: Define a Custom Attribute
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public class ScheduledAttribute : Attribute
    {
        public string CronExpression { get; }

        public ScheduledAttribute(string cronExpression)
        {
            CronExpression = cronExpression;
        }
    }
    //Step 2: Create a Job to Execute the Method
    //public class ScheduledJob : IJob
    //{
    //    public async Task Execute(IJobExecutionContext context)
    //    {
    //        var jobDataMap = context.MergedJobDataMap;
    //        var typeName = jobDataMap.GetString("TypeName");
    //        var methodName = jobDataMap.GetString("MethodName");

    //        if (!string.IsNullOrEmpty(typeName) && !string.IsNullOrEmpty(methodName))
    //        {
    //            var type = Type.GetType(typeName);
    //            var method = type?.GetMethod(methodName);

    //            if (type != null && method != null)
    //            {
    //                var instance = Activator.CreateInstance(type);
    //                method.Invoke(instance, null);
    //            }
    //        }
    //        await Task.CompletedTask;
    //    }
    //}



    //Modify Step 1: Modify the Job to Use DI
    //public class ScheduledJob : IJob
    //{
    //    private readonly IServiceProvider _serviceProvider;

    //    public ScheduledJob(IServiceProvider serviceProvider)
    //    {
    //        _serviceProvider = serviceProvider;
    //    }

    //    public async Task Execute(IJobExecutionContext context)
    //    {
    //        var jobDataMap = context.MergedJobDataMap;
    //        var typeName = jobDataMap.GetString("TypeName");
    //        var methodName = jobDataMap.GetString("MethodName");

    //        if (!string.IsNullOrEmpty(typeName) && !string.IsNullOrEmpty(methodName))
    //        {
    //            var type = Type.GetType(typeName);
    //            var method = type?.GetMethod(methodName);

    //            if (type != null && method != null)
    //            {
    //                // Resolve the instance from DI
    //                using var scope = _serviceProvider.CreateScope();
    //                var instance = scope.ServiceProvider.GetRequiredService(type);

    //                // Invoke the method
    //                method.Invoke(instance, null);
    //            }
    //        }

    //        await Task.CompletedTask;
    //    }
    //}


    // ScheduledJob.cs - No change needed, keeping as is
    public class ScheduledJob : IJob
    {
        private readonly IServiceProvider _serviceProvider;

        public ScheduledJob(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public async Task Execute(IJobExecutionContext context)
        {
            var jobDataMap = context.MergedJobDataMap;
            var typeName = jobDataMap.GetString("TypeName");
            var methodName = jobDataMap.GetString("MethodName");

            if (!string.IsNullOrEmpty(typeName) && !string.IsNullOrEmpty(methodName))
            {
                var type = Type.GetType(typeName);
                var method = type?.GetMethod(methodName);

                if (type != null && method != null)
                {
                    using var scope = _serviceProvider.CreateScope();
                    var instance = scope.ServiceProvider.GetRequiredService(type);
                    if (method.Invoke(instance, null) is Task task)
                        await task;
                }
            }

            await Task.CompletedTask;
        }
    }


    //Step 3: Scan for Methods with the ScheduledAttribute
    //public static class SchedulerHelper
    //{
    //    public static async Task ScheduleAnnotatedMethods(IScheduler scheduler)
    //    {

    //        var assemblies = AppDomain.CurrentDomain.GetAssemblies();

    //        foreach (var assembly in assemblies)
    //        {
    //            var types = assembly.GetTypes();

    //            foreach (var type in types)
    //            {
    //                var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
    //                    .Where(m => m.GetCustomAttribute<ScheduledAttribute>() != null);

    //                foreach (var method in methods)
    //                {
    //                    var attribute = method.GetCustomAttribute<ScheduledAttribute>();

    //                    var job = JobBuilder.Create<ScheduledJob>()
    //                        .UsingJobData("TypeName", type.FullName)
    //                        .UsingJobData("MethodName", method.Name)
    //                        .WithIdentity($"{type.FullName}.{method.Name}", "ScheduledJobs")
    //                        .Build();

    //                    var trigger = TriggerBuilder.Create()
    //                        .WithCronSchedule(attribute.CronExpression)
    //                        .WithIdentity($"{type.FullName}.{method.Name}.Trigger", "ScheduledJobs")
    //                        .StartNow()
    //                        .Build();

    //                    await scheduler.ScheduleJob(job, trigger);
    //                }
    //            }
    //        }
    //    }
    //}

    // SchedulerHelper.cs - Add optional filtering and logging support
    public static class SchedulerHelper
    {
        public static async Task ScheduleAnnotatedMethods0(IScheduler scheduler, ILogger? logger = null)
        {
            var assemblies = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => !a.IsDynamic && !string.IsNullOrEmpty(a.FullName))
                .ToList();

            foreach (var assembly in assemblies)
            {
                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException ex)
                {
                    // If there are partial types loaded, we can still work with them
                    types = ex.Types.Where(t => t != null).ToArray();
                    logger?.LogWarning(ex, $"Some types in assembly {assembly.FullName} could not be loaded. Skipping problematic types.");
                }
                catch (Exception ex)
                {
                    // Skip this assembly entirely if it can't be inspected
                    logger?.LogWarning(ex, $"Could not load types from assembly {assembly.FullName}. Skipping.");
                    continue;
                }

                foreach (var type in types)
                {
                    if (type == null) continue;

                    var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
                        .Where(m => m.GetCustomAttribute<ScheduledAttribute>() != null);

                    foreach (var method in methods)
                    {
                        var attribute = method.GetCustomAttribute<ScheduledAttribute>();

                        var job = JobBuilder.Create<ScheduledJob>()
                            .UsingJobData("TypeName", type.AssemblyQualifiedName)
                            .UsingJobData("MethodName", method.Name)
                            .WithIdentity($"{type.FullName}.{method.Name}", "ScheduledJobs")
                            .Build();

                        var trigger = TriggerBuilder.Create()
                            .WithCronSchedule(attribute.CronExpression)
                            .WithIdentity($"{type.FullName}.{method.Name}.Trigger", "ScheduledJobs")
                            .StartNow()
                            .Build();

                        await scheduler.ScheduleJob(job, trigger);

                        logger?.LogInformation($"Scheduled job: {type.FullName}.{method.Name} with cron {attribute.CronExpression}");
                    }
                }
            }
        }

        public static async Task ScheduleAnnotatedMethods(IScheduler scheduler, ILogger? logger = null)
        {
            var assemblies = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => !a.IsDynamic && !string.IsNullOrEmpty(a.FullName))
                .ToList();

            foreach (var assembly in assemblies)
            {
                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException ex)
                {
                    types = ex.Types.Where(t => t != null).ToArray()!;
                    logger?.LogWarning(ex, "Some types in assembly {Assembly} could not be loaded. Skipping problematic types.", assembly.FullName);
                }
                catch (Exception ex)
                {
                    logger?.LogWarning(ex, "Could not load types from assembly {Assembly}. Skipping.", assembly.FullName);
                    continue;
                }

                foreach (var type in types)
                {
                    if (type == null) continue;

                    var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
                        .Where(m => m.GetCustomAttribute<ScheduledAttribute>() != null);

                    foreach (var method in methods)
                    {
                        var attribute = method.GetCustomAttribute<ScheduledAttribute>();
                        if (attribute == null) continue;

                        var cron = attribute.CronExpression?.Trim();

                        if (string.IsNullOrWhiteSpace(cron) || !CronExpression.IsValidExpression(cron))
                        {
                            logger?.LogError(
                                "Invalid cron expression '{Cron}' on {Type}.{Method}. Job skipped.",
                                cron, type.FullName, method.Name);
                            continue;
                        }

                        try
                        {
                            var job = JobBuilder.Create<ScheduledJob>()
                                .UsingJobData("TypeName", type.AssemblyQualifiedName)
                                .UsingJobData("MethodName", method.Name)
                                .WithIdentity($"{type.FullName}.{method.Name}", "ScheduledJobs")
                                .Build();

                            var trigger = TriggerBuilder.Create()
                                .WithCronSchedule(cron)
                                .WithIdentity($"{type.FullName}.{method.Name}.Trigger", "ScheduledJobs")
                                .StartNow()
                                .Build();

                            await scheduler.ScheduleJob(job, trigger);

                            logger?.LogInformation(
                                "Scheduled job: {Type}.{Method} with cron {Cron}",
                                type.FullName, method.Name, cron);
                        }
                        catch (Exception ex)
                        {
                            logger?.LogError(
                                ex,
                                "Failed to schedule {Type}.{Method} with cron {Cron}.",
                                type.FullName, method.Name, cron);
                        }
                    }
                }
            }
        }
    }


    // SchedulerInitializationService.cs - The lazy scheduler service
    public class SchedulerInitializationService : IHostedService
    {
        private readonly ISchedulerFactory _schedulerFactory;
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<SchedulerInitializationService> _logger;

        public SchedulerInitializationService(ISchedulerFactory schedulerFactory, IServiceProvider serviceProvider, ILogger<SchedulerInitializationService> logger)
        {
            _schedulerFactory = schedulerFactory;
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            var scheduler = await _schedulerFactory.GetScheduler(cancellationToken);
            await scheduler.Start(cancellationToken);

            // Start scanning and scheduling in the background
            _ = Task.Run(async () =>
            {
                try
                {
                    _logger.LogInformation("Starting background job discovery and scheduling.");
                    await SchedulerHelper.ScheduleAnnotatedMethods(scheduler, _logger);
                    _logger.LogInformation("Job discovery and scheduling completed.");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error while scheduling jobs.");
                }
            }, cancellationToken);
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }


    //Step 4: Apply the Attribute to a Method
    //public class MyService
    //{
    //    [Scheduled("0/30 * * * * ?")] // Every 30 seconds
    //    public void DoWork()
    //    {
    //        Console.WriteLine($"Executing DoWork at {DateTime.Now}");
    //    }
    //}

    //Step 5: Configure Quartz in Program.cs
    /*
    using Microsoft.AspNetCore.Builder;
    using Microsoft.Extensions.DependencyInjection;
    using Quartz;
    using Quartz.Impl;

    var builder = WebApplication.CreateBuilder(args);

        // Add Quartz services
        builder.Services.AddQuartz(q =>
    {
        q.UseMicrosoftDependencyInjectionJobFactory();
    });

    builder.Services.AddQuartzHostedService(q => q.WaitForJobsToComplete = true);

    var app = builder.Build();

    // Schedule jobs based on annotations
    var scheduler = app.Services.GetRequiredService<ISchedulerFactory>().GetScheduler().Result;
    await SchedulerHelper.ScheduleAnnotatedMethods(scheduler);

    app.Run();
    */

}
