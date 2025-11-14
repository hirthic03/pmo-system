using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PMO.Domain.Entities;

namespace PMO.Infrastructure.Persistence.Configurations;

public class ExtractedFieldConfiguration : IEntityTypeConfiguration<ExtractedField>
{
    public void Configure(EntityTypeBuilder<ExtractedField> builder)
    {
        builder.ToTable("ExtractedFields");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.FieldName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(e => e.FieldType)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(e => e.Value)
            .HasMaxLength(2000);

        builder.Property(e => e.NormalizedValue)
            .HasMaxLength(2000);

        builder.Property(e => e.BoundingBox)
            .HasColumnType("jsonb");

        builder.Property(e => e.SourceText)
            .HasMaxLength(4000);

        builder.Property(e => e.OverriddenBy)
            .HasMaxLength(200);

        // Configure ConfidenceScore value object
        builder.OwnsOne(e => e.Confidence, confidence =>
        {
            confidence.Property(c => c.Value)
                .HasColumnName("ConfidenceScore")
                .HasPrecision(5, 4);
        });

        // Indexes
        builder.HasIndex(e => new { e.DocumentId, e.FieldName });
        builder.HasIndex(e => e.IsValidated);

        builder.Ignore(e => e.DomainEvents);
    }
}