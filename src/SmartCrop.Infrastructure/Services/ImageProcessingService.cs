using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenCvSharp;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Metadata;
using SixLabors.ImageSharp.Processing;
using SmartCrop.Application.DTOs;
using SmartCrop.Application.Interfaces;
using SmartCrop.Application.Settings;
using SmartCrop.Domain.Entities;
using SmartCrop.Domain.Enums;

namespace SmartCrop.Infrastructure.Services;

public class ImageProcessingService : IImageProcessingService
{
    private readonly IFaceDetectionService _detector;
    private readonly IStudentPhotoRepository _photoRepo;
    private readonly IProcessingLogRepository _logRepo;
    private readonly SmartCropSettings _settings;
    private readonly ILogger<ImageProcessingService> _logger;

    public ImageProcessingService(
        IFaceDetectionService detector,
        IStudentPhotoRepository photoRepo,
        IProcessingLogRepository logRepo,
        IOptions<SmartCropSettings> settings,
        ILogger<ImageProcessingService> logger)
    {
        _detector = detector;
        _photoRepo = photoRepo;
        _logRepo = logRepo;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<CropResultDto> ProcessAsync(int photoId, string inputImagePath, string? studentId = null)
    {
        var photo = await _photoRepo.GetByIdAsync(photoId)
            ?? throw new InvalidOperationException($"Photo {photoId} not found.");

        await Log(photoId, "Pipeline", "Success", "Processing started.");

        // ── Step 1: Detect face & eyes ──────────────────────────────────────
        var detection = await _detector.DetectAsync(inputImagePath);
        await Log(photoId, "Detection", detection.Status == DetectionStatus.Failed ? "Error" : "Success",
            detection.StatusMessage);

        // ── Step 2: Calculate crop region ───────────────────────────────────
        using var original = Cv2.ImRead(inputImagePath, ImreadModes.Color);
        int imgW = original.Width;
        int imgH = original.Height;

        var (cropX, cropY, cropSize) = CalculateCropRegion(detection, imgW, imgH);
        await Log(photoId, "CropCalc", "Success",
            $"Crop region: X={cropX}, Y={cropY}, Size={cropSize}");

        // ── Step 3: Crop original (color) image ─────────────────────────────
        byte[] croppedBytes = CropImage(inputImagePath, cropX, cropY, cropSize);
        await Log(photoId, "Crop", "Success", $"Cropped to {cropSize}×{cropSize} px.");

        // ── Step 4: Resize to 300×300 and embed 300 DPI ─────────────────────
        string outputFileName = $"{Path.GetFileNameWithoutExtension(photo.OriginalFileName)}.jpg";
        string outputDir  = Path.Combine(AppContext.BaseDirectory, _settings.OutputPath);
        string outputPath = Path.Combine(outputDir, outputFileName);
        Directory.CreateDirectory(outputDir);

        await ResizeAndSaveAsync(croppedBytes, outputPath,
            _settings.OutputWidthPx, _settings.OutputHeightPx,
            _settings.OutputDpi, _settings.JpegQuality);

        await Log(photoId, "Resize", "Success",
            $"Saved 300×300 @ {_settings.OutputDpi} DPI → {outputFileName}");

        // ── Step 5: Update DB record ─────────────────────────────────────────
        photo.OutputFileName   = outputFileName;
        photo.FaceDetected     = detection.FaceDetected;
        photo.EyesDetected     = detection.EyesDetected;
        photo.DetectionStatus  = detection.Status;
        photo.CropX            = cropX;
        photo.CropY            = cropY;
        photo.CropSize         = cropSize;
        photo.ProcessedAt      = DateTime.UtcNow;
        await _photoRepo.UpdateAsync(photo);

        _logger.LogInformation("Photo {Id} processed successfully → {File}", photoId, outputFileName);

        return new CropResultDto
        {
            PhotoId       = photoId,
            OutputFileName = outputFileName,
            OutputUrl     = $"/api/image/download/{photoId}",
            CropX         = cropX,
            CropY         = cropY,
            CropSize      = cropSize,
            EyesDetected  = detection.EyesDetected,
            FaceDetected  = detection.FaceDetected,
            Status        = detection.Status,
            StatusMessage = detection.StatusMessage,
            ProcessedAt   = photo.ProcessedAt!.Value
        };
    }

    public async Task<CropResultDto> AdjustCropAsync(int photoId, string inputImagePath,
        int cropX, int cropY, int cropSize)
    {
        var photo = await _photoRepo.GetByIdAsync(photoId)
            ?? throw new InvalidOperationException($"Photo {photoId} not found.");

        await Log(photoId, "ManualAdjust", "Success",
            $"Manual crop override: X={cropX}, Y={cropY}, Size={cropSize}");

        byte[] croppedBytes = CropImage(inputImagePath, cropX, cropY, cropSize);

        string outputFileName = $"{Path.GetFileNameWithoutExtension(photo.OriginalFileName)}.jpg";
        string outputDir  = Path.Combine(AppContext.BaseDirectory, _settings.OutputPath);
        string outputPath = Path.Combine(outputDir, outputFileName);
        Directory.CreateDirectory(outputDir);

        await ResizeAndSaveAsync(croppedBytes, outputPath,
            _settings.OutputWidthPx, _settings.OutputHeightPx,
            _settings.OutputDpi, _settings.JpegQuality);

        photo.CropX = cropX; photo.CropY = cropY; photo.CropSize = cropSize;
        photo.ProcessedAt = DateTime.UtcNow;
        await _photoRepo.UpdateAsync(photo);

        return new CropResultDto
        {
            PhotoId         = photoId,
            OutputFileName  = outputFileName,
            OutputUrl       = $"/api/image/download/{photoId}",
            CropX           = cropX, CropY = cropY, CropSize = cropSize,
            EyesDetected    = photo.EyesDetected,
            FaceDetected    = photo.FaceDetected,
            Status          = photo.DetectionStatus,
            StatusMessage   = "Manual crop applied.",
            ProcessedAt     = photo.ProcessedAt!.Value
        };
    }

    public async Task<CropResultDto> ResizeToUnderLimitAsync(int photoId, string inputImagePath, long limitBytes)
    {
        var photo = await _photoRepo.GetByIdAsync(photoId)
            ?? throw new InvalidOperationException($"Photo {photoId} not found.");

        await Log(photoId, "Resizer", "Success", $"Resize started. Target: {limitBytes / 1024} KB");

        string outputFileName = $"{Path.GetFileNameWithoutExtension(photo.OriginalFileName)}_resized.jpg";
        string outputDir = Path.Combine(AppContext.BaseDirectory, _settings.OutputPath);
        string outputPath = Path.Combine(outputDir, outputFileName);
        Directory.CreateDirectory(outputDir);

        using var img = SixLabors.ImageSharp.Image.Load(inputImagePath);
        
        int currentQuality = 90;
        bool success = false;
        long currentSize = 0;

        // Iterative quality reduction
        while (currentQuality >= 20)
        {
            using (var ms = new MemoryStream())
            {
                var encoder = new JpegEncoder { Quality = currentQuality };
                await img.SaveAsJpegAsync(ms, encoder);
                currentSize = ms.Length;
                
                if (currentSize <= limitBytes)
                {
                    await File.WriteAllBytesAsync(outputPath, ms.ToArray());
                    success = true;
                    break;
                }
            }
            currentQuality -= 10;
        }

        // If still too large, iterative dimension reduction
        double scale = 0.9;
        while (!success && scale >= 0.1)
        {
            int newWidth = (int)(img.Width * scale);
            int newHeight = (int)(img.Height * scale);
            
            using var scaledImg = img.Clone(ctx => ctx.Resize(newWidth, newHeight));
            using var ms = new MemoryStream();
            var encoder = new JpegEncoder { Quality = 20 }; // Stay at low quality
            await scaledImg.SaveAsJpegAsync(ms, encoder);
            currentSize = ms.Length;

            if (currentSize <= limitBytes)
            {
                await File.WriteAllBytesAsync(outputPath, ms.ToArray());
                success = true;
                break;
            }
            scale -= 0.1;
        }

        if (!success)
        {
            // Final fallback: save at absolute minimums if still not under limit (unlikely)
            int newWidth = (int)(img.Width * 0.1);
            int newHeight = (int)(img.Height * 0.1);
            using var scaledImg = img.Clone(ctx => ctx.Resize(newWidth, newHeight));
            var encoder = new JpegEncoder { Quality = 5 };
            await scaledImg.SaveAsJpegAsync(outputPath, encoder);
            var finalInfo = new FileInfo(outputPath);
            currentSize = finalInfo.Length;
        }

        photo.OutputFileName = outputFileName;
        photo.ProcessedAt = DateTime.UtcNow;
        photo.DetectionStatus = DetectionStatus.Success; // Mark as success for history
        await _photoRepo.UpdateAsync(photo);

        await Log(photoId, "Resizer", "Success", $"Final size: {currentSize / 1024} KB");

        return new CropResultDto
        {
            PhotoId = photoId,
            OutputFileName = outputFileName,
            OutputUrl = $"/api/image/download/{photoId}",
            Status = DetectionStatus.Success,
            StatusMessage = $"Resized to {currentSize / 1024} KB",
            ProcessedAt = photo.ProcessedAt.Value
        };
    }

    // ── Helpers ────────────────────────────────────────────────────────────────

    private (int x, int y, int size) CalculateCropRegion(
        DetectionResultDto detection, int imgW, int imgH)
    {
        int cropSize, cropX, cropY;

        if (detection.EyesDetected || detection.FaceDetected)
        {
            int eyeMidX = detection.EyeMidX > 0 ? detection.EyeMidX : imgW / 2;
            int eyeMidY = detection.EyeMidY > 0 ? detection.EyeMidY : imgH / 3;

            // Crop size derived from face width when face is detected
            double scale = detection.FaceDetected
                ? detection.FaceWidth * _settings.FacePaddingScale
                : Math.Min(imgW, imgH) * 0.6;

            cropSize = (int)scale;
            cropX    = (int)(eyeMidX - cropSize / 2.0);
            cropY    = (int)(eyeMidY - cropSize * _settings.EyePositionRatio);
        }
        else
        {
            // Full center fallback
            cropSize = Math.Min(imgW, imgH);
            cropX    = (imgW - cropSize) / 2;
            cropY    = (imgH - cropSize) / 2;
        }

        // Clamp to image bounds
        cropSize = Math.Max(cropSize, 100); // minimum 100px
        cropX    = Math.Max(0, Math.Min(cropX, imgW - cropSize));
        cropY    = Math.Max(0, Math.Min(cropY, imgH - cropSize));

        // If clamping pushed inside (image smaller than cropSize)
        if (cropX + cropSize > imgW) cropSize = imgW - cropX;
        if (cropY + cropSize > imgH) cropSize = imgH - cropY;

        return (cropX, cropY, cropSize);
    }

    private static byte[] CropImage(string imagePath, int cropX, int cropY, int cropSize)
    {
        using var src  = Cv2.ImRead(imagePath, ImreadModes.Color);
        
        // Clamp to prevent OpenCV out-of-bounds exception from frontend rounding errors
        cropSize = Math.Max(cropSize, 1);
        cropX = Math.Max(0, Math.Min(cropX, src.Width - 1));
        cropY = Math.Max(0, Math.Min(cropY, src.Height - 1));
        
        if (cropX + cropSize > src.Width) cropSize = src.Width - cropX;
        if (cropY + cropSize > src.Height) cropSize = src.Height - cropY;

        var roi        = new Rect(cropX, cropY, cropSize, cropSize);
        using var crop = new Mat(src, roi);

        return crop.ToBytes(".jpg");
    }

    private static async Task ResizeAndSaveAsync(
        byte[] inputBytes, string outputPath,
        int width, int height, int dpi, int quality)
    {
        using var img = SixLabors.ImageSharp.Image.Load(inputBytes);

        img.Mutate(ctx => ctx.Resize(new ResizeOptions
        {
            Size = new SixLabors.ImageSharp.Size(width, height),
            Mode = ResizeMode.Stretch,
            Sampler = KnownResamplers.Lanczos3
        }));

        img.Metadata.HorizontalResolution = dpi;
        img.Metadata.VerticalResolution   = dpi;
        img.Metadata.ResolutionUnits      = PixelResolutionUnit.PixelsPerInch;

        var encoder = new JpegEncoder { Quality = quality };
        await img.SaveAsJpegAsync(outputPath, encoder);
    }

    private async Task Log(int photoId, string step, string status, string? message = null)
    {
        try
        {
            await _logRepo.AddAsync(new ProcessingLog
            {
                PhotoId   = photoId,
                Step      = step,
                Status    = status,
                Message   = message,
                LoggedAt  = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to write processing log for photo {Id}", photoId);
        }
    }
}
