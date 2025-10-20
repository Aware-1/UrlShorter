namespace ShorterUrl.Api.Application;

public interface IShortCodeGenerator
{
    string GenerateCode(int length);
}
