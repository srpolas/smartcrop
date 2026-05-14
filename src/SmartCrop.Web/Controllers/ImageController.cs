using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using SmartCrop.Application.DTOs;
using SmartCrop.Application.Interfaces;
using SmartCrop.Application.Settings;
using SmartCrop.Domain.Entities;
using Microsoft.Extensions.Options;
using System.IO.Compression;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace SmartCrop.Web.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ImageController : ControllerBase
{
    private readonly IImageProcessingService _processor;
    private readonly IStudentPhotoRepository _photoRepo;
    private readonly SmartCropSettings _settings;
    private readonly ILogger<ImageController> _logger;

    public ImageController(
        IImageProcessingService processor,
        IStudentPhotoRepository photoRepo,
        IOptions<SmartCropSettings> settings,
        ILogger<ImageController> logger)
    {
        _processor = processor;
        _photoRepo = photoRepo;
        _settings = settings.Value;
        _logger = logger;
    }

    // ── POST /api/image/upload ─────────────────────────────────────────────────
    /// <summary>Upload a student photo. Returns photoId and preview URL.</summary>
    [HttpPost("upload")]
    [RequestSizeLimit(10 * 1024 * 1024)]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<UploadResponseDto>> Upload(IFormFile file, [FromForm] string? studentId = null)
    {
        return await UploadSingleInternal(file, studentId);
    }

    // ── POST /api/image/upload-multiple ───────────────────────────────────────
    /// <summary>Upload multiple student photos.</summary>
    [HttpPost("upload-multiple")]
    [RequestSizeLimit(50 * 1024 * 1024)]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<List<UploadResponseDto>>> UploadMultiple([FromForm] List<IFormFile> files, [FromForm] string? studentId = null)
    {
        if (files == null || !files.Any())
            return BadRequest(new { error = "No files uploaded." });

        var results = new List<UploadResponseDto>();
        foreach (var f in files)
        {
            var res = await UploadSingleInternal(f, studentId);
            if (res.Result is OkObjectResult ok && ok.Value is UploadResponseDto dto)
            {
                results.Add(dto);
            }
            else if (res.Value is UploadResponseDto val)
            {
                results.Add(val);
            }
        }
        return Ok(results);
    }

    // Private helper to process a single file upload
    private async Task<ActionResult<UploadResponseDto>> UploadSingleInternal(IFormFile file, string? studentId)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { error = "No file uploaded." });

        var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowed.Contains(ext))
            return BadRequest(new { error = "Unsupported file type. Use JPG, PNG or WEBP." });

        long maxBytes = _settings.MaxFileSizeMB * 1024L * 1024L;
        if (file.Length > maxBytes)
            return BadRequest(new { error = $"File exceeds {_settings.MaxFileSizeMB} MB limit." });

        string uploadDir = Path.Combine(AppContext.BaseDirectory, _settings.UploadPath);
        Directory.CreateDirectory(uploadDir);
        string guid = Guid.NewGuid().ToString("N");
        string storedName = $"{guid}{ext}";
        string uploadPath = Path.Combine(uploadDir, storedName);

        await using (var stream = System.IO.File.Create(uploadPath))
            await file.CopyToAsync(stream);

        int width = 0, height = 0;
        try
        {
            using var img = SixLabors.ImageSharp.Image.Load(uploadPath);
            width = img.Width;
            height = img.Height;
        }
        catch { }

        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out int userId)) return Unauthorized();

        var photo = await _photoRepo.CreateAsync(new StudentPhoto
        {
            UserId = userId,
            StudentId = studentId,
            OriginalFileName = file.FileName,
            StoredFileName = storedName,
            OriginalWidth = width,
            OriginalHeight = height,
            UploadedAt = DateTime.UtcNow
        });

        _logger.LogInformation("Uploaded photo {Id}: {File} ({W}×{H})",
            photo.Id, storedName, width, height);

        return Ok(new UploadResponseDto
        {
            PhotoId = photo.Id,
            OriginalFileName = file.FileName,
            PreviewUrl = $"/api/image/original/{photo.Id}",
            Width = width,
            Height = height
        });
    }

    // ── POST /api/image/process/{photoId} ──────────────────────────────────────
    /// <summary>Run the auto-detect → crop → resize → DPI pipeline.</summary>
    [HttpPost("process/{photoId:int}")]
    public async Task<ActionResult<CropResultDto>> Process(int photoId)
    {
        var photo = await _photoRepo.GetByIdAsync(photoId);
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (photo is null || userIdClaim is null || photo.UserId.ToString() != userIdClaim)
            return NotFound(new { error = "Photo not found." });

        string uploadPath = Path.Combine(
            AppContext.BaseDirectory, _settings.UploadPath, photo.StoredFileName);

        if (!System.IO.File.Exists(uploadPath))
            return NotFound(new { error = "Original file missing on disk." });

        try
        {
            var result = await _processor.ProcessAsync(photoId, uploadPath, photo.StudentId);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Processing failed for photo {Id}", photoId);
            return StatusCode(500, new { error = ex.Message });
        }
    }

    // ── POST /api/image/adjust/{photoId} ───────────────────────────────────────
    /// <summary>Apply a manual crop override supplied by the operator.</summary>
    [HttpPost("adjust/{photoId:int}")]
    public async Task<ActionResult<CropResultDto>> Adjust(
        int photoId, [FromBody] AdjustCropRequest req)
    {
        var photo = await _photoRepo.GetByIdAsync(photoId);
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (photo is null || userIdClaim is null || photo.UserId.ToString() != userIdClaim)
            return NotFound(new { error = "Photo not found." });

        string uploadPath = Path.Combine(
            AppContext.BaseDirectory, _settings.UploadPath, photo.StoredFileName);

        if (!System.IO.File.Exists(uploadPath))
            return NotFound(new { error = "Original file missing on disk." });

        if (req.CropSize < 50)
            return BadRequest(new { error = "CropSize must be at least 50 px." });

        var result = await _processor.AdjustCropAsync(photoId, uploadPath,
            req.CropX, req.CropY, req.CropSize);
        return Ok(result);
    }

    // ── POST /api/image/resize/{photoId} ───────────────────────────────────────
    /// <summary>Resize the image to be under a specific file size (default 300KB).</summary>
    [HttpPost("resize/{photoId:int}")]
    public async Task<ActionResult<CropResultDto>> Resize(int photoId, [FromQuery] long limitBytes = 300 * 1024)
    {
        var photo = await _photoRepo.GetByIdAsync(photoId);
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (photo is null || userIdClaim is null || photo.UserId.ToString() != userIdClaim)
            return NotFound(new { error = "Photo not found." });

        string uploadPath = Path.Combine(
            AppContext.BaseDirectory, _settings.UploadPath, photo.StoredFileName);

        if (!System.IO.File.Exists(uploadPath))
            return NotFound(new { error = "Original file missing on disk." });

        try
        {
            var result = await _processor.ResizeToUnderLimitAsync(photoId, uploadPath, limitBytes);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Resizing failed for photo {Id}", photoId);
            return StatusCode(500, new { error = ex.Message });
        }
    }

    // ── GET /api/image/download/{photoId} ─────────────────────────────────────
    /// <summary>Download the processed 300×300 px JPEG.</summary>
    [HttpGet("download/{photoId:int}")]
    public async Task<IActionResult> Download(int photoId)
    {
        var photo = await _photoRepo.GetByIdAsync(photoId);
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (photo?.OutputFileName is null || userIdClaim is null || photo.UserId.ToString() != userIdClaim)
            return NotFound(new { error = "Processed image not found. Run process first." });

        string outputPath = Path.Combine(
            AppContext.BaseDirectory, _settings.OutputPath, photo.OutputFileName);

        if (!System.IO.File.Exists(outputPath))
            return NotFound(new { error = "Output file not found on disk." });

        var bytes = await System.IO.File.ReadAllBytesAsync(outputPath);
        var fileName = photo.OutputFileName;
        return File(bytes, "image/jpeg", fileName);
    }

    // ── GET /api/image/original/{photoId} ─────────────────────────────────────
    /// <summary>Returns the original uploaded image for preview.</summary>
    [HttpGet("original/{photoId:int}")]
    public async Task<IActionResult> Original(int photoId)
    {
        var photo = await _photoRepo.GetByIdAsync(photoId);
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (photo is null || userIdClaim is null || photo.UserId.ToString() != userIdClaim) return NotFound();

        string uploadPath = Path.Combine(
            AppContext.BaseDirectory, _settings.UploadPath, photo.StoredFileName);

        if (!System.IO.File.Exists(uploadPath)) return NotFound();

        var bytes = await System.IO.File.ReadAllBytesAsync(uploadPath);
        return File(bytes, "image/jpeg");
    }

    // ── GET /api/image/history ─────────────────────────────────────────────────
    /// <summary>Paginated list of all processed photos.</summary>
    [HttpGet("history")]
    public async Task<ActionResult<object>> History(int page = 1, int pageSize = 20)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out int userId)) return Unauthorized();

        var photos = await _photoRepo.GetAllAsync(userId, page, pageSize);
        var total = await _photoRepo.CountAsync(userId);

        var items = photos.Select(p => new PhotoHistoryDto
        {
            Id = p.Id,
            StudentId = p.StudentId,
            OriginalFileName = p.OriginalFileName,
            OutputFileName = p.OutputFileName,
            StatusLabel = p.DetectionStatus.ToString(),
            EyesDetected = p.EyesDetected,
            UploadedAt = p.UploadedAt,
            ProcessedAt = p.ProcessedAt,
            ThumbnailUrl = p.OutputFileName is not null ? $"/api/image/download/{p.Id}" : null,
            DownloadUrl = p.OutputFileName is not null ? $"/api/image/download/{p.Id}" : null
        });

        return Ok(new { total, page, pageSize, items });
    }

    // ── POST /api/image/download-zip ───────────────────────────────────────────
    /// <summary>Download multiple processed photos as a ZIP file.</summary>
    [HttpPost("download-zip")]
    public async Task<IActionResult> DownloadZip([FromBody] List<int> photoIds)
    {
        if (photoIds == null || !photoIds.Any())
            return BadRequest(new { error = "No photo IDs provided." });

        var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
        {
            foreach (var id in photoIds)
            {
                var photo = await _photoRepo.GetByIdAsync(id);
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (photo?.OutputFileName != null && userIdClaim != null && photo.UserId.ToString() == userIdClaim)
                {
                    string outputPath = Path.Combine(
                        AppContext.BaseDirectory, _settings.OutputPath, photo.OutputFileName);

                    if (System.IO.File.Exists(outputPath))
                    {
                        var entryName = photo.OutputFileName;
                        var zipEntry = archive.CreateEntry(entryName, CompressionLevel.Fastest);
                        using var entryStream = zipEntry.Open();
                        using var fileStream = System.IO.File.OpenRead(outputPath);
                        await fileStream.CopyToAsync(entryStream);
                    }
                }
            }
        }

        stream.Position = 0;
        return File(stream, "application/zip", $"SmartCrop_Batch_{DateTime.UtcNow:yyyyMMdd_HHmmss}.zip");
    }
}

public record AdjustCropRequest(int CropX, int CropY, int CropSize);

public class UploadResponseDto
{
    public int PhotoId { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string PreviewUrl { get; set; } = string.Empty;
    public int Width { get; set; }
    public int Height { get; set; }
}
