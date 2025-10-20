namespace ShorterUrl.Api.Application.Contracts;

public sealed record ShortUrlResponse(
    string Code,
    string ShortUrl,
    string OriginalUrl,
    DateTime CreatedAt,
    DateTime? ExpiresAt,
    bool IsExpired
);
