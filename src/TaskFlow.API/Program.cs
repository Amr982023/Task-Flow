using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using TaskFlow.API.Filters;
using TaskFlow.API.Middleware;
using TaskFlow.API.Services;
using TaskFlow.Application;
using TaskFlow.Application.Interfaces.Infrastructure;
using TaskFlow.Infrastructure;
using TaskFlow.Infrastructure.BackgroundJobs;
using TaskFlow.Infrastructure.Persistence;
using TaskFlow.Infrastructure.Security;

var builder = WebApplication.CreateBuilder(args);

// ---------- MVC + JSON ----------
builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        // Enums travel as readable strings ("InProgress"), never as numbers.
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddOpenApi();
builder.Services.AddHttpContextAccessor();
builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>();

// ---------- Layers ----------
builder.Services.AddApplication(builder.Configuration);
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<IdempotencyFilter>();

// ---------- Authentication (JWT) ----------
var jwt = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>() ?? new JwtSettings();
if (string.IsNullOrWhiteSpace(jwt.Secret) || jwt.Secret.Length < 32)
    throw new InvalidOperationException("Jwt:Secret is missing or shorter than 32 characters. Set it with user-secrets or the Jwt__Secret environment variable.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false; // keep the claim names we issue: sub, role, name, email
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Secret)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = "name",
            RoleClaimType = "role"
        };
    });

builder.Services.AddAuthorization();

// ---------- CORS (the React app) ----------
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .WithExposedHeaders(IdempotencyFilter.ReplayedHeaderName, "Content-Disposition"));
});

var app = builder.Build();

// ---------- Database: migrate (or create) and seed the first admin ----------
if (app.Configuration.GetValue("Database:InitializeOnStartup", true))
    await DbInitializer.InitializeAsync(app.Services);

// ---------- HTTP pipeline ----------
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();

app.UseHangfireInfrastructure(app.Configuration); // dashboard + recurring jobs (when enabled)

app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

app.Run();

// Needed by WebApplicationFactory<Program> in the integration tests.
public partial class Program;
