using SmartCrop.Application.DTOs;

namespace SmartCrop.Application.Interfaces;

public interface IFaceDetectionService
{
    /// <summary>
    /// Detects face and eyes in the given image file.
    /// Returns a DetectionResultDto with coordinates and status.
    /// </summary>
    Task<DetectionResultDto> DetectAsync(string imagePath);
}
