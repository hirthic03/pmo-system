using Microsoft.EntityFrameworkCore;
using PMO.Domain.Common;
using PMO.Domain.Entities;

namespace PMO.Infrastructure.Persistence;

public class PMODbContext : DbContext
{
    public DbSet<Project> Projects { get; set; }
    public DbSet<Document> Documents { get; set; }
    public DbSet<ExtractedField> ExtractedFields { get; set; }
    public DbSet<MetricSnapshot> MetricSnapshots { get; set; }
    public DbSet<RiskItem> RiskItems { get; set; }
    public DbSet<IssueItem> IssueItems { get; set; }
    public DbSet<AuditLog> AuditLogs { get; set; }

    public PMODbContext(DbContextOptions<PMODbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply all configurations from the assembly
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PMODbContext).Assembly);

        // Global query filters
        modelBuilder.Entity<Project>().HasQueryFilter(p => p.CreatedAt != default);
        modelBuilder.Entity<Document>().HasQueryFilter(d => d.CreatedAt != default);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Handle domain events before saving
        var domainEvents = ChangeTracker.Entries<BaseEntity>()
            .Select(x => x.Entity.DomainEvents)
            .SelectMany(x => x)
            .ToList();

        var result = await base.SaveChangesAsync(cancellationToken);

        // Clear domain events after saving
        ChangeTracker.Entries<BaseEntity>()
            .ToList()
            .ForEach(entry => entry.Entity.ClearDomainEvents());

        return result;
    }
}