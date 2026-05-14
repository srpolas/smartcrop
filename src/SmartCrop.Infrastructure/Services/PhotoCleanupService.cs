using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SmartCrop.Application.Interfaces;
using SmartCrop.Application.Settings;

namespace SmartCrop.Infrastructure.Services;

public class PhotoCleanupService : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<PhotoCleanupService> _logger;
    private readonly TimeSpan _period = TimeSpan.FromHours(1);

    public PhotoCleanupService(IServiceProvider services, ILogger<PhotoCleanupService> logger)
    {
        _services = services;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("PhotoCleanupService started. Checking every {Hours} hour(s).", _period.TotalHours);

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(_period, stoppingToken);
            await CleanupOldPhotosAsync();
        }
    }

    private async Task CleanupOldPhotosAsync()
    {
        try
        {
            using var scope = _services.CreateScope();
            var photoRepo = scope.ServiceProvider.GetRequiredService<IStudentPhotoRepository>();
            var settings = scope.ServiceProvider.GetRequiredService<IOptions<SmartCropSettings>>().Value;

            var threshold = DateTime.UtcNow.AddHours(-24);
            var oldPhotos = await photoRepo.GetOlderThanAsync(threshold);

            int deletedCount = 0;
            foreach (var photo in oldPhotos)
            {
                // Delete physical original file
                var originalPath = Path.Combine(AppContext.BaseDirectory, settings.UploadPath, photo.StoredFileName);
                if (File.Exists(originalPath))
                {
                    File.Delete(originalPath);
                }

                // Delete physical output file
                if (!string.IsNullOrEmpty(photo.OutputFileName))
                {
                    var outputPath = Path.Combine(AppContext.BaseDirectory, settings.OutputPath, photo.OutputFileName);
                    if (File.Exists(outputPath))
                    {
                        File.Delete(outputPath);
                    }
                }

                // Delete DB record
                await photoRepo.DeleteAsync(photo);
                deletedCount++;
            }

            if (deletedCount > 0)
            {
                _logger.LogInformation("PhotoCleanupService successfully deleted {Count} old photos.", deletedCount);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while cleaning up old photos.");
        }
    }
}
