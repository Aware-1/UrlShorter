using System.ComponentModel.DataAnnotations;

namespace ShorterUrl.Api.Application.Contracts;

public sealed class CreateShortUrlRequest
{
    [Required]
    [MaxLength(2048)]
    public string? Url { get; init; }

    /// <summary>
    /// Optional absolute expiration time based on server-local time.
    /// </summary>
    public DateTime? ExpiresAt { get; init; }

    /// <summary>
    /// Optional lifetime in hours. Defaults to 24 hours if omitted.
    /// </summary>
    public int? TtlHours { get; init; }

    /// <summary>
    /// Optional custom code for the shortened URL.
    /// </summary>
    [RegularExpression("^[A-Za-z0-9_-]{4,32}$")]
    public string? CustomCode { get; init; }
}
