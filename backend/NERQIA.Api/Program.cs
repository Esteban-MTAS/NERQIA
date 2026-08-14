using System.IdentityModel.Tokens.Jwt;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using NERQIA.Api.Authentication;
using NERQIA.Api.Appointments;
using NERQIA.Api.Administration;
using NERQIA.Api.Clinical;
using NERQIA.Api.Insurance;
using NERQIA.Api.MedicalCatalog;
using NERQIA.Api.Notifications;
using NERQIA.Application.Authentication;
using NERQIA.Infrastructure;
using NERQIA.Infrastructure.Authentication;
using NERQIA.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

const string frontendCorsPolicy = "NerqiaFrontend";
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

if (allowedOrigins.Length == 0)
{
    throw new InvalidOperationException("At least one CORS origin must be configured.");
}

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow);
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();
builder.Services
    .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((options, jwtOptionsAccessor) =>
    {
        var jwtOptions = jwtOptionsAccessor.Value;
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "name",
            RoleClaimType = "role"
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                context.Token = context.Request.Cookies[AuthenticationCookie.Name];
                return Task.CompletedTask;
            },
            OnTokenValidated = async context =>
            {
                var userId = context.Principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
                var sessionId = context.Principal?.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
                var authenticationService = context.HttpContext.RequestServices
                    .GetRequiredService<IAuthenticationService>();

                if (string.IsNullOrWhiteSpace(userId)
                    || string.IsNullOrWhiteSpace(sessionId)
                    || !await authenticationService.IsSessionActiveAsync(
                        userId,
                        sessionId,
                        context.HttpContext.RequestAborted))
                {
                    context.Fail("The authentication session is no longer active.");
                }
            }
        };
    });
builder.Services.AddAuthorization();
var authenticationPermitLimit = builder.Configuration.GetValue<int?>("RateLimiting:AuthenticationPermitLimit") ?? 10;
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("authentication", limiter =>
    {
        limiter.PermitLimit = authenticationPermitLimit;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
    });
});
builder.Services.AddCors(options =>
{
    options.AddPolicy(frontendCorsPolicy, policy =>
        policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(frontendCorsPolicy);
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapAuthenticationEndpoints();
app.MapMedicalCatalogEndpoints();
app.MapAppointmentEndpoints();
app.MapClinicalEndpoints();
app.MapInsuranceEndpoints();
app.MapAdministrationEndpoints();
app.MapNotificationEndpoints();

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }))
    .WithName("GetHealth")
    .WithTags("Technical");

app.MapGet("/api/health/database", async (
        NerqiaDbContext dbContext,
        ILogger<Program> logger,
        CancellationToken cancellationToken) =>
    {
        try
        {
            var connected = await dbContext.Database.CanConnectAsync(cancellationToken);

            return connected
                ? Results.Ok(new { status = "ok", database = "connected" })
                : Results.Problem(
                    title: "Database unavailable",
                    statusCode: StatusCodes.Status503ServiceUnavailable);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Database health check failed.");
            return Results.Problem(
                title: "Database unavailable",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    })
    .WithName("GetDatabaseHealth")
    .WithTags("Technical");

app.Run();

public partial class Program
{
}
