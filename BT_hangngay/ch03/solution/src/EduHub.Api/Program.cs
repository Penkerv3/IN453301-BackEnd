using System.Text.Json;
using System.Text.Json.Serialization;
using EduHub.Api.Data;
using EduHub.Api.Domain;
using EduHub.Api.Middleware;
using EduHub.Api.Services;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;

var builder = WebApplication.CreateBuilder(args);

// Serilog replaces the default logger; code keeps calling ILogger<T>.
// preserveStaticLogger: do not touch the global Log.Logger, so several hosts can live in one process
// (the integration tests start one host per test class, in parallel).
builder.Host.UseSerilog(preserveStaticLogger: true, configureLogger: (ctx, services, lc) =>
{
    lc.MinimumLevel.Information()
      .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
      .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
      .ReadFrom.Services(services)                    // lets tests plug in an in-memory sink
      .Enrich.FromLogContext()                        // picks up CorrelationId pushed by the middleware
      .Enrich.WithMachineName()
      .Enrich.WithProperty("Application", "EduHub.Api")
      .WriteTo.Console(outputTemplate:
          "[{Timestamp:HH:mm:ss} {Level:u3}] {CorrelationId} {Message:lj}{NewLine}{Exception}");

    // Show SQL while developing; never in production logs.
    if (ctx.HostingEnvironment.IsDevelopment())
        lc.MinimumLevel.Override("Microsoft.EntityFrameworkCore.Database.Command", LogEventLevel.Information);

    // One JSON object per line, one file per day. An empty LogFile:Path turns the file sink off
    // (containers write to the console only; Docker collects it).
    var logPath = ctx.Configuration["LogFile:Path"];
    if (!string.IsNullOrWhiteSpace(logPath))
        lc.WriteTo.File(new CompactJsonFormatter(),
            Path.Combine(ctx.HostingEnvironment.ContentRootPath, logPath),
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: ctx.Configuration.GetValue("LogFile:RetainedFiles", 14));
});

// Controllers; enums travel as camelCase strings ("pending") instead of numbers.
builder.Services.AddControllers().AddJsonOptions(o =>
    o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));

// Problem Details (RFC 9457) for 400 validation errors, 500 and empty 404/405 responses.
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddRouting(o => o.LowercaseUrls = true);   // Location: /api/courses/7, not /api/Courses/7

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

// Readiness probe: the API is healthy only when it can reach its database.
builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");

builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddScoped<ICourseRepository, CourseRepository>();
builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<IMemberService, MemberService>();
builder.Services.AddScoped<IRegistrationService, RegistrationService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                 // /openapi/v1.json
    app.MapScalarApiReference();      // /scalar/v1
}

// Convenience for dev and demo (docker compose): create or update the database, then add sample data.
// Both switches are off by default; real production applies migrations as a separate step.
// Skipped while "dotnet ef" runs this file at design time.
if (!EF.IsDesignTime)
{
    var migrate = app.Configuration.GetValue<bool>("Database:AutoMigrate");
    var seed = app.Configuration.GetValue<bool>("Database:Seed");
    if (migrate || seed)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (migrate) await db.Database.MigrateAsync();
        if (seed) await DbSeeder.SeedAsync(db);
    }
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseMiddleware<CorrelationIdMiddleware>();   // must run BEFORE request logging, or the request line has no id
// One summary line per HTTP request. Use the host's own logger instead of the static Log.Logger.
app.UseSerilogRequestLogging(o => o.Logger = app.Services.GetRequiredService<Serilog.ILogger>());
app.MapControllers();
app.MapHealthChecks("/health");
app.Run();

// Lets WebApplicationFactory<Program> in the test project reach this entry point.
public partial class Program;
