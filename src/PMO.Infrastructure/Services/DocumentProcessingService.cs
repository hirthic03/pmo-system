using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PMO.Application.Interfaces;
using PMO.Domain.Events;

namespace PMO.Infrastructure.Services;

public class DocumentProcessingService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IMessageBus _messageBus;
    private readonly ILogger<DocumentProcessingService> _logger;

    public DocumentProcessingService(
        IServiceProvider serviceProvider,
        IMessageBus messageBus,
        ILogger<DocumentProcessingService> logger)
    {
        _serviceProvider = serviceProvider;
        _messageBus = messageBus;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Document Processing Service started");

        // Subscribe to document uploaded events
        await _messageBus.SubscribeAsync<DocumentUploadedEvent>(
            async (message) => await ProcessDocumentAsync(message, stoppingToken),
            stoppingToken);

        // Keep the service running
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }

    private async Task ProcessDocumentAsync(DocumentUploadedEvent message, CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var documentRepository = scope.ServiceProvider.GetRequiredService<IDocumentRepository>();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            _logger.LogInformation("Processing document {DocumentId} for project {ProjectId}",
                message.DocumentId, message.ProjectId);

            // Update document status to processing
            var document = await documentRepository.GetByIdAsync(message.DocumentId, cancellationToken);
            if (document != null)
            {
                document.StartProcessing();
                await unitOfWork.SaveChangesAsync(cancellationToken);
                
                // Here we would normally call Python worker API
                // For now, we'll just log
                _logger.LogInformation("Document {DocumentId} marked as processing", message.DocumentId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing document {DocumentId}", message.DocumentId);
        }
    }
}