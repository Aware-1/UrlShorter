using System.Collections.Concurrent;
using ShorterUrl.Api.Application;
using ShorterUrl.Api.Domain;

namespace ShorterUrl.Api.Infrastructure;

public sealed class InMemoryShortUrlRepository : IShortUrlRepository
{
    private readonly ConcurrentDictionary<string, ShortUrl> _byCode = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, string> _codeByOriginalUrl = new(StringComparer.OrdinalIgnoreCase);

    public Task AddAsync(ShortUrl shortUrl, CancellationToken cancellationToken)
    {
        if (!_byCode.TryAdd(shortUrl.Code, shortUrl))
        {
            throw new InvalidOperationException($"The code '{shortUrl.Code}' is already in use.");
        }

        _codeByOriginalUrl[shortUrl.OriginalUrl] = shortUrl.Code;
        return Task.CompletedTask;
    }

    public Task<ShortUrl?> FindByCodeAsync(string code, CancellationToken cancellationToken)
    {
        _byCode.TryGetValue(code, out var shortUrl);
        return Task.FromResult(shortUrl);
    }

    public Task<ShortUrl?> FindByOriginalUrlAsync(string originalUrl, CancellationToken cancellationToken)
    {
        if (_codeByOriginalUrl.TryGetValue(originalUrl, out var code) && _byCode.TryGetValue(code, out var shortUrl))
        {
            return Task.FromResult<ShortUrl?>(shortUrl);
        }

        return Task.FromResult<ShortUrl?>(null);
    }

    public Task UpdateAsync(ShortUrl shortUrl, CancellationToken cancellationToken)
    {
        _byCode.AddOrUpdate(shortUrl.Code, shortUrl, (_, _) => shortUrl);
        _codeByOriginalUrl[shortUrl.OriginalUrl] = shortUrl.Code;
        return Task.CompletedTask;
    }

    public Task<bool> RemoveAsync(string code, CancellationToken cancellationToken)
    {
        if (_byCode.TryRemove(code, out var removed))
        {
            _codeByOriginalUrl.TryRemove(removed.OriginalUrl, out _);
            return Task.FromResult(true);
        }

        return Task.FromResult(false);
    }
}
