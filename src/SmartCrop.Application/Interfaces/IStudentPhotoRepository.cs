using SmartCrop.Application.DTOs;
using SmartCrop.Domain.Entities;

namespace SmartCrop.Application.Interfaces;

public interface IStudentPhotoRepository
{
    Task<StudentPhoto> CreateAsync(StudentPhoto photo);
    Task<StudentPhoto?> GetByIdAsync(int id);
    Task<IEnumerable<StudentPhoto>> GetAllAsync(int userId, int page = 1, int pageSize = 20);
    Task UpdateAsync(StudentPhoto photo);
    Task<int> CountAsync(int userId);
    Task<IEnumerable<StudentPhoto>> GetOlderThanAsync(DateTime threshold);
    Task DeleteAsync(StudentPhoto photo);
}
