namespace ShorterUrl.Api.Application.Errors;

public abstract class ShortUrlException(string message) : Exception(message);

public sealed class ShortUrlValidationException(string message) : ShortUrlException(message);

public sealed class ShortUrlConflictException(string message) : ShortUrlException(message);

public sealed class ShortUrlNotFoundException(string message) : ShortUrlException(message);

public sealed class ShortUrlExpiredException(string message, DateTime? expiresAt)
    : ShortUrlException(message)
{
    public DateTime? ExpiresAt { get; } = expiresAt;
}
