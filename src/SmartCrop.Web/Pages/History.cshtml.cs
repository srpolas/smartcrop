using Microsoft.AspNetCore.Mvc.RazorPages;
using SmartCrop.Application.DTOs;
using SmartCrop.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;

namespace SmartCrop.Web.Pages;

[Authorize]
public class HistoryModel : PageModel
{
    private readonly IStudentPhotoRepository _repo;

    public HistoryModel(IStudentPhotoRepository repo)
    {
        _repo = repo;
    }

    public List<PhotoHistoryDto> Photos { get; set; } = new();
    public int TotalCount { get; set; }

    public async Task OnGetAsync()
    {
        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (int.TryParse(userIdClaim, out int userId))
        {
            var rawPhotos = await _repo.GetAllAsync(userId, 1, 50); // Get top 50
            TotalCount = await _repo.CountAsync(userId);

            Photos = rawPhotos.Select(p => new PhotoHistoryDto
            {
                Id = p.Id,
                StudentId = p.StudentId,
                OriginalFileName = p.OriginalFileName,
                OutputFileName = p.OutputFileName,
                StatusLabel = p.DetectionStatus.ToString(),
                EyesDetected = p.EyesDetected,
                UploadedAt = p.UploadedAt,
                ProcessedAt = p.ProcessedAt,
                ThumbnailUrl = p.OutputFileName != null ? $"/api/image/download/{p.Id}" : null,
                DownloadUrl = p.OutputFileName != null ? $"/api/image/download/{p.Id}" : null
            }).ToList();
        }
    }
}
