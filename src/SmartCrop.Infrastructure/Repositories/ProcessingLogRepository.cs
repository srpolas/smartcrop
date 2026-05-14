using Microsoft.EntityFrameworkCore;
using SmartCrop.Application.Interfaces;
using SmartCrop.Domain.Entities;
using SmartCrop.Infrastructure.Data;

namespace SmartCrop.Infrastructure.Repositories;

public class ProcessingLogRepository : IProcessingLogRepository
{
    private readonly AppDbContext _db;

    public ProcessingLogRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(ProcessingLog log)
    {
        _db.ProcessingLogs.Add(log);
        await _db.SaveChangesAsync();
    }

    public async Task<IEnumerable<ProcessingLog>> GetByPhotoIdAsync(int photoId)
        => await _db.ProcessingLogs
                    .Where(l => l.PhotoId == photoId)
                    .OrderBy(l => l.LoggedAt)
                    .ToListAsync();
}
