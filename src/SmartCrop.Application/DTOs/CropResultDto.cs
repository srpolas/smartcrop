using SmartCrop.Domain.Enums;

namespace SmartCrop.Application.DTOs;

public class CropResultDto
{
    public int PhotoId { get; set; }
    public string OutputFileName { get; set; } = string.Empty;

    /// <summary>Relative URL for the web client to display/download the result.</summary>
    public string OutputUrl { get; set; } = string.Empty;

    public int CropX { get; set; }
    public int CropY { get; set; }
    public int CropSize { get; set; }
    public bool EyesDetected { get; set; }
    public bool FaceDetected { get; set; }
    public DetectionStatus Status { get; set; }
    public string StatusMessage { get; set; } = string.Empty;
    public DateTime ProcessedAt { get; set; }
}
