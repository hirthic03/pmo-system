using PMO.Application.Interfaces;
using System.Security.Cryptography;
using System.Text;

namespace PMO.Infrastructure.Services;

public class HashService : IHashService
{
    public async Task<string> ComputeHashAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        using var sha256 = SHA256.Create();
        var hashBytes = await sha256.ComputeHashAsync(stream, cancellationToken);
        return Convert.ToBase64String(hashBytes);
    }

    public string ComputeHash(byte[] data)
    {
        using var sha256 = SHA256.Create();
        var hashBytes = sha256.ComputeHash(data);
        return Convert.ToBase64String(hashBytes);
    }

    public string ComputeHash(string text)
    {
        var data = Encoding.UTF8.GetBytes(text);
        return ComputeHash(data);
    }
}