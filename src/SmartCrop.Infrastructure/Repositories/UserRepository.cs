using Microsoft.EntityFrameworkCore;
using SmartCrop.Application.Interfaces;
using SmartCrop.Domain.Entities;
using SmartCrop.Infrastructure.Data;

namespace SmartCrop.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _db;

    public UserRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<User?> GetByIdAsync(int id)
    {
        return await _db.Users.FindAsync(id);
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        var normalizedEmail = email.ToUpperInvariant();
        return await _db.Users.FirstOrDefaultAsync(u => u.Email.ToUpper() == normalizedEmail);
    }

    public async Task<User> CreateAsync(User user)
    {
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return user;
    }

    public async Task<bool> EmailExistsAsync(string email)
    {
        var normalizedEmail = email.ToUpperInvariant();
        return await _db.Users.AnyAsync(u => u.Email.ToUpper() == normalizedEmail);
    }
}
