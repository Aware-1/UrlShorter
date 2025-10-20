using System.Text.RegularExpressions;
using ShorterUrl.Api.Application.Errors;
using ShorterUrl.Api.Domain;

namespace ShorterUrl.Api.Application;

public interface IShortUrlService
{
    Task<ShortUrl> CreateAsync(CreateShortUrlModel model, CancellationToken cancellationToken);
    Task<ShortUrl> GetAsync(string code, bool includeExpired, CancellationToken cancellationToken);
    Task<ShortUrl> ResolveAsync(string code, CancellationToken cancellationToken);
    Task<bool> DeactivateAsync(string code, CancellationToken cancellationToken);
}

public sealed class ShortUrlService : IShortUrlService
{
    private const int GeneratedCodeLength = 7;
    private const int MaxGenerationAttempts = 20;
    private readonly IShortUrlRepository _repository;
    private readonly IShortCodeGenerator _codeGenerator;
    private readonly IClock _clock;

    public ShortUrlService(IShortUrlRepository repository, IShortCodeGenerator codeGenerator, IClock clock)
    {
        _repository = repository;
        _codeGenerator = codeGenerator;
        _clock = clock;
    }

    public async Task<ShortUrl> CreateAsync(CreateShortUrlModel model, CancellationToken cancellationToken)
    {
        var normalizedUrl = NormalizeUrl(model.OriginalUrl);
        var now = _clock.Now;
        var expiration = ValidateAndNormalizeExpiration(model.ExpiresAt, now);

        if (!string.IsNullOrWhiteSpace(model.CustomCode))
        {
            return await CreateWithCustomCodeAsync(normalizedUrl, model.CustomCode!, expiration, now, cancellationToken);
        }

        var existing = await _repository.FindByOriginalUrlAsync(normalizedUrl, cancellationToken);
        if (existing is { } current && !current.IsExpired(now))
        {
            if (expiration != current.ExpiresAt)
            {
                var updated = current.WithExpiration(expiration);
                await _repository.UpdateAsync(updated, cancellationToken);
                return updated;
            }

            return current;
        }

        var code = await GenerateUniqueCodeAsync(now, cancellationToken);
        var shortUrl = new ShortUrl
        {
            Id = Guid.NewGuid(),
            Code = code,
            OriginalUrl = normalizedUrl,
            CreatedAt = now,
            ExpiresAt = expiration
        };

        await _repository.AddAsync(shortUrl, cancellationToken);
        return shortUrl;
    }

    public async Task<ShortUrl> GetAsync(string code, bool includeExpired, CancellationToken cancellationToken)
    {
        var now = _clock.Now;
        var shortUrl = await _repository.FindByCodeAsync(code, cancellationToken)
            ?? throw new ShortUrlNotFoundException($"No short URL found for code '{code}'.");

        if (!includeExpired && shortUrl.IsExpired(now))
        {
            throw new ShortUrlExpiredException($"The short URL '{code}' has expired.", shortUrl.ExpiresAt);
        }

        return shortUrl;
    }

    public async Task<ShortUrl> ResolveAsync(string code, CancellationToken cancellationToken)
    {
        var now = _clock.Now;
        var shortUrl = await _repository.FindByCodeAsync(code, cancellationToken)
            ?? throw new ShortUrlNotFoundException($"No short URL found for code '{code}'.");

        if (shortUrl.IsExpired(now))
        {
            throw new ShortUrlExpiredException($"The short URL '{code}' has expired.", shortUrl.ExpiresAt);
        }

        return shortUrl;
    }

    public async Task<bool> DeactivateAsync(string code, CancellationToken cancellationToken)
    {
        var shortUrl = await _repository.FindByCodeAsync(code, cancellationToken);
        if (shortUrl is null)
        {
            return false;
        }

        var now = _clock.Now;
        if (shortUrl.IsExpired(now))
        {
            return true;
        }

        var updated = shortUrl.WithExpiration(now);
        await _repository.UpdateAsync(updated, cancellationToken);
        return true;
    }

    private async Task<ShortUrl> CreateWithCustomCodeAsync(
        string normalizedUrl,
        string customCode,
        DateTime? expiration,
        DateTime now,
        CancellationToken cancellationToken)
    {
        ValidateCustomCode(customCode);

        var existingForCode = await _repository.FindByCodeAsync(customCode, cancellationToken);
        if (existingForCode is { } active && !active.IsExpired(now))
        {
            throw new ShortUrlConflictException($"The code '{customCode}' is already in use.");
        }

        if (existingForCode is { } expired && expired.IsExpired(now))
        {
            await _repository.RemoveAsync(customCode, cancellationToken);
        }

        var shortUrl = new ShortUrl
        {
            Id = Guid.NewGuid(),
            Code = customCode,
            OriginalUrl = normalizedUrl,
            CreatedAt = now,
            ExpiresAt = expiration
        };

        await _repository.AddAsync(shortUrl, cancellationToken);
        return shortUrl;
    }

    private async Task<string> GenerateUniqueCodeAsync(DateTime now, CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < MaxGenerationAttempts; attempt++)
        {
            var candidate = _codeGenerator.GenerateCode(GeneratedCodeLength);
            var existing = await _repository.FindByCodeAsync(candidate, cancellationToken);
            if (existing is null || existing.IsExpired(now))
            {
                if (existing is not null)
                {
                    await _repository.RemoveAsync(candidate, cancellationToken);
                }

                return candidate;
            }
        }

        throw new ShortUrlConflictException("Failed to generate a unique short code. Please try again.");
    }

    private static string NormalizeUrl(string originalUrl)
    {
        if (string.IsNullOrWhiteSpace(originalUrl))
        {
            throw new ShortUrlValidationException("URL cannot be empty.");
        }

        if (!Uri.TryCreate(originalUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ShortUrlValidationException("Only absolute HTTP or HTTPS URLs are supported.");
        }

        return uri.GetComponents(UriComponents.HttpRequestUrl, UriFormat.UriEscaped);
    }

    private static DateTime? ValidateAndNormalizeExpiration(DateTime? expiresAt, DateTime now)
    {
        if (expiresAt is null)
        {
            return null;
        }

        var normalized = expiresAt.Value.Kind switch
        {
            DateTimeKind.Local => expiresAt.Value,
            DateTimeKind.Utc => expiresAt.Value.ToLocalTime(),
            _ => DateTime.SpecifyKind(expiresAt.Value, DateTimeKind.Local)
        };

        if (normalized <= now)
        {
            throw new ShortUrlValidationException("Expiration must be set in the future.");
        }

        return normalized;
    }

    private static void ValidateCustomCode(string customCode)
    {
        if (!Regex.IsMatch(customCode, "^[A-Za-z0-9_-]{4,32}$"))
        {
            throw new ShortUrlValidationException("Custom code must contain 4-32 URL-safe characters (letters, digits, '-' or '_').");
        }
    }
}
