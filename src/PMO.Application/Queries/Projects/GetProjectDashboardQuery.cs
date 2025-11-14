using MediatR;

namespace PMO.Application.Queries.Projects;

public class GetProjectDashboardQuery : IRequest<ProjectDashboardDto>
{
    public Guid ProjectId { get; set; }
}

public class ProjectDashboardDto
{
    public Guid ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string ProjectCode { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    
    public ProjectMetricsDto Metrics { get; set; } = new();
    public List<RiskSummaryDto> TopRisks { get; set; } = new();
    public List<IssueSummaryDto> OpenIssues { get; set; } = new();
    public List<DocumentSummaryDto> RecentDocuments { get; set; } = new();
    public List<MetricTrendDto> MetricTrends { get; set; } = new();
}

public class ProjectMetricsDto
{
    public int TotalDocuments { get; set; }
    public int ProcessedDocuments { get; set; }
    public int TotalRisks { get; set; }
    public int HighRisks { get; set; }
    public int TotalIssues { get; set; }
    public int OpenIssues { get; set; }
    public decimal? Budget { get; set; }
    public decimal? BudgetSpent { get; set; }
    public int DaysRemaining { get; set; }
    public decimal CompletionPercentage { get; set; }
}

public class RiskSummaryDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string Likelihood { get; set; } = string.Empty;
    public int RiskScore { get; set; }
    public string? Owner { get; set; }
}

public class IssueSummaryDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? AssignedTo { get; set; }
    public int DaysOpen { get; set; }
}

public class DocumentSummaryDto
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; }
    public int ExtractedFieldsCount { get; set; }
}

public class MetricTrendDto
{
    public string MetricName { get; set; } = string.Empty;
    public List<DataPointDto> DataPoints { get; set; } = new();
}

public class DataPointDto
{
    public DateTime Date { get; set; }
    public decimal Value { get; set; }
}