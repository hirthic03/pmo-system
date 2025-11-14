using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PMO.Domain.Entities;

namespace PMO.Infrastructure.Persistence.Configurations;

public class MetricSnapshotConfiguration : IEntityTypeConfiguration<MetricSnapshot>
{
    public void Configure(EntityTypeBuilder<MetricSnapshot> builder)
    {
        builder.ToTable("MetricSnapshots");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.MetricType)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(m => m.MetricName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(m => m.Value)
            .HasPrecision(18, 4);

        builder.Property(m => m.Target)
            .HasPrecision(18, 4);

        builder.Property(m => m.Variance)
            .HasPrecision(18, 4);

        builder.Property(m => m.Unit)
            .HasMaxLength(50);

        builder.Property(m => m.Status)
            .HasMaxLength(50);

        builder.Property(m => m.Source)
            .HasMaxLength(200);

        // Indexes
        builder.HasIndex(m => new { m.ProjectId, m.SnapshotDate });
        builder.HasIndex(m => new { m.MetricType, m.MetricName });

        builder.Ignore(m => m.DomainEvents);
    }
}