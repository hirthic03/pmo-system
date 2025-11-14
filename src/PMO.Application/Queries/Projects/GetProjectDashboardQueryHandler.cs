using MediatR;
using Microsoft.Extensions.Logging;
using PMO.Application.Interfaces;
using PMO.Domain.Enums;

namespace PMO.Application.Queries.Projects;

public class GetProjectDashboardQueryHandler : IRequestHandler<GetProjectDashboardQuery, ProjectDashboardDto>
{
    private readonly IProjectRepository _projectRepository;
    private readonly ICacheService _cacheService;
    private readonly ILogger<GetProjectDashboardQueryHandler> _logger;

    public GetProjectDashboardQueryHandler(
        IProjectRepository projectRepository,
        ICacheService cacheService,
        ILogger<GetProjectDashboardQueryHandler> logger)
    {
        _projectRepository = projectRepository;
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task<ProjectDashboardDto> Handle(GetProjectDashboardQuery request, CancellationToken cancellationToken)
    {
        var cacheKey = $"dashboard:{request.ProjectId}";
        
        // Try to get from cache
        var cached = await _cacheService.GetAsync<ProjectDashboardDto>(cacheKey, cancellationToken);
        if (cached != null)
        {
            _logger.LogDebug("Returning cached dashboard for project {ProjectId}", request.ProjectId);
            return cached;
        }

        // Get from database
        var project = await _projectRepository.GetByIdWithDetailsAsync(request.ProjectId, cancellationToken);
        if (project == null)
            throw new NotFoundException($"Project {request.ProjectId} not found");

        // Calculate metrics
        var dashboard = new ProjectDashboardDto
        {
            ProjectId = project.Id,
            ProjectName = project.Name,
            ProjectCode = project.Code,
            Status = project.Status.ToString(),
            Metrics = new ProjectMetricsDto
            {
                TotalDocuments = project.Documents.Count,
                ProcessedDocuments = project.Documents.Count(d => d.Status == DocumentStatus.Processed),
                TotalRisks = project.Risks.Count,
                HighRisks = project.Risks.Count(r => r.Severity >= RiskSeverity.High),
                TotalIssues = project.Issues.Count,
                OpenIssues = project.Issues.Count(i => i.Status == IssueStatus.Open),
                Budget = project.Budget,
                DaysRemaining = project.EndDate.HasValue 
                    ? Math.Max(0, (project.EndDate.Value - DateTime.UtcNow).Days) 
                    : 0,
                CompletionPercentage = CalculateCompletionPercentage(project)
            },
            TopRisks = project.Risks
                .Where(r => r.IsActive)
                .OrderByDescending(r => r.RiskScore)
                .Take(5)
                .Select(r => new RiskSummaryDto
                {
                    Id = r.Id,
                    Title = r.Title,
                    Severity = r.Severity.ToString(),
                    Likelihood = r.Likelihood.ToString(),
                    RiskScore = r.RiskScore,
                    Owner = r.Owner
                })
                .ToList(),
            OpenIssues = project.Issues
                .Where(i => i.Status == IssueStatus.Open || i.Status == IssueStatus.InProgress)
                .OrderByDescending(i => i.Priority)
                .Take(10)
                .Select(i => new IssueSummaryDto
                {
                    Id = i.Id,
                    Title = i.Title,
                    Priority = i.Priority.ToString(),
                    Status = i.Status.ToString(),
                    AssignedTo = i.AssignedTo,
                    DaysOpen = (DateTime.UtcNow - i.ReportedDate).Days
                })
                .ToList(),
            RecentDocuments = project.Documents
                .OrderByDescending(d => d.CreatedAt)
                .Take(10)
                .Select(d => new DocumentSummaryDto
                {
                    Id = d.Id,
                    FileName = d.OriginalName,
                    Status = d.Status.ToString(),
                    UploadedAt = d.CreatedAt,
                    ExtractedFieldsCount = d.ExtractedFields.Count
                })
                .ToList(),
            MetricTrends = GetMetricTrends(project)
        };

        // Cache for 5 minutes
        await _cacheService.SetAsync(cacheKey, dashboard, TimeSpan.FromMinutes(5), cancellationToken);

        return dashboard;
    }

    private decimal CalculateCompletionPercentage(Domain.Entities.Project project)
    {
        if (!project.EndDate.HasValue)
            return 0;

        var totalDuration = (project.EndDate.Value - project.StartDate).TotalDays;
        if (totalDuration <= 0)
            return 100;

        var elapsed = (DateTime.UtcNow - project.StartDate).TotalDays;
        return Math.Min(100, Math.Max(0, (decimal)(elapsed / totalDuration * 100)));
    }

    private List<MetricTrendDto> GetMetricTrends(Domain.Entities.Project project)
    {
        var trends = new List<MetricTrendDto>();
        
        var metricGroups = project.MetricSnapshots
            .GroupBy(m => m.MetricName)
            .Take(5);

        foreach (var group in metricGroups)
        {
            trends.Add(new MetricTrendDto
            {
                MetricName = group.Key,
                DataPoints = group
                    .OrderBy(m => m.SnapshotDate)
                    .TakeLast(30)
                    .Select(m => new DataPointDto
                    {
                        Date = m.SnapshotDate,
                        Value = m.Value
                    })
                    .ToList()
            });
        }

        return trends;
    }
}