using Microsoft.EntityFrameworkCore;
using ShorterUrl.Api.Application;
using ShorterUrl.Api.Domain;

namespace ShorterUrl.Api.Infrastructure.Persistence;

public sealed class SqlShortUrlRepository : IShortUrlRepository
{
    private readonly ShortUrlDbContext _dbContext;

    public SqlShortUrlRepository(ShortUrlDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(ShortUrl shortUrl, CancellationToken cancellationToken)
    {
        var entity = ToEntity(shortUrl);
        await _dbContext.ShortUrls.AddAsync(entity, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<ShortUrl?> FindByCodeAsync(string code, CancellationToken cancellationToken)
    {
        var entity = await _dbContext.ShortUrls
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Code == code, cancellationToken);

        return entity is null ? null : ToDomain(entity);
    }

    public async Task<ShortUrl?> FindByOriginalUrlAsync(string originalUrl, CancellationToken cancellationToken)
    {
        var entity = await _dbContext.ShortUrls
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.OriginalUrl == originalUrl, cancellationToken);

        return entity is null ? null : ToDomain(entity);
    }

    public async Task UpdateAsync(ShortUrl shortUrl, CancellationToken cancellationToken)
    {
        var entity = await _dbContext.ShortUrls
            .FirstOrDefaultAsync(e => e.Code == shortUrl.Code, cancellationToken);

        if (entity is null)
        {
            return;
        }

        entity.OriginalUrl = shortUrl.OriginalUrl;
        entity.ExpiresAt = shortUrl.ExpiresAt;
        entity.CreatedAt = shortUrl.CreatedAt;

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> RemoveAsync(string code, CancellationToken cancellationToken)
    {
        var entity = await _dbContext.ShortUrls
            .FirstOrDefaultAsync(e => e.Code == code, cancellationToken);

        if (entity is null)
        {
            return false;
        }

        _dbContext.ShortUrls.Remove(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static ShortUrl ToDomain(ShortUrlEntity entity) => new()
    {
        Id = entity.Id,
        Code = entity.Code,
        OriginalUrl = entity.OriginalUrl,
        CreatedAt = DateTime.SpecifyKind(entity.CreatedAt, DateTimeKind.Local),
        ExpiresAt = entity.ExpiresAt is null
            ? null
            : DateTime.SpecifyKind(entity.ExpiresAt.Value, DateTimeKind.Local)
    };

    private static ShortUrlEntity ToEntity(ShortUrl shortUrl) => new()
    {
        Id = shortUrl.Id,
        Code = shortUrl.Code,
        OriginalUrl = shortUrl.OriginalUrl,
        CreatedAt = shortUrl.CreatedAt,
        ExpiresAt = shortUrl.ExpiresAt
    };
}
