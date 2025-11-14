using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PMO.Domain.Entities;

namespace PMO.Infrastructure.Persistence.Configurations;

public class RiskItemConfiguration : IEntityTypeConfiguration<RiskItem>
{
    public void Configure(EntityTypeBuilder<RiskItem> builder)
    {
        builder.ToTable("RiskItems");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Title)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(r => r.Description)
            .HasMaxLength(4000);

        builder.Property(r => r.Category)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(r => r.Severity)
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(r => r.Likelihood)
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(r => r.Impact)
            .HasMaxLength(2000);

        builder.Property(r => r.MitigationPlan)
            .HasMaxLength(4000);

        builder.Property(r => r.Owner)
            .HasMaxLength(200);

        // Indexes
        builder.HasIndex(r => new { r.ProjectId, r.IsActive });
        builder.HasIndex(r => r.RiskScore);

        builder.Ignore(r => r.DomainEvents);
    }
}