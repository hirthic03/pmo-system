using PMO.Domain.Common;

namespace PMO.Domain.Entities;

public class AuditLog : BaseEntity
{
    public string EntityType { get; private set; }
    public Guid EntityId { get; private set; }
    public string Action { get; private set; }
    public string? OldValue { get; private set; }
    public string? NewValue { get; private set; }
    public string? Reason { get; private set; }
    public string PerformedBy { get; private set; }
    public DateTime PerformedAt { get; private set; }
    public string? IpAddress { get; private set; }
    public string? UserAgent { get; private set; }

    private AuditLog() { } // EF Core

    public AuditLog(
        string entityType,
        Guid entityId,
        string action,
        string performedBy,
        string? oldValue = null,
        string? newValue = null,
        string? reason = null,
        string? ipAddress = null,
        string? userAgent = null)
    {
        if (string.IsNullOrWhiteSpace(entityType))
            throw new ArgumentException("Entity type is required", nameof(entityType));
        
        if (entityId == Guid.Empty)
            throw new ArgumentException("Entity ID is required", nameof(entityId));
        
        if (string.IsNullOrWhiteSpace(action))
            throw new ArgumentException("Action is required", nameof(action));
        
        if (string.IsNullOrWhiteSpace(performedBy))
            throw new ArgumentException("Performer is required", nameof(performedBy));

        EntityType = entityType;
        EntityId = entityId;
        Action = action;
        OldValue = oldValue;
        NewValue = newValue;
        Reason = reason;
        PerformedBy = performedBy;
        PerformedAt = DateTime.UtcNow;
        IpAddress = ipAddress;
        UserAgent = userAgent;
    }
}