using Microsoft.EntityFrameworkCore;
using SmartCrop.Application.Interfaces;
using SmartCrop.Domain.Entities;
using SmartCrop.Infrastructure.Data;

namespace SmartCrop.Infrastructure.Repositories;

public class StudentPhotoRepository : IStudentPhotoRepository
{
    private readonly AppDbContext _db;

    public StudentPhotoRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<StudentPhoto> CreateAsync(StudentPhoto photo)
    {
        _db.StudentPhotos.Add(photo);
        await _db.SaveChangesAsync();
        return photo;
    }

    public async Task<StudentPhoto?> GetByIdAsync(int id)
        => await _db.StudentPhotos
                    .Include(p => p.Logs)
                    .FirstOrDefaultAsync(p => p.Id == id);

    public async Task<IEnumerable<StudentPhoto>> GetAllAsync(int userId, int page = 1, int pageSize = 20)
        => await _db.StudentPhotos
                    .Where(p => p.UserId == userId)
                    .OrderByDescending(p => p.UploadedAt)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

    public async Task UpdateAsync(StudentPhoto photo)
    {
        _db.StudentPhotos.Update(photo);
        await _db.SaveChangesAsync();
    }

    public async Task<int> CountAsync(int userId)
        => await _db.StudentPhotos.CountAsync(p => p.UserId == userId);

    public async Task<IEnumerable<StudentPhoto>> GetOlderThanAsync(DateTime threshold)
        => await _db.StudentPhotos
                    .Where(p => p.UploadedAt < threshold)
                    .ToListAsync();

    public async Task DeleteAsync(StudentPhoto photo)
    {
        _db.StudentPhotos.Remove(photo);
        await _db.SaveChangesAsync();
    }
}
