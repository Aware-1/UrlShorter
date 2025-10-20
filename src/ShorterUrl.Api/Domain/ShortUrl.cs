namespace ShorterUrl.Api.Domain;

/// <summary>
/// Represents a shortened URL and its lifecycle metadata using server-local time.
/// </summary>
public sealed record ShortUrl
{
    public required Guid Id { get; init; }
    public required string OriginalUrl { get; init; }
    public required string Code { get; init; }
    public required DateTime CreatedAt { get; init; }
    public DateTime? ExpiresAt { get; init; }

    public bool IsExpired(DateTime currentTime) => ExpiresAt is { } expiresAt && currentTime >= expiresAt;

    public ShortUrl WithExpiration(DateTime? expiresAt) => this with { ExpiresAt = expiresAt };
}
