using ShorterUrl.Api.Domain;

namespace ShorterUrl.Api.Application;

public interface IShortUrlRepository
{
    Task AddAsync(ShortUrl shortUrl, CancellationToken cancellationToken);
    Task<ShortUrl?> FindByCodeAsync(string code, CancellationToken cancellationToken);
    Task<ShortUrl?> FindByOriginalUrlAsync(string originalUrl, CancellationToken cancellationToken);
    Task UpdateAsync(ShortUrl shortUrl, CancellationToken cancellationToken);
    Task<bool> RemoveAsync(string code, CancellationToken cancellationToken);
}
