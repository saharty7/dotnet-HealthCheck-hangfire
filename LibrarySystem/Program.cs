using System.Text.Json;
using Hangfire;
using Hangfire.Storage.SQLite;
using LibrarySystem.Data;
using LibrarySystem.Models;
using LibrarySystem.Services;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<LibraryDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("LibraryDb")));

builder.Services.Configure<JobSettings>(builder.Configuration.GetSection("JobSettings"));

builder.Services.AddHangfire(configuration => configuration
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UseSQLiteStorage());

builder.Services.AddHangfireServer();

builder.Services.AddScoped<IJobLogService, JobLogService>();
builder.Services.AddScoped<ILoanService, LoanService>();
builder.Services.AddScoped<INotificationJobs, NotificationJobs>();
builder.Services.AddScoped<IDailyOverdueCheckJob, DailyOverdueCheckJob>();

builder.Services.AddSingleton<FakePricingApiState>();

builder.Services.AddHealthChecks()
    .AddDbContextCheck<LibraryDbContext>("database", tags: new[] { "db" })
    .AddCheck<BookPricingHealthCheck>("book_pricing_api", tags: new[] { "external" });

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
    context.Database.EnsureCreated();

    if (!context.Books.Any())
    {
        context.Books.AddRange(
            new Book { Title = "Clean Code", Author = "Robert C. Martin" },
            new Book { Title = "The Pragmatic Programmer", Author = "Andrew Hunt" },
            new Book { Title = "Domain-Driven Design", Author = "Eric Evans" }
        );
        context.SaveChanges();
    }
}

app.UseSwagger();
app.UseSwaggerUI();

app.UseHangfireDashboard("/hangfire");

app.MapControllers();

app.MapHealthChecks("/health");

app.MapHealthChecks("/health/detailed", new HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";

        var payload = new
        {
            status = report.Status.ToString(),
            totalDurationMs = report.TotalDuration.TotalMilliseconds,
            checks = report.Entries.Select(entry => new
            {
                name = entry.Key,
                status = entry.Value.Status.ToString(),
                description = entry.Value.Description,
                durationMs = entry.Value.Duration.TotalMilliseconds
            })
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
    }
});

var jobSettings = app.Configuration.GetSection("JobSettings").Get<JobSettings>();

TimeZoneInfo dailyCheckTimeZone;
try
{
    dailyCheckTimeZone = TimeZoneInfo.FindSystemTimeZoneById(jobSettings.DailyCheckTimeZoneId);
}
catch (TimeZoneNotFoundException)
{
    dailyCheckTimeZone = TimeZoneInfo.Local;
}

RecurringJob.AddOrUpdate<IDailyOverdueCheckJob>(
    "daily-overdue-check",
    job => job.RunAsync(),
    Cron.Daily(jobSettings.DailyCheckHour, jobSettings.DailyCheckMinute),
    new RecurringJobOptions { TimeZone = dailyCheckTimeZone });

app.Run();

//Data Source=library.db