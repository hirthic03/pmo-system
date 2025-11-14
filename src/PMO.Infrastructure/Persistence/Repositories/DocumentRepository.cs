using Microsoft.EntityFrameworkCore;
using PMO.Application.Interfaces;
using PMO.Domain.Entities;
using PMO.Domain.Enums;
using PMO.Domain.ValueObjects;

namespace PMO.Infrastructure.Persistence.Repositories;

public class DocumentRepository : BaseRepository<Document>, IDocumentRepository
{
    public DocumentRepository(PMODbContext context) : base(context)
    {
    }

    public async Task<Document?> GetByHashAsync(DocumentHash hash, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .FirstOrDefaultAsync(d => d.Hash.Value == hash.Value && d.Hash.Algorithm == hash.Algorithm, 
                cancellationToken);
    }

    public async Task<Document?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(d => d.Project)
            .Include(d => d.ExtractedFields)
            .Include(d => d.AuditLogs)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
    }

    public async Task<IEnumerable<Document>> GetByProjectIdAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(d => d.ProjectId == projectId)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Document>> GetPendingDocumentsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(d => d.Status == DocumentStatus.Queued || 
                       (d.Status == DocumentStatus.Failed && d.ProcessingAttempts < 3))
            .OrderBy(d => d.CreatedAt)
            .Take(10)
            .ToListAsync(cancellationToken);
    }
}