using PMO.Application.Interfaces;

namespace PMO.Infrastructure.Services;

public class MockAntivirusService : IAntivirusService
{
    private readonly ILogger<MockAntivirusService> _logger;
    private readonly Random _random = new();

    public MockAntivirusService(ILogger<MockAntivirusService> logger)
    {
        _logger = logger;
    }

    public async Task<ScanResult> ScanAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        // Simulate scanning delay
        await Task.Delay(TimeSpan.FromMilliseconds(_random.Next(100, 500)), cancellationToken);
        
        // For demo purposes, always return clean
        // In production, integrate with real antivirus solution like ClamAV
        
        _logger.LogInformation("Mock virus scan completed - file is clean");
        
        return new ScanResult
        {
            IsClean = true,
            ThreatName = null
        };
    }
}