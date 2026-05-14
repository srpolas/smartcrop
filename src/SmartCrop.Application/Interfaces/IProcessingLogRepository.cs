using SmartCrop.Domain.Entities;

namespace SmartCrop.Application.Interfaces;

public interface IProcessingLogRepository
{
    Task AddAsync(ProcessingLog log);
    Task<IEnumerable<ProcessingLog>> GetByPhotoIdAsync(int photoId);
}
