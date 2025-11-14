using PMO.Domain.Common;
using PMO.Domain.Enums;
using PMO.Domain.Events;
using PMO.Domain.ValueObjects;

namespace PMO.Domain.Entities;

public class Document : BaseEntity
{
    public Guid ProjectId { get; private set; }
    public Project Project { get; private set; } = null!;
    
    public string FileName { get; private set; }
    public string OriginalName { get; private set; }
    public DocumentType Type { get; private set; }
    public DocumentStatus Status { get; private set; }
    public long SizeInBytes { get; private set; }
    public string ContentType { get; private set; }
    public DocumentHash Hash { get; private set; }
    public string BlobUri { get; private set; }
    
    public DateTime? ProcessedAt { get; private set; }
    public string? ProcessingError { get; private set; }
    public int ProcessingAttempts { get; private set; }
    
    private readonly List<ExtractedField> _extractedFields = new();
    public IReadOnlyCollection<ExtractedField> ExtractedFields => _extractedFields.AsReadOnly();
    
    private readonly List<AuditLog> _auditLogs = new();
    public IReadOnlyCollection<AuditLog> AuditLogs => _auditLogs.AsReadOnly();

    private Document() { } // EF Core

    public Document(
        Guid projectId,
        string fileName,
        string originalName,
        DocumentType type,
        long sizeInBytes,
        string contentType,
        DocumentHash hash,
        string blobUri)
    {
        if (projectId == Guid.Empty)
            throw new ArgumentException("Project ID is required", nameof(projectId));
        
        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentException("File name is required", nameof(fileName));
        
        if (sizeInBytes <= 0)
            throw new ArgumentException("File size must be positive", nameof(sizeInBytes));

        ProjectId = projectId;
        FileName = fileName;
        OriginalName = originalName;
        Type = type;
        Status = DocumentStatus.Queued;
        SizeInBytes = sizeInBytes;
        ContentType = contentType;
        Hash = hash ?? throw new ArgumentNullException(nameof(hash));
        BlobUri = blobUri;
        ProcessingAttempts = 0;
        
        AddDomainEvent(new DocumentUploadedEvent(Id, ProjectId, FileName, Type));
    }

    public void StartProcessing()
    {
        Status = DocumentStatus.Processing;
        ProcessingAttempts++;
        SetUpdated("System");
    }

    public void MarkAsProcessed()
    {
        Status = DocumentStatus.Processed;
        ProcessedAt = DateTime.UtcNow;
        ProcessingError = null;
        SetUpdated("System");
        
        AddDomainEvent(new DocumentProcessedEvent(Id, ProjectId));
    }

    public void MarkAsFailed(string error)
    {
        Status = DocumentStatus.Failed;
        ProcessingError = error;
        SetUpdated("System");
        
        AddDomainEvent(new DocumentProcessingFailedEvent(Id, ProjectId, error));
    }

    public void AddExtractedField(ExtractedField field)
    {
        if (field == null)
            throw new ArgumentNullException(nameof(field));
        
        _extractedFields.Add(field);
    }

    public void AddAuditLog(AuditLog log)
    {
        if (log == null)
            throw new ArgumentNullException(nameof(log));
        
        _auditLogs.Add(log);
    }

    public bool CanRetryProcessing(int maxAttempts = 3)
    {
        return Status == DocumentStatus.Failed && ProcessingAttempts < maxAttempts;
    }
}