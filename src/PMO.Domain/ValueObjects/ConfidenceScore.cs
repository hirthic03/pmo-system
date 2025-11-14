namespace PMO.Domain.ValueObjects;

public class ConfidenceScore : ValueObject
{
    public decimal Value { get; }

    public ConfidenceScore(decimal value)
    {
        if (value < 0 || value > 1)
            throw new ArgumentException("Confidence score must be between 0 and 1", nameof(value));
        
        Value = Math.Round(value, 4);
    }

    public bool IsHighConfidence => Value >= 0.8m;
    public bool IsMediumConfidence => Value >= 0.5m && Value < 0.8m;
    public bool IsLowConfidence => Value < 0.5m;

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public static implicit operator decimal(ConfidenceScore score) => score.Value;
    public static implicit operator ConfidenceScore(decimal value) => new(value);

    public override string ToString() => $"{Value:P2}";
}