using PMO.Domain.Common;
using PMO.Domain.ValueObjects;

namespace PMO.Domain.Entities;

public class ExtractedField : BaseEntity
{
    public Guid DocumentId { get; private set; }
    public Document Document { get; private set; } = null!;
    
    public string FieldName { get; private set; }
    public string FieldType { get; private set; }
    public string? Value { get; private set; }
    public string? NormalizedValue { get; private set; }
    public ConfidenceScore Confidence { get; private set; }
    
    public int? PageNumber { get; private set; }
    public string? BoundingBox { get; private set; } // JSON coordinates
    public string? SourceText { get; private set; }
    
    public bool IsValidated { get; private set; }
    public bool IsManuallyOverridden { get; private set; }
    public string? OverriddenBy { get; private set; }
    public DateTime? OverriddenAt { get; private set; }

    private ExtractedField() { } // EF Core

    public ExtractedField(
        Guid documentId,
        string fieldName,
        string fieldType,
        string? value,
        ConfidenceScore confidence,
        int? pageNumber = null,
        string? boundingBox = null,
        string? sourceText = null)
    {
        if (documentId == Guid.Empty)
            throw new ArgumentException("Document ID is required", nameof(documentId));
        
        if (string.IsNullOrWhiteSpace(fieldName))
            throw new ArgumentException("Field name is required", nameof(fieldName));

        DocumentId = documentId;
        FieldName = fieldName;
        FieldType = fieldType;
        Value = value;
        NormalizedValue = NormalizeValue(value, fieldType);
        Confidence = confidence;
        PageNumber = pageNumber;
        BoundingBox = boundingBox;
        SourceText = sourceText;
        IsValidated = false;
        IsManuallyOverridden = false;
    }

    public void Validate()
    {
        IsValidated = true;
        SetUpdated("System");
    }

    public void Override(string newValue, string overriddenBy)
    {
        if (string.IsNullOrWhiteSpace(overriddenBy))
            throw new ArgumentException("Override user is required", nameof(overriddenBy));

        Value = newValue;
        NormalizedValue = NormalizeValue(newValue, FieldType);
        IsManuallyOverridden = true;
        OverriddenBy = overriddenBy;
        OverriddenAt = DateTime.UtcNow;
        IsValidated = true;
        SetUpdated(overriddenBy);
    }

    private string? NormalizeValue(string? value, string fieldType)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        return fieldType.ToLowerInvariant() switch
        {
            "date" => TryParseDate(value),
            "currency" or "money" => TryParseCurrency(value),
            "percentage" => TryParsePercentage(value),
            "email" => value.ToLowerInvariant().Trim(),
            _ => value.Trim()
        };
    }

    private string? TryParseDate(string value)
    {
        if (DateTime.TryParse(value, out var date))
            return date.ToString("yyyy-MM-dd");
        return value;
    }

    private string? TryParseCurrency(string value)
    {
        var cleaned = System.Text.RegularExpressions.Regex.Replace(value, @"[^\d.,]", "");
        if (decimal.TryParse(cleaned, out var amount))
            return amount.ToString("F2");
        return value;
    }

    private string? TryParsePercentage(string value)
    {
        var cleaned = value.Replace("%", "").Trim();
        if (decimal.TryParse(cleaned, out var percentage))
            return percentage.ToString("F2");
        return value;
    }
}