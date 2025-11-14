using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PMO.Domain.Entities;

namespace PMO.Infrastructure.Persistence.Configurations;

public class DocumentConfiguration : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> builder)
    {
        builder.ToTable("Documents");

        builder.HasKey(d => d.Id);

        builder.Property(d => d.FileName)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(d => d.OriginalName)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(d => d.Type)
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(d => d.Status)
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.HasIndex(d => d.Status);

        builder.Property(d => d.ContentType)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(d => d.BlobUri)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(d => d.ProcessingError)
            .HasMaxLength(2000);

        // Configure DocumentHash value object
        builder.OwnsOne(d => d.Hash, hash =>
        {
            hash.Property(h => h.Value)
                .HasColumnName("HashValue")
                .IsRequired()
                .HasMaxLength(256);
                
            hash.Property(h => h.Algorithm)
                .HasColumnName("HashAlgorithm")
                .IsRequired()
                .HasMaxLength(50);
                
            hash.HasIndex(h => h.Value);
        });

        // Relationships
        builder.HasMany(d => d.ExtractedFields)
            .WithOne(e => e.Document)
            .HasForeignKey(e => e.DocumentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(d => d.AuditLogs)
            .WithOne()
            .HasForeignKey("DocumentId")
            .OnDelete(DeleteBehavior.Cascade);

        builder.Ignore(d => d.DomainEvents);
    }
}