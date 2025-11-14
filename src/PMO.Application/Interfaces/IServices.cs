namespace PMO.Application.Interfaces;

public interface IStorageService
{
    Task<string> UploadAsync(string containerName, string fileName, Stream stream, string contentType, CancellationToken cancellationToken = default);
    Task<Stream> DownloadAsync(string containerName, string fileName, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(string containerName, string fileName, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(string containerName, string fileName, CancellationToken cancellationToken = default);
}

public interface IMessageBus
{
    Task PublishAsync<T>(T message, CancellationToken cancellationToken = default) where T : class;
    Task SubscribeAsync<T>(Func<T, Task> handler, CancellationToken cancellationToken = default) where T : class;
}

public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);
    Task SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken cancellationToken = default);
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default);
}

public interface IAntivirusService
{
    Task<ScanResult> ScanAsync(Stream stream, CancellationToken cancellationToken = default);
}

public class ScanResult
{
    public bool IsClean { get; set; }
    public string? ThreatName { get; set; }
}

public interface IHashService
{
    Task<string> ComputeHashAsync(Stream stream, CancellationToken cancellationToken = default);
    string ComputeHash(byte[] data);
}