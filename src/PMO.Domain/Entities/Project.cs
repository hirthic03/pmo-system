using PMO.Domain.Common;
using PMO.Domain.Enums;
using PMO.Domain.Events;

namespace PMO.Domain.Entities;

public class Project : AggregateRoot
{
    public string Name { get; private set; }
    public string Description { get; private set; }
    public string Code { get; private set; }
    public ProjectStatus Status { get; private set; }
    public DateTime StartDate { get; private set; }
    public DateTime? EndDate { get; private set; }
    public decimal? Budget { get; private set; }
    public string? Owner { get; private set; }
    public string? Department { get; private set; }
    
    private readonly List<Document> _documents = new();
    public IReadOnlyCollection<Document> Documents => _documents.AsReadOnly();
    
    private readonly List<RiskItem> _risks = new();
    public IReadOnlyCollection<RiskItem> Risks => _risks.AsReadOnly();
    
    private readonly List<IssueItem> _issues = new();
    public IReadOnlyCollection<IssueItem> Issues => _issues.AsReadOnly();
    
    private readonly List<MetricSnapshot> _metricSnapshots = new();
    public IReadOnlyCollection<MetricSnapshot> MetricSnapshots => _metricSnapshots.AsReadOnly();

    private Project() { } // EF Core

    public Project(
        string name,
        string description,
        string code,
        DateTime startDate,
        DateTime? endDate = null,
        decimal? budget = null,
        string? owner = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Project name is required", nameof(name));
        
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Project code is required", nameof(code));
        
        if (endDate.HasValue && endDate < startDate)
            throw new ArgumentException("End date cannot be before start date");

        Name = name;
        Description = description;
        Code = code.ToUpperInvariant();
        Status = ProjectStatus.Planning;
        StartDate = startDate;
        EndDate = endDate;
        Budget = budget;
        Owner = owner;
        
        AddDomainEvent(new ProjectCreatedEvent(Id, Name, Code));
    }

    public void UpdateStatus(ProjectStatus newStatus)
    {
        if (Status == newStatus) return;
        
        var oldStatus = Status;
        Status = newStatus;
        
        AddDomainEvent(new ProjectStatusChangedEvent(Id, oldStatus, newStatus));
    }

    public void AddDocument(Document document)
    {
        if (document == null)
            throw new ArgumentNullException(nameof(document));
        
        _documents.Add(document);
    }

    public void AddRisk(RiskItem risk)
    {
        if (risk == null)
            throw new ArgumentNullException(nameof(risk));
        
        _risks.Add(risk);
        AddDomainEvent(new RiskAddedEvent(Id, risk.Id));
    }

    public void AddIssue(IssueItem issue)
    {
        if (issue == null)
            throw new ArgumentNullException(nameof(issue));
        
        _issues.Add(issue);
        AddDomainEvent(new IssueAddedEvent(Id, issue.Id));
    }

    public void RecordMetricSnapshot(MetricSnapshot snapshot)
    {
        if (snapshot == null)
            throw new ArgumentNullException(nameof(snapshot));
        
        _metricSnapshots.Add(snapshot);
        AddDomainEvent(new MetricsRecalculatedEvent(Id));
    }

    public void UpdateDetails(string name, string description, DateTime? endDate, decimal? budget)
    {
        Name = name;
        Description = description;
        EndDate = endDate;
        Budget = budget;
        SetUpdated("System");
    }
}