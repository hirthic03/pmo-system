using MediatR;
using PMO.Application.DTOs;

namespace PMO.Application.Commands.Documents;

public class RecordDocumentExtractionCommand : IRequest<RecordExtractionResponse>
{
    public Guid DocumentId { get; set; }
    public List<ExtractedFieldDto> ExtractedFields { get; set; } = new();
    public List<ExtractedRiskDto> ExtractedRisks { get; set; } = new();
    public List<ExtractedIssueDto> ExtractedIssues { get; set; } = new();
    public Dictionary<string, decimal> ExtractedMetrics { get; set; } = new();
}

public class RecordExtractionResponse
{
    public bool Success { get; set; }
    public int FieldsExtracted { get; set; }
    public int RisksIdentified { get; set; }
    public int IssuesIdentified { get; set; }
    public int MetricsRecorded { get; set; }
}