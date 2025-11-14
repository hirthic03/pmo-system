using PMO.Domain.Common;

namespace PMO.Domain.Entities;

public class MetricSnapshot : BaseEntity
{
    public Guid ProjectId { get; private set; }
    public Project Project { get; private set; } = null!;
    
    public DateTime SnapshotDate { get; private set; }
    public string MetricType { get; private set; }
    public string MetricName { get; private set; }
    public decimal Value { get; private set; }
    public string? Unit { get; private set; }
    
    public decimal? Target { get; private set; }
    public decimal? Variance { get; private set; }
    public string? Status { get; private set; } // Green, Amber, Red
    
    public string? Source { get; private set; }
    public Guid? SourceDocumentId { get; private set; }

    private MetricSnapshot() { } // EF Core

    public MetricSnapshot(
        Guid projectId,
        string metricType,
        string metricName,
        decimal value,
        string? unit = null,
        decimal? target = null,
        Guid? sourceDocumentId = null)
    {
        if (projectId == Guid.Empty)
            throw new ArgumentException("Project ID is required", nameof(projectId));
        
        if (string.IsNullOrWhiteSpace(metricType))
            throw new ArgumentException("Metric type is required", nameof(metricType));
        
        if (string.IsNullOrWhiteSpace(metricName))
            throw new ArgumentException("Metric name is required", nameof(metricName));

        ProjectId = projectId;
        SnapshotDate = DateTime.UtcNow;
        MetricType = metricType;
        MetricName = metricName;
        Value = value;
        Unit = unit;
        Target = target;
        SourceDocumentId = sourceDocumentId;
        
        CalculateVarianceAndStatus();
    }

    private void CalculateVarianceAndStatus()
    {
        if (Target.HasValue && Target.Value != 0)
        {
            Variance = ((Value - Target.Value) / Target.Value) * 100;
            
            Status = Math.Abs(Variance.Value) switch
            {
                <= 5 => "Green",
                <= 15 => "Amber",
                _ => "Red"
            };
        }
    }
}