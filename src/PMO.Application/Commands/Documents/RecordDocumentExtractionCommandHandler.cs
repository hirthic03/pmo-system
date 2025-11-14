using MediatR;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using PMO.Application.Interfaces;
using PMO.Domain.Entities;
using PMO.Domain.Enums;
using PMO.Domain.Events;
using PMO.Domain.ValueObjects;

namespace PMO.Application.Commands.Documents;

public class RecordDocumentExtractionCommandHandler : IRequestHandler<RecordDocumentExtractionCommand, RecordExtractionResponse>
{
    private readonly IDocumentRepository _documentRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IHubContext<ProjectHub> _projectHubContext;
    private readonly IHubContext<DocumentHub> _documentHubContext;
    private readonly IMessageBus _messageBus;
    private readonly ILogger<RecordDocumentExtractionCommandHandler> _logger;

    public RecordDocumentExtractionCommandHandler(
        IDocumentRepository documentRepository,
        IProjectRepository projectRepository,
        IUnitOfWork unitOfWork,
        IHubContext<ProjectHub> projectHubContext,
        IHubContext<DocumentHub> documentHubContext,
        IMessageBus messageBus,
        ILogger<RecordDocumentExtractionCommandHandler> logger)
    {
        _documentRepository = documentRepository;
        _projectRepository = projectRepository;
        _unitOfWork = unitOfWork;
        _projectHubContext = projectHubContext;
        _documentHubContext = documentHubContext;
        _messageBus = messageBus;
        _logger = logger;
    }

    public async Task<RecordExtractionResponse> Handle(
        RecordDocumentExtractionCommand request, 
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Recording extraction results for document {DocumentId}", request.DocumentId);

        var document = await _documentRepository.GetByIdWithDetailsAsync(request.DocumentId, cancellationToken);
        if (document == null)
            throw new NotFoundException($"Document {request.DocumentId} not found");

        var project = await _projectRepository.GetByIdWithDetailsAsync(document.ProjectId, cancellationToken);
        if (project == null)
            throw new NotFoundException($"Project {document.ProjectId} not found");

        // Process extracted fields
        foreach (var fieldDto in request.ExtractedFields)
        {
            var extractedField = new ExtractedField(
                documentId: document.Id,
                fieldName: fieldDto.FieldName,
                fieldType: fieldDto.FieldType,
                value: fieldDto.Value,
                confidence: new ConfidenceScore(fieldDto.Confidence),
                pageNumber: fieldDto.PageNumber,
                boundingBox: fieldDto.BoundingBox,
                sourceText: fieldDto.SourceText);

            document.AddExtractedField(extractedField);
        }

        // Process extracted risks
        foreach (var riskDto in request.ExtractedRisks)
        {
            var risk = new RiskItem(
                projectId: project.Id,
                title: riskDto.Title,
                description: riskDto.Description,
                category: riskDto.Category,
                severity: Enum.Parse<RiskSeverity>(riskDto.Severity),
                likelihood: Enum.Parse<RiskLikelihood>(riskDto.Likelihood),
                impact: riskDto.Impact,
                owner: riskDto.Owner,
                sourceDocumentId: document.Id);

            project.AddRisk(risk);
        }

        // Process extracted issues
        foreach (var issueDto in request.ExtractedIssues)
        {
            var issue = new IssueItem(
                projectId: project.Id,
                title: issueDto.Title,
                description: issueDto.Description,
                category: issueDto.Category,
                priority: Enum.Parse<IssuePriority>(issueDto.Priority),
                impact: issueDto.Impact,
                assignedTo: issueDto.AssignedTo,
                sourceDocumentId: document.Id);

            project.AddIssue(issue);
        }

        // Process extracted metrics
        foreach (var metric in request.ExtractedMetrics)
        {
            var snapshot = new MetricSnapshot(
                projectId: project.Id,
                metricType: "Extracted",
                metricName: metric.Key,
                value: metric.Value,
                sourceDocumentId: document.Id);

            project.RecordMetricSnapshot(snapshot);
        }

        // Mark document as processed
        document.MarkAsProcessed();

        // Add audit log
        var auditLog = new AuditLog(
            entityType: nameof(Document),
            entityId: document.Id,
            action: "ExtractionCompleted",
            performedBy: "System",
            newValue: $"Extracted {request.ExtractedFields.Count} fields, {request.ExtractedRisks.Count} risks, {request.ExtractedIssues.Count} issues");

        document.AddAuditLog(auditLog);

        // Save changes
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Send real-time notifications
        await NotifyClientsAsync(document, project, cancellationToken);

        // Publish domain event
        await _messageBus.PublishAsync(
            new DocumentProcessedEvent(document.Id, project.Id), 
            cancellationToken);

        _logger.LogInformation(
            "Successfully recorded extraction for document {DocumentId}: {Fields} fields, {Risks} risks, {Issues} issues",
            document.Id, request.ExtractedFields.Count, request.ExtractedRisks.Count, request.ExtractedIssues.Count);

        return new RecordExtractionResponse
        {
            Success = true,
            FieldsExtracted = request.ExtractedFields.Count,
            RisksIdentified = request.ExtractedRisks.Count,
            IssuesIdentified = request.ExtractedIssues.Count,
            MetricsRecorded = request.ExtractedMetrics.Count
        };
    }

    private async Task NotifyClientsAsync(Document document, Project project, CancellationToken cancellationToken)
    {
        var documentUpdate = new
        {
            DocumentId = document.Id,
            Status = document.Status.ToString(),
            ProcessedAt = document.ProcessedAt,
            ExtractedFieldsCount = document.ExtractedFields.Count
        };

        var projectUpdate = new
        {
            ProjectId = project.Id,
            RisksCount = project.Risks.Count,
            IssuesCount = project.Issues.Count,
            LastUpdated = DateTime.UtcNow
        };

        // Notify document subscribers
        await _documentHubContext.Clients
            .Group($"document-{document.Id}")
            .SendAsync("DocumentProcessed", documentUpdate, cancellationToken);

        // Notify project subscribers
        await _projectHubContext.Clients
            .Group($"project-{project.Id}")
            .SendAsync("ProjectUpdated", projectUpdate, cancellationToken);

        // Notify project document subscribers
        await _documentHubContext.Clients
            .Group($"project-documents-{project.Id}")
            .SendAsync("DocumentProcessed", documentUpdate, cancellationToken);
    }
}