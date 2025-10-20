using Microsoft.EntityFrameworkCore;

namespace ShorterUrl.Api.Infrastructure.Persistence;

[Index(nameof(Code), IsUnique = true)]
[Index(nameof(OriginalUrl), IsUnique = true)]
public sealed class ShortUrlEntity
{
    public Guid Id { get; set; }
    public string OriginalUrl { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
}
