using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using FeedBackApp.Context;
using FeedBackApp.Interfaces;
using FeedBackApp.Middleware;
using FeedBackApp.Repository;
using FeedBackApp.Services;

// ── Bootstrap logger (available before DI is built) ──
var loggerFactory = LoggerFactory.Create(b => b.AddConsole());
var startupLogger = loggerFactory.CreateLogger("Startup");

WebApplication app;

try
{
var builder = WebApplication.CreateBuilder(args);

// ── DbContext ──
builder.Services.AddDbContext<FeedBackDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ── Dependency Injection ──
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ISurveyService, SurveyService>();
builder.Services.AddScoped<IQuestionService, QuestionService>();
builder.Services.AddScoped<IResponseService, ResponseService>();
builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();
builder.Services.AddScoped<IExportService, ExportService>();
builder.Services.AddScoped<IUserService, UserService>();

// ── JWT Authentication ──
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var jwtKey = jwtSettings["Key"];
if (string.IsNullOrWhiteSpace(jwtKey))
    throw new InvalidOperationException("JwtSettings:Key is missing or empty in configuration.");
var key = Encoding.UTF8.GetBytes(jwtKey);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization();

// ── Controllers ──
builder.Services.AddControllers();

// ── Swagger with JWT ──
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "FeedBack App API",
        Version = "v1",
        Description = "Survey/Feedback Management System API"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT token"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// ── CORS ──
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

app = builder.Build();

// ── Database migration + Admin seed ──────────────────────────────────────────
// Runs on every startup. Safe — only seeds if no Admin exists yet.
// To change the default admin credentials, update appsettings.json:
//   "AdminSeed": { "Username": "...", "Email": "...", "Password": "..." }
// ─────────────────────────────────────────────────────────────────────────────
try
{
    using var scope = app.Services.CreateScope();
    var db       = scope.ServiceProvider.GetRequiredService<FeedBackApp.Context.FeedBackDbContext>();
    var seedLog  = scope.ServiceProvider.GetRequiredService<ILogger<FeedBackApp.Context.FeedBackDbContext>>();

    db.Database.Migrate();

    if (!db.Users.Any(u => u.Role == FeedBackApp.Models.Enums.UserRole.Admin))
    {
        var cfg      = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var username = cfg["AdminSeed:Username"] ?? "admin";
        var email    = cfg["AdminSeed:Email"]    ?? "admin@feedbackapp.com";
        var password = cfg["AdminSeed:Password"] ?? "Admin@123";

        using var hmac = new HMACSHA512();
        db.Users.Add(new FeedBackApp.Models.User
        {
            Username     = username,
            Email        = email,
            PasswordHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password)),
            PasswordSalt = hmac.Key,
            Role         = FeedBackApp.Models.Enums.UserRole.Admin,
            CreatedAt    = DateTime.UtcNow
        });
        db.SaveChanges();
        seedLog.LogInformation("Admin user '{Username}' seeded successfully.", username);
    }
}
catch (Exception ex)
{
    startupLogger.LogWarning(ex, "Database migration/seed step encountered an issue. App will continue.");
}

} // end try
catch (Exception ex)
{
    startupLogger.LogCritical(ex, "Application failed to start.");
    throw;
}

// ── Middleware Pipeline ──
app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowAll");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

try
{
    app.Run();
}
catch (OperationCanceledException)
{
    // Normal shutdown — not an error
    startupLogger.LogInformation("Application shut down gracefully.");
}
catch (Exception ex) when (ex.GetType().FullName == "Microsoft.AspNetCore.Hosting.HostAbortedException")
{
    // Graceful host abort — swallow
    startupLogger.LogInformation("Host aborted gracefully.");
}
