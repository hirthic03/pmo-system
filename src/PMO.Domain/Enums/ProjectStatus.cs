namespace PMO.Domain.Enums;

public enum ProjectStatus
{
    Draft = 0,
    Planning = 1,
    Active = 2,
    OnHold = 3,
    Completed = 4,
    Cancelled = 5
}

public enum DocumentStatus
{
    Queued = 0,
    Processing = 1,
    Processed = 2,
    Failed = 3,
    Rejected = 4
}

public enum DocumentType
{
    Unknown = 0,
    PDF = 1,
    Word = 2,
    Excel = 3,
    PowerPoint = 4,
    Image = 5,
    Text = 6
}

public enum RiskSeverity
{
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4
}

public enum RiskLikelihood
{
    VeryUnlikely = 1,
    Unlikely = 2,
    Possible = 3,
    Likely = 4,
    VeryLikely = 5
}

public enum IssuePriority
{
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4
}

public enum IssueStatus
{
    Open = 1,
    InProgress = 2,
    Resolved = 3,
    Closed = 4,
    Cancelled = 5
}