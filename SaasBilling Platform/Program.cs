using Asp.Versioning;
using FluentValidation.AspNetCore;
using Hangfire;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using SaasBilling_Platform.Common;
using SaasBilling_Platform.Middleware;
using SaasBillingPlatform.Application.Extensions;
using SaasBillingPlatform.Infrastructure.Extensions;
using SaasBillingPlatform.Infrastructure.ExternalServices.Email;
using SaasBillingPlatform.Infrastructure.Features.Auth;
using SaasBillingPlatform.Infrastructure.Persistence;
using Serilog;
using System.Text;

// So even startup errors get logged
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true; // Returns api-supported-versions in response headers
}).AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV";
    options.SubstituteApiVersionInUrl = true;
});

// Replace default logging with Serilog
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

//Health Check
builder.Services.AddHealthChecks()
    .AddSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")!)
    .AddRedis(builder.Configuration["Redis:ConnectionString"]!);

builder.Services.AddControllers();
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddHangfireServer();


// Swagger with JWT support
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "SaaS Billing API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header. Enter: Bearer {token}",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                    { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

// JWT Authentication
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)),
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero // Token expires exactly on time
        };
    });

builder.Services.AddAuthorization();

// Application + Infrastructure layers
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);

var app = builder.Build();

// Serilog request logging — logs every HTTP request automatically
app.UseSerilogRequestLogging(options =>
{
    options.MessageTemplate =
        "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000}ms";
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseMiddleware<ExceptionMiddleware>();
app.UseMiddleware<RateLimitMiddleware>();
app.UseHttpsRedirection();
app.UseAuthentication(); 
app.UseAuthorization();
app.UseMiddleware<SecurityStampMiddleware>(); 
app.UseMiddleware<IdleSessionMiddleware>();
app.MapHealthChecks("/health");



// Hangfire dashboard — admin only in production
app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    DashboardTitle = "SaaS Billing Jobs",
    // In production lock this down to Admin role
    Authorization = new[] { new HangfireAuthFilter() }
});

using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<DataSeeder>();
    await seeder.SeedAsync();
}
// Schedule recurring cleanup job — runs every hour
RecurringJob.AddOrUpdate<UnverifiedUserCleanupJob>("unverified-user-cleanup", job => job.ExecuteAsync(),Cron.Daily); // Every hour
// After seeder block
//RecurringJob.AddOrUpdate<OutboxProcessor>("outbox-processor", job => job.ProcessPendingAsync(), "*/30 * * * * *"); // every 30 seconds
RecurringJob.AddOrUpdate<OutboxProcessor>("outbox-processor",job => job.ProcessPendingAsync(),"*/2 * * * *");
RecurringJob.AddOrUpdate<OutboxCleanupJob>( "outbox-cleanup", job => job.ExecuteAsync(), Cron.Daily); // once per day
RecurringJob.AddOrUpdate<UnverifiedUserCleanupJob>( "unverified-user-cleanup", job => job.ExecuteAsync(), Cron.Hourly);

app.MapControllers();
app.Run();
