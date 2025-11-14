namespace PMO.Domain.ValueObjects;

public class DocumentHash : ValueObject
{
    public string Value { get; }
    public string Algorithm { get; }

    public DocumentHash(string value, string algorithm = "SHA256")
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Document hash cannot be empty", nameof(value));
        
        Value = value;
        Algorithm = algorithm;
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
        yield return Algorithm;
    }

    public override string ToString() => $"{Algorithm}:{Value}";
}