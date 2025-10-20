using Microsoft.EntityFrameworkCore;
using ShorterUrl.Api.Application;

namespace ShorterUrl.Api.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(
        ShortUrlDbContext dbContext,
        IShortUrlService shortUrlService,
        IClock clock,
        CancellationToken cancellationToken)
    {
        if (await dbContext.ShortUrls.AnyAsync(cancellationToken))
        {
            return;
        }

        await shortUrlService.CreateAsync(
            new CreateShortUrlModel(
                "https://example.com/docs",
                clock.Now.AddHours(24),
                "sample-code"),
            cancellationToken);
    }
}
