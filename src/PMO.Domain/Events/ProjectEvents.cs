using PMO.Domain.Common;
using PMO.Domain.Enums;

namespace PMO.Domain.Events;

public class ProjectCreatedEvent : DomainEvent
{
    public Guid ProjectId { get; }
    public string ProjectName { get; }
    public string ProjectCode { get; }

    public ProjectCreatedEvent(Guid projectId, string projectName, string projectCode)
    {
        ProjectId = projectId;
        ProjectName = projectName;
        ProjectCode = projectCode;
    }
}

public class ProjectStatusChangedEvent : DomainEvent
{
    public Guid ProjectId { get; }
    public ProjectStatus OldStatus { get; }
    public ProjectStatus NewStatus { get; }

    public ProjectStatusChangedEvent(Guid projectId, ProjectStatus oldStatus, ProjectStatus newStatus)
    {
        ProjectId = projectId;
        OldStatus = oldStatus;
        NewStatus = newStatus;
    }
}

public class MetricsRecalculatedEvent : DomainEvent
{
    public Guid ProjectId { get; }

    public MetricsRecalculatedEvent(Guid projectId)
    {
        ProjectId = projectId;
    }
}

public class RiskAddedEvent : DomainEvent
{
    public Guid ProjectId { get; }
    public Guid RiskId { get; }

    public RiskAddedEvent(Guid projectId, Guid riskId)
    {
        ProjectId = projectId;
        RiskId = riskId;
    }
}

public class IssueAddedEvent : DomainEvent
{
    public Guid ProjectId { get; }
    public Guid IssueId { get; }

    public IssueAddedEvent(Guid projectId, Guid issueId)
    {
        ProjectId = projectId;
        IssueId = issueId;
    }
}