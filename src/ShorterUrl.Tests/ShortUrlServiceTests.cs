using ShorterUrl.Api.Application;
using ShorterUrl.Api.Application.Errors;
using ShorterUrl.Api.Domain;
using ShorterUrl.Api.Infrastructure;

namespace ShorterUrl.Tests;

public class ShortUrlServiceTests
{
    private static readonly DateTime FixedNow = new(2025, 1, 1, 8, 30, 0, DateTimeKind.Local);

    [Fact]
    public async Task CreateAsync_GeneratesShortUrl_ForNewDestination()
    {
        var clock = new TestClock(FixedNow);
        var generator = new FakeCodeGenerator("abc1234");
        var repository = new InMemoryShortUrlRepository();
        var service = new ShortUrlService(repository, generator, clock);

            var result = await service.CreateAsync(new CreateShortUrlModel("https://example.com", FixedNow.AddHours(24), null), CancellationToken.None);

        Assert.Equal("abc1234", result.Code);
        Assert.Equal("https://example.com/", result.OriginalUrl);
            Assert.Equal(FixedNow, result.CreatedAt);
            Assert.Equal(FixedNow.AddHours(24), result.ExpiresAt);
    }

    [Fact]
    public async Task CreateAsync_ReusesExistingActiveShortUrl()
    {
        var clock = new TestClock(FixedNow);
        var generator = new FakeCodeGenerator("first1");
        var repository = new InMemoryShortUrlRepository();
        var service = new ShortUrlService(repository, generator, clock);

            var first = await service.CreateAsync(new CreateShortUrlModel("https://example.com", FixedNow.AddHours(1), null), CancellationToken.None);
            var second = await service.CreateAsync(new CreateShortUrlModel("https://example.com", FixedNow.AddHours(2), null), CancellationToken.None);

        Assert.Equal(first.Code, second.Code);
            Assert.Equal(FixedNow.AddHours(2), second.ExpiresAt);
    }

    [Fact]
    public async Task CreateAsync_ThrowsWhenCustomCodeAlreadyUsed()
    {
        var clock = new TestClock(FixedNow);
        var repository = new InMemoryShortUrlRepository();
        var service = new ShortUrlService(repository, new FakeCodeGenerator("unused"), clock);

        await service.CreateAsync(new CreateShortUrlModel("https://example.com", FixedNow.AddHours(24), "my-code"), CancellationToken.None);

        await Assert.ThrowsAsync<ShortUrlConflictException>(() =>
            service.CreateAsync(new CreateShortUrlModel("https://example.org", FixedNow.AddHours(24), "my-code"), CancellationToken.None));
    }

    [Fact]
    public Task CreateAsync_ThrowsWhenUrlInvalid()
    {
        var clock = new TestClock(FixedNow);
        var repository = new InMemoryShortUrlRepository();
        var service = new ShortUrlService(repository, new FakeCodeGenerator("unused"), clock);

        return Assert.ThrowsAsync<ShortUrlValidationException>(() =>
            service.CreateAsync(new CreateShortUrlModel("not-a-valid-url", null, null), CancellationToken.None));
    }

    [Fact]
    public async Task ResolveAsync_ThrowsWhenExpired()
    {
        var clock = new TestClock(FixedNow);
        var repository = new InMemoryShortUrlRepository();
        var service = new ShortUrlService(repository, new FakeCodeGenerator("code12"), clock);

            var created = await service.CreateAsync(new CreateShortUrlModel("https://example.com", FixedNow.AddHours(1), null), CancellationToken.None);

        clock.Advance(TimeSpan.FromHours(2));

        await Assert.ThrowsAsync<ShortUrlExpiredException>(() => service.ResolveAsync(created.Code, CancellationToken.None));
    }

    [Fact]
    public async Task DeactivateAsync_SetsExpirationToNow()
    {
        var clock = new TestClock(FixedNow);
        var repository = new InMemoryShortUrlRepository();
        var service = new ShortUrlService(repository, new FakeCodeGenerator("code12"), clock);

            var created = await service.CreateAsync(new CreateShortUrlModel("https://example.com", FixedNow.AddHours(24), null), CancellationToken.None);

        clock.Advance(TimeSpan.FromHours(1));
        var result = await service.DeactivateAsync(created.Code, CancellationToken.None);

        Assert.True(result);
        var updated = await service.GetAsync(created.Code, includeExpired: true, cancellationToken: CancellationToken.None);
            Assert.True(updated.IsExpired(clock.Now));
            Assert.Equal(clock.Now, updated.ExpiresAt);
    }

    private sealed class TestClock : IClock
    {
           public TestClock(DateTime initialNow) => Now = initialNow;

           public DateTime Now { get; private set; }

           public void Advance(TimeSpan delta) => Now = Now.Add(delta);
    }

    private sealed class FakeCodeGenerator : IShortCodeGenerator
    {
        private readonly Queue<string> _codes;

        public FakeCodeGenerator(params string[] codes)
        {
            if (codes.Length == 0)
            {
                _codes = new Queue<string>(new[] { "default" });
            }
            else
            {
                _codes = new Queue<string>(codes);
            }
        }

        public string GenerateCode(int length)
        {
            if (_codes.Count == 0)
            {
                throw new InvalidOperationException("No more codes available in fake generator.");
            }

            return _codes.Dequeue();
        }
    }
}
