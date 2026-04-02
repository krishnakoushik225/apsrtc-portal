using System.Text;
using APSRTC.Api.Data;
using APSRTC.Api.Security;
using APSRTC.Api.Middleware;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using StackExchange.Redis;
using APSRTC.Api.Models;
using Microsoft.AspNetCore.Mvc;
using APSRTC.Api.Services;
using System.Security.Claims;
using System.Security.Cryptography;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddControllers();
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IDutyService, DutyService>();
builder.Services.AddScoped<ILeaveService, LeaveService>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.Configure<Microsoft.AspNetCore.Mvc.ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = ctx =>
    {
        var errors = ctx.ModelState
            .Where(kvp => kvp.Value?.Errors.Count > 0)
            .SelectMany(kvp => kvp.Value!.Errors.Select(err => new
            {
                Field = ToCamelCase(kvp.Key),
                Message = string.IsNullOrWhiteSpace(err.ErrorMessage) ? "Invalid value" : err.ErrorMessage
            }))
            .GroupBy(x => x.Field)
            .ToDictionary(g => g.Key, g => g.First().Message);

        return new BadRequestObjectResult(errors);
    };
});

// CORS (needed for React when backend is on a different origin)
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
if (!allowedOrigins.Any())
{
    // Local development default: allow React dev server.
    allowedOrigins = new[] { "http://localhost:3000", "https://localhost:3000" };
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("cors", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// Health checks for uptime, DB, and services
var dbHealthConn = builder.Configuration.GetConnectionString("DefaultConnection") ?? builder.Configuration["Database:ConnectionString"];
if (!string.IsNullOrWhiteSpace(dbHealthConn))
{
    builder.Services.AddHealthChecks().AddNpgSql(dbHealthConn, name: "postgres", tags: new[] { "db", "sql" });
}
else
{
    builder.Services.AddHealthChecks();
}


// Redis
var redisConfig = builder.Configuration["Redis:Configuration"] ?? "localhost:6379";
var redisPassword = builder.Configuration["Redis:Password"];
var redisOptions = ConfigurationOptions.Parse(redisConfig, true);
if (!string.IsNullOrWhiteSpace(redisPassword))
{
    redisOptions.Password = redisPassword;
}
builder.Services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisOptions));
builder.Services.AddSingleton<ITokenBlacklistService, RedisTokenBlacklistService>();
builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();
builder.Services.AddSingleton<IOtpService, RedisOtpService>();

// Postgres (reuse your existing DB + table names)
var connectionString = builder.Configuration["Database:ConnectionString"];
if (string.IsNullOrWhiteSpace(connectionString))
{
    var dbUrl = builder.Configuration["DB_URL"];
    var dbUser = builder.Configuration["DB_USERNAME"];
    var dbPassword = builder.Configuration["DB_PASSWORD"];

    if (!string.IsNullOrWhiteSpace(dbUrl))
    {
        var csb = new NpgsqlConnectionStringBuilder(dbUrl);
        if (!string.IsNullOrWhiteSpace(dbUser)) csb.Username = dbUser;
        if (!string.IsNullOrWhiteSpace(dbPassword)) csb.Password = dbPassword;
        connectionString = csb.ConnectionString;
    }
}

if (string.IsNullOrWhiteSpace(connectionString))
{
    // In test/development, fallback to an in-memory database to allow health checks & startup.
    builder.Services.AddDbContext<AppDbContext>(options =>
    {
        options.UseInMemoryDatabase("ApsrtcInMemoryDb");
    });
}
else
{
    builder.Services.AddDbContext<AppDbContext>(options =>
    {
        options.UseNpgsql(connectionString);
    });
}

// JWT Auth
var jwtSecret = ResolveJwtSecret(builder.Configuration, builder.Environment);

// Make sure JwtTokenService receives the identical resolved secret from the same pipeline.
builder.Services.PostConfigure<JwtSettings>(options => options.Secret = jwtSecret);

var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = false;
        options.SaveToken = true;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = key,
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            RoleClaimType = ClaimTypes.Role,
            NameClaimType = ClaimTypes.NameIdentifier
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                // Extract raw token string from Authorization header
                var authHeader = context.Request.Headers.Authorization.ToString();
                var token = authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                    ? authHeader.Substring("Bearer ".Length)
                    : authHeader;

                var blacklist = context.HttpContext.RequestServices.GetRequiredService<ITokenBlacklistService>();
                if (await blacklist.IsTokenBlacklistedAsync(token))
                {
                    context.Fail("Token is blacklisted");
                }
            },
            OnChallenge = async context =>
            {
                // Return JSON instead of empty 401 body
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(new
                {
                    message = "Unauthorized. Please login again."
                });
            },
            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(new
                {
                    message = "Forbidden. You do not have access to this resource."
                });
            },
            OnAuthenticationFailed = async context =>
            {
                context.NoResult();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(new
                {
                    message = "Authentication failed. Invalid or expired token."
                });
            }
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<RateLimitingMiddleware>(5, 60); // Max 5 requests per 60 seconds

app.UseCors("cors");
app.UseAuthentication();
app.UseAuthorization();

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var feature = context.Features;
        var ex = feature.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;

        var status = ex is InvalidOperationException
            ? Microsoft.AspNetCore.Http.StatusCodes.Status400BadRequest
            : Microsoft.AspNetCore.Http.StatusCodes.Status500InternalServerError;

        context.Response.StatusCode = status;
        context.Response.ContentType = "application/json";

        await context.Response.WriteAsJsonAsync(new
        {
            message = ex?.Message ?? "Unexpected error"
        });
    });
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapHealthChecks("/health");
app.MapControllers();

app.Run();

static string ToCamelCase(string s)
{
    if (string.IsNullOrWhiteSpace(s) || s.Length == 1) return s.ToLowerInvariant();
    return char.ToLowerInvariant(s[0]) + s[1..];
}

static string ResolveJwtSecret(IConfiguration configuration, IWebHostEnvironment environment)
{
    // Prefer env var only if it is strong enough for HS256 (>= 32 bytes).
    var envSecret = configuration["JWT_SECRET"];
    if (!string.IsNullOrWhiteSpace(envSecret) && Encoding.UTF8.GetByteCount(envSecret) >= 32)
    {
        return envSecret;
    }

    var configSecret = configuration["Jwt:Secret"];
    if (!string.IsNullOrWhiteSpace(configSecret) && Encoding.UTF8.GetByteCount(configSecret) >= 32)
    {
        return configSecret;
    }

    if (environment.IsDevelopment() || environment.IsEnvironment("Test"))
    {
        // Development/testing fallback: generate a strong random secret so local run/tests work.
        var fallback = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
        Console.WriteLine("WARNING: JWT_SECRET not configured. Using temporary local secret for development/test only.");
        return fallback;
    }

    throw new InvalidOperationException(
        "JWT secret is missing/weak. Provide at least 32-byte secret via JWT_SECRET or Jwt:Secret.");
}
