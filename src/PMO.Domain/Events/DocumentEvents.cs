using PMO.Domain.Common;
using PMO.Domain.Enums;

namespace PMO.Domain.Events;

public class DocumentUploadedEvent : DomainEvent
{
    public Guid DocumentId { get; }
    public Guid ProjectId { get; }
    public string FileName { get; }
    public DocumentType DocumentType { get; }

    public DocumentUploadedEvent(Guid documentId, Guid projectId, string fileName, DocumentType documentType)
    {
        DocumentId = documentId;
        ProjectId = projectId;
        FileName = fileName;
        DocumentType = documentType;
    }
}

public class DocumentProcessedEvent : DomainEvent
{
    public Guid DocumentId { get; }
    public Guid ProjectId { get; }

    public DocumentProcessedEvent(Guid documentId, Guid projectId)
    {
        DocumentId = documentId;
        ProjectId = projectId;
    }
}

public class DocumentProcessingFailedEvent : DomainEvent
{
    public Guid DocumentId { get; }
    public Guid ProjectId { get; }
    public string Error { get; }

    public DocumentProcessingFailedEvent(Guid documentId, Guid projectId, string error)
    {
        DocumentId = documentId;
        ProjectId = projectId;
        Error = error;
    }
}