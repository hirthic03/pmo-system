using PMO.Domain.Common;
using PMO.Domain.Enums;

namespace PMO.Domain.Entities;

public class RiskItem : BaseEntity
{
    public Guid ProjectId { get; private set; }
    public Project Project { get; private set; } = null!;
    
    public string Title { get; private set; }
    public string Description { get; private set; }
    public string Category { get; private set; }
    
    public RiskSeverity Severity { get; private set; }
    public RiskLikelihood Likelihood { get; private set; }
    public int RiskScore { get; private set; } // Severity * Likelihood
    
    public string? Impact { get; private set; }
    public string? MitigationPlan { get; private set; }
    public string? Owner { get; private set; }
    
    public DateTime IdentifiedDate { get; private set; }
    public DateTime? TargetResolutionDate { get; private set; }
    public DateTime? ActualResolutionDate { get; private set; }
    
    public bool IsActive { get; private set; }
    public Guid? SourceDocumentId { get; private set; }

    private RiskItem() { } // EF Core

    public RiskItem(
        Guid projectId,
        string title,
        string description,
        string category,
        RiskSeverity severity,
        RiskLikelihood likelihood,
        string? impact = null,
        string? owner = null,
        Guid? sourceDocumentId = null)
    {
        if (projectId == Guid.Empty)
            throw new ArgumentException("Project ID is required", nameof(projectId));
        
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Risk title is required", nameof(title));

        ProjectId = projectId;
        Title = title;
        Description = description;
        Category = category;
        Severity = severity;
        Likelihood = likelihood;
        RiskScore = (int)severity * (int)likelihood;
        Impact = impact;
        Owner = owner;
        IdentifiedDate = DateTime.UtcNow;
        IsActive = true;
        SourceDocumentId = sourceDocumentId;
    }

    public void UpdateAssessment(RiskSeverity severity, RiskLikelihood likelihood, string? impact)
    {
        Severity = severity;
        Likelihood = likelihood;
        RiskScore = (int)severity * (int)likelihood;
        Impact = impact;
        SetUpdated("System");
    }

    public void SetMitigationPlan(string plan, string owner, DateTime targetDate)
    {
        MitigationPlan = plan;
        Owner = owner;
        TargetResolutionDate = targetDate;
        SetUpdated("System");
    }

    public void Resolve()
    {
        IsActive = false;
        ActualResolutionDate = DateTime.UtcNow;
        SetUpdated("System");
    }
}