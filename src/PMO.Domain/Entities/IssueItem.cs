using PMO.Domain.Common;
using PMO.Domain.Enums;

namespace PMO.Domain.Entities;

public class IssueItem : BaseEntity
{
    public Guid ProjectId { get; private set; }
    public Project Project { get; private set; } = null!;
    
    public string Title { get; private set; }
    public string Description { get; private set; }
    public string Category { get; private set; }
    
    public IssuePriority Priority { get; private set; }
    public IssueStatus Status { get; private set; }
    
    public string? Impact { get; private set; }
    public string? Resolution { get; private set; }
    public string? AssignedTo { get; private set; }
    
    public DateTime ReportedDate { get; private set; }
    public DateTime? TargetResolutionDate { get; private set; }
    public DateTime? ActualResolutionDate { get; private set; }
    
    public Guid? SourceDocumentId { get; private set; }

    private IssueItem() { } // EF Core

    public IssueItem(
        Guid projectId,
        string title,
        string description,
        string category,
        IssuePriority priority,
        string? impact = null,
        string? assignedTo = null,
        Guid? sourceDocumentId = null)
    {
        if (projectId == Guid.Empty)
            throw new ArgumentException("Project ID is required", nameof(projectId));
        
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Issue title is required", nameof(title));

        ProjectId = projectId;
        Title = title;
        Description = description;
        Category = category;
        Priority = priority;
        Status = IssueStatus.Open;
        Impact = impact;
        AssignedTo = assignedTo;
        ReportedDate = DateTime.UtcNow;
        SourceDocumentId = sourceDocumentId;
    }

    public void UpdateStatus(IssueStatus newStatus, string? resolution = null)
    {
        Status = newStatus;
        
        if (newStatus == IssueStatus.Resolved || newStatus == IssueStatus.Closed)
        {
            ActualResolutionDate = DateTime.UtcNow;
            Resolution = resolution;
        }
        
        SetUpdated("System");
    }

    public void AssignTo(string assignee, DateTime? targetDate = null)
    {
        AssignedTo = assignee;
        TargetResolutionDate = targetDate;
        
        if (Status == IssueStatus.Open)
            Status = IssueStatus.InProgress;
        
        SetUpdated("System");
    }

    public void UpdatePriority(IssuePriority priority)
    {
        Priority = priority;
        SetUpdated("System");
    }
}