using System.Threading.RateLimiting;
using ChardPhotoEditor.Api.Middleware;
using ChardPhotoEditor.Core.Abstractions;
using ChardPhotoEditor.Core.BusinessLogic;
using ChardPhotoEditor.Core.Services;
using ChardPhotoEditor.Infrastructure.Imaging;
using ChardPhotoEditor.Infrastructure.Persistence;
using ChardPhotoEditor.Infrastructure.Security;
using ChardPhotoEditor.Infrastructure.Segmentation;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// --- Serilog (SECURITY-03) ---
builder.Host.UseSerilog((context, config) =>
{
    config
        .ReadFrom.Configuration(context.Configuration)
        .Enrich.FromLogContext()
        .WriteTo.Console()
        .WriteTo.File(
            path: context.Configuration["Logging:FilePath"] ?? "C:\\ChardPhotoEditorLogs\\log-.txt",
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: 90); // SECURITY-14: 90-day retention
});

// --- Rate Limiting (SECURITY-11) ---
builder.Services.AddRateLimiter(options =>
{
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 100,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

// --- Services & DI ---
builder.Services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();

// PortraitBlur (BR13): ONNX segmentation model. If the model file is missing, IsAvailable
// returns false and PortraitBlur silently has no effect (BR13.3 fail-safe default) — the
// application remains fully functional without the model file being present.
var modelPath = Path.Combine(AppContext.BaseDirectory, "Models", "selfie_segmentation.onnx");
builder.Services.AddSingleton<ISegmentationModel>(sp =>
    new OnnxSegmentationModel(sp.GetRequiredService<ILogger<OnnxSegmentationModel>>(), modelPath));
builder.Services.AddSingleton<IImageRenderer>(sp =>
    new SkiaSharpRenderer(sp.GetRequiredService<ISegmentationModel>()));

// Connection string from configuration
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is required.");

builder.Services.AddScoped<SqlConnectionFactory>(_ => new SqlConnectionFactory(connectionString));
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ISessionRepository, SessionRepository>();
builder.Services.AddScoped<IPhotoRepository, PhotoRepository>();
builder.Services.AddScoped<IEditHistoryRepository, EditHistoryRepository>();
builder.Services.AddScoped<IPresetRepository, PresetRepository>();

builder.Services.AddScoped<IIdentity, Identity>();
builder.Services.AddScoped<IPhotoLibrary, PhotoLibrary>();
builder.Services.AddScoped<IEditEngine, EditEngine>();

builder.Services.AddScoped<IdentityService>();
builder.Services.AddScoped<PhotoEditingService>();

// --- Memory Cache (built-in preset cache per nfr-design-patterns.md) ---
builder.Services.AddMemoryCache();

// --- Controllers + Swagger ---
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// --- HTTPS Redirection (SECURITY-01) ---
builder.Services.AddHttpsRedirection(options =>
{
    options.HttpsPort = 5001;
});

var app = builder.Build();

// --- Middleware Pipeline (order matters per nfr-design-patterns.md) ---

app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (!app.Environment.IsEnvironment("Testing"))
{
    app.UseHttpsRedirection();
}

// Custom authentication middleware (SECURITY-08: session validation on every request)
app.UseCustomAuthentication();

// Global exception handler (SECURITY-15) — maps business exceptions to appropriate HTTP status codes
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exception = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;

        var (statusCode, message) = exception switch
        {
            ValidationException ve => (StatusCodes.Status400BadRequest, ve.Message),
            NotFoundException ne => (StatusCodes.Status404NotFound, ne.Message),
            AuthorizationException => (StatusCodes.Status403Forbidden, "Access denied."),
            InvalidOperationException ioe => (StatusCodes.Status400BadRequest, ioe.Message),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred.")
        };

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new { error = message });
    });
});

app.MapControllers();

app.Run();

// Required for WebApplicationFactory in integration tests
public partial class Program { }
