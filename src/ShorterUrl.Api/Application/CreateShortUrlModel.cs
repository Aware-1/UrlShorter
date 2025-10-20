namespace ShorterUrl.Api.Application;

public sealed record CreateShortUrlModel(
    string OriginalUrl,
    DateTime? ExpiresAt,
    string? CustomCode
);
