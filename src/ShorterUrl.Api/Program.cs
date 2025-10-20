using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Models;
using ShorterUrl.Api.Application;
using ShorterUrl.Api.Application.Contracts;
using ShorterUrl.Api.Application.Errors;
using ShorterUrl.Api.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "ShorterUrl API",
        Version = "v1",
        Description = "URL shortening service with expiration support."
    });
});
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddSingleton<IShortCodeGenerator, Base62ShortCodeGenerator>();
builder.Services.AddDbContext<ShortUrlDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("ShorterUrl")
        ?? throw new InvalidOperationException("Connection string 'ShorterUrl' was not found.")));
builder.Services.AddScoped<IShortUrlRepository, SqlShortUrlRepository>();
builder.Services.AddScoped<IShortUrlService, ShortUrlService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "ShorterUrl API v1");
        options.RoutePrefix = string.Empty;
    });
}

var api = app.MapGroup("/api/short-urls");
api.WithTags("Short URLs");

// POST /api/short-urls - Create a new short URL
api.MapPost("/", async Task<IResult> (
        CreateShortUrlRequest request,
        IShortUrlService service,
        IClock clock,
        HttpContext httpContext,
        CancellationToken cancellationToken) =>
    {
        var expiresAt = CalculateExpiration(request, clock.Now);

        try
        {
            var shortUrl = await service.CreateAsync(
                new CreateShortUrlModel(request.Url ?? string.Empty, expiresAt, request.CustomCode),
                cancellationToken);

            var response = ToResponse(shortUrl, httpContext.Request, clock);
            return Results.Created($"/api/short-urls/{response.Code}", response);
        }
        catch (ShortUrlValidationException ex)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["request"] = new[] { ex.Message }
            });
        }
        catch (ShortUrlConflictException ex)
        {
            return Results.Conflict(new ProblemDetails
            {
                Title = "Conflict",
                Detail = ex.Message
            });
        }
    })
    .WithName("CreateShortUrl")
    .WithSummary("Create a new short URL")
    .WithDescription("Registers an original URL, optional custom code, and expiration settings to produce a short code.");

// GET /api/short-urls/{code} - Retrieve metadata for a short URL
api.MapGet("/{code}", async Task<IResult> (
        string code,
        [FromQuery] bool includeExpired,
        IShortUrlService service,
        IClock clock,
        HttpContext httpContext,
        CancellationToken cancellationToken) =>
    {
        try
        {
            var shortUrl = await service.GetAsync(code, includeExpired, cancellationToken);
            return Results.Ok(ToResponse(shortUrl, httpContext.Request, clock));
        }
        catch (ShortUrlNotFoundException ex)
        {
            return Results.NotFound(new ProblemDetails
            {
                Title = "Not Found",
                Detail = ex.Message
            });
        }
        catch (ShortUrlExpiredException ex)
        {
            return Results.Problem(new ProblemDetails
            {
                Title = "Expired",
                Detail = ex.Message,
                Status = StatusCodes.Status410Gone,
                Extensions =
                {
                    ["expiresAt"] = ex.ExpiresAt
                }
            });
        }
    })
    .WithName("GetShortUrl")
    .WithSummary("Retrieve short URL metadata")
    .WithDescription("Returns the original URL, creation timestamp, and expiration status for the given short code.");

// DELETE /api/short-urls/{code} - Deactivate a short URL
api.MapDelete("/{code}", async Task<IResult> (
        string code,
        IShortUrlService service,
        CancellationToken cancellationToken) =>
    {
        var removed = await service.DeactivateAsync(code, cancellationToken);
        return removed ? Results.NoContent() : Results.NotFound();
    })
    .WithName("DeactivateShortUrl")
    .WithSummary("Deactivate a short URL")
    .WithDescription("Marks the specified short code as expired immediately. The operation is idempotent.");

// GET /r/{code} - Resolve a short URL and redirect
app.MapGet("/r/{code}", async Task<IResult> (
        string code,
        IShortUrlService service,
        CancellationToken cancellationToken) =>
    {
        try
        {
            var shortUrl = await service.ResolveAsync(code, cancellationToken);
            return Results.Redirect(shortUrl.OriginalUrl, permanent: false);
        }
        catch (ShortUrlNotFoundException)
        {
            return Results.NotFound();
        }
        catch (ShortUrlExpiredException ex)
        {
            return Results.Problem(new ProblemDetails
            {
                Title = "Expired",
                Detail = ex.Message,
                Status = StatusCodes.Status410Gone,
                Extensions =
                {
                    ["expiresAt"] = ex.ExpiresAt
                }
            });
        }
    })
    .WithName("ResolveShortUrl")
    .WithSummary("Resolve a short URL")
    .WithDescription("Redirects clients to the original URL associated with the provided short code.");

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var dbContext = services.GetRequiredService<ShortUrlDbContext>();
    await dbContext.Database.MigrateAsync();

    if (app.Environment.IsDevelopment())
    {
        var shortUrlService = services.GetRequiredService<IShortUrlService>();
        var clock = services.GetRequiredService<IClock>();
        await DatabaseSeeder.SeedAsync(dbContext, shortUrlService, clock, CancellationToken.None);
    }
}

app.Run();

static DateTime CalculateExpiration(CreateShortUrlRequest request, DateTime now)
{
    var expiresAt = now.AddHours(24);

    if (request.TtlHours is { } ttlHours)
    {
        if (ttlHours <= 0)
        {
            throw new ShortUrlValidationException("ttlHours must be greater than zero.");
        }

        expiresAt = now.AddHours(ttlHours);
    }

    if (request.ExpiresAt is { } absolute)
    {
        var normalized = absolute.Kind switch
        {
            DateTimeKind.Local => absolute,
            DateTimeKind.Utc => absolute.ToLocalTime(),
            _ => DateTime.SpecifyKind(absolute, DateTimeKind.Local)
        };

        expiresAt = DateTime.Compare(normalized, expiresAt) < 0 ? normalized : expiresAt;
    }

    return expiresAt;
}

static ShortUrlResponse ToResponse(ShorterUrl.Api.Domain.ShortUrl shortUrl, HttpRequest request, IClock clock)
{
    var baseUrl = $"{request.Scheme}://{request.Host}";
    var shortUrlLink = $"{baseUrl}/r/{shortUrl.Code}";
    return new ShortUrlResponse(
        shortUrl.Code,
        shortUrlLink,
        shortUrl.OriginalUrl,
        shortUrl.CreatedAt,
        shortUrl.ExpiresAt,
        shortUrl.IsExpired(clock.Now));
}
