using Microsoft.EntityFrameworkCore;
using NERQIA.Infrastructure;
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
builder.Services.AddAuthentication();
builder.Services.AddAuthorization();
builder.Services.AddCors(options =>
{
    options.AddPolicy(frontendCorsPolicy, policy =>
        policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(frontendCorsPolicy);
app.UseAuthentication();
app.UseAuthorization();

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
