namespace PMO.Application.DTOs;

public class ExtractedFieldDto
{
    public string FieldName { get; set; } = string.Empty;
    public string FieldType { get; set; } = string.Empty;
    public string? Value { get; set; }
    public decimal Confidence { get; set; }
    public int? PageNumber { get; set; }
    public string? BoundingBox { get; set; }
    public string? SourceText { get; set; }
}

public class ExtractedRiskDto
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string Likelihood { get; set; } = string.Empty;
    public string? Impact { get; set; }
    public string? Owner { get; set; }
}

public class ExtractedIssueDto
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string? Impact { get; set; }
    public string? AssignedTo { get; set; }
}