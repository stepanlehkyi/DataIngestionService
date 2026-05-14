using DataIngestionService.Data;
using DataIngestionService.Infrastructure;
using DataIngestionService.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddDbContext<AppDbContext>(options =>
{
    var cs = builder.Configuration.GetConnectionString("DefaultConnection")
             ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");
    options.UseSqlServer(cs);
});

builder.Services.AddScoped<IFingerprintService, FingerprintService>();
builder.Services.AddScoped<IBatchIngestionService, BatchIngestionService>();
builder.Services.AddScoped<ISingleTransactionIngestionService, SingleTransactionIngestionService>();
builder.Services.AddScoped<ICustomerTransactionsQuery, CustomerTransactionsQuery>();
builder.Services.AddScoped<IStatsQueryService, StatsQueryService>();

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 120 * 1024 * 1024;
});

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 120 * 1024 * 1024;
});

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Data Ingestion Service",
        Version = "v1",
        Description = "Transaction ingestion (batch CSV + single JSON), deduplication, queries, and aggregates."
    });

    // Swashbuckle cannot infer OpenAPI 3 schema for IFormFile by default; without this, /swagger/v1/swagger.json returns 500.
    options.MapType<IFormFile>(() => new OpenApiSchema { Type = "string", Format = "binary" });

    options.CustomSchemaIds(type => type.FullName?.Replace('+', '.') ?? type.Name);

    var xml = Path.Combine(AppContext.BaseDirectory, "DataIngestionService.xml");
    if (File.Exists(xml))
        options.IncludeXmlComments(xml);
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

await app.RunAsync();

public partial class Program { }
