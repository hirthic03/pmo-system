namespace PMO.Domain.Common;

public abstract class AggregateRoot : BaseEntity
{
    private int _versionId;

    protected AggregateRoot()
    {
        _versionId = 0;
    }

    public int GetVersionId() => _versionId;

    public void IncrementVersion()
    {
        _versionId++;
    }
}