using Microsoft.EntityFrameworkCore;
using PMO.Application.Interfaces;
using PMO.Domain.Entities;
using PMO.Domain.Enums;

namespace PMO.Infrastructure.Persistence.Repositories;

public class ProjectRepository : BaseRepository<Project>, IProjectRepository
{
    public ProjectRepository(PMODbContext context) : base(context)
    {
    }

    public async Task<Project?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .FirstOrDefaultAsync(p => p.Code == code.ToUpperInvariant(), cancellationToken);
    }

    public async Task<Project?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(p => p.Documents)
                .ThenInclude(d => d.ExtractedFields)
            .Include(p => p.Risks)
            .Include(p => p.Issues)
            .Include(p => p.MetricSnapshots)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<IEnumerable<Project>> GetActiveProjectsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(p => p.Status == ProjectStatus.Active || p.Status == ProjectStatus.Planning)
            .OrderBy(p => p.Name)
            .ToListAsync(cancellationToken);
    }
}