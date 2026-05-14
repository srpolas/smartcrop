using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SmartCrop.Application.Interfaces;
using SmartCrop.Application.Settings;
using SmartCrop.Infrastructure.Data;
using SmartCrop.Infrastructure.Repositories;
using SmartCrop.Infrastructure.Services;

namespace SmartCrop.Infrastructure;

public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // ── Settings ──────────────────────────────────────────────────────────
        services.Configure<SmartCropSettings>(options =>
            configuration.GetSection(SmartCropSettings.SectionName).Bind(options));

        // ── Database ──────────────────────────────────────────────────────────
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite(configuration.GetConnectionString("DefaultConnection")
                ?? "Data Source=smartcrop.db"));

        // ── Repositories ──────────────────────────────────────────────────────
        services.AddScoped<IStudentPhotoRepository, StudentPhotoRepository>();
        services.AddScoped<IProcessingLogRepository, ProcessingLogRepository>();
        services.AddScoped<IUserRepository, UserRepository>();

        // ── CV & Processing Services ──────────────────────────────────────────
        services.AddScoped<IFaceDetectionService, FaceDetectionService>();
        services.AddScoped<IImageProcessingService, ImageProcessingService>();

        return services;
    }
}
