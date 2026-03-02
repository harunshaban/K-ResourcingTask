using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using System.Threading.Channels;
using Claims.Auditing;
using Claims.Data;
using Claims.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using MongoDB.Driver;
using Testcontainers.MongoDb;
using Testcontainers.MsSql;

var builder = WebApplication.CreateBuilder(args);

// Determine connection strings: use config if provided (Docker), otherwise start Testcontainers
var sqlConnectionString = builder.Configuration.GetConnectionString("SqlServer");
var mongoConnectionString = builder.Configuration.GetConnectionString("MongoDB");

if (string.IsNullOrEmpty(sqlConnectionString) || string.IsNullOrEmpty(mongoConnectionString))
{
    // Testcontainers mode — local development without docker-compose
    var sqlContainer = (RuntimeInformation.IsOSPlatform(OSPlatform.Linux)
            ? new MsSqlBuilder()
                .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
            : new MsSqlBuilder()
        ).Build();

    var mongoContainer = new MongoDbBuilder()
        .WithImage("mongo:latest")
        .Build();

    await sqlContainer.StartAsync();
    await mongoContainer.StartAsync();

    sqlConnectionString = sqlContainer.GetConnectionString();
    mongoConnectionString = mongoContainer.GetConnectionString();
}

// Add services to the container
builder.Services
    .AddControllers()
    .AddJsonOptions(x =>
    {
        x.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// Database contexts
builder.Services.AddDbContext<AuditContext>(options =>
    options.UseSqlServer(sqlConnectionString)
        .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning)));

builder.Services.AddDbContext<ClaimsContext>(options =>
{
    var client = new MongoClient(mongoConnectionString);
    var database = client.GetDatabase(builder.Configuration["MongoDb:DatabaseName"]);
    options.UseMongoDB(database.Client, database.DatabaseNamespace.DatabaseName);
});

// Repositories
builder.Services.AddScoped<IClaimRepository, ClaimRepository>();
builder.Services.AddScoped<ICoverRepository, CoverRepository>();

// Services
builder.Services.AddScoped<IClaimService, ClaimService>();
builder.Services.AddScoped<ICoverService, CoverService>();
builder.Services.AddSingleton<IPremiumCalculator, PremiumCalculator>();

// Async auditing via in-memory channel + background service
builder.Services.AddSingleton(Channel.CreateUnbounded<object>());
builder.Services.AddSingleton<IAuditer, Auditer>();
builder.Services.AddHostedService<AuditBackgroundService>();

// Swagger/OpenAPI with XML comments
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Insurance Claims API",
        Version = "v1",
        Description = "API for managing insurance claims and covers."
    });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
        options.IncludeXmlComments(xmlPath);
});

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// Run pending audit DB migrations
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AuditContext>();
    context.Database.Migrate();
}

app.Run();

public partial class Program { }
