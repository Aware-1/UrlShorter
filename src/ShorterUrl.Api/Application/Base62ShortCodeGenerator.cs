using System.Security.Cryptography;
using System.Text;

namespace ShorterUrl.Api.Application;

public sealed class Base62ShortCodeGenerator : IShortCodeGenerator, IDisposable
{
    private const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
    private readonly RandomNumberGenerator _rng = RandomNumberGenerator.Create();

    public string GenerateCode(int length)
    {
        if (length <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(length), "Code length must be positive.");
        }

        Span<byte> buffer = stackalloc byte[length];
        _rng.GetBytes(buffer);

        var builder = new StringBuilder(length);
        foreach (var b in buffer)
        {
            builder.Append(Alphabet[b % Alphabet.Length]);
        }

        return builder.ToString();
    }

    public void Dispose() => _rng.Dispose();
}
