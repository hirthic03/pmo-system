using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PMO.Domain.Entities;

namespace PMO.Infrastructure.Persistence.Configurations;

public class IssueItemConfiguration : IEntityTypeConfiguration<IssueItem>
{
    public void Configure(EntityTypeBuilder<IssueItem> builder)
    {
        builder.ToTable("IssueItems");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.Title)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(i => i.Description)
            .HasMaxLength(4000);

        builder.Property(i => i.Category)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(i => i.Priority)
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(i => i.Status)
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(i => i.Impact)
            .HasMaxLength(2000);

        builder.Property(i => i.Resolution)
            .HasMaxLength(4000);

        builder.Property(i => i.AssignedTo)
            .HasMaxLength(200);

        // Indexes
        builder.HasIndex(i => new { i.ProjectId, i.Status });
        builder.HasIndex(i => i.Priority);

        builder.Ignore(i => i.DomainEvents);
    }
}