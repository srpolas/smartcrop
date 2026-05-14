using SmartCrop.Domain.Enums;

namespace SmartCrop.Application.DTOs;

public class DetectionResultDto
{
    public bool FaceDetected { get; set; }
    public bool EyesDetected { get; set; }
    public DetectionStatus Status { get; set; }

    /// <summary>Eye midpoint X in original image pixels (0 if not detected).</summary>
    public int EyeMidX { get; set; }

    /// <summary>Eye midpoint Y in original image pixels (0 if not detected).</summary>
    public int EyeMidY { get; set; }

    /// <summary>Face bounding box (for overlay rendering).</summary>
    public int FaceX { get; set; }
    public int FaceY { get; set; }
    public int FaceWidth { get; set; }
    public int FaceHeight { get; set; }

    public string StatusMessage { get; set; } = string.Empty;
}
