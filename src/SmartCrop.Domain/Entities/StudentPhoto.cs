using SmartCrop.Domain.Enums;

namespace SmartCrop.Domain.Entities;

public class StudentPhoto
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }


    /// <summary>Optional student identifier (name, roll no, etc.).</summary>
    public string? StudentId { get; set; }

    /// <summary>Original filename as uploaded by the user.</summary>
    public string OriginalFileName { get; set; } = string.Empty;

    /// <summary>GUID-based filename used for storage.</summary>
    public string StoredFileName { get; set; } = string.Empty;

    /// <summary>Filename of the processed 300×300 output image.</summary>
    public string? OutputFileName { get; set; }

    public int OriginalWidth { get; set; }
    public int OriginalHeight { get; set; }

    public bool FaceDetected { get; set; }
    public bool EyesDetected { get; set; }

    public DetectionStatus DetectionStatus { get; set; } = DetectionStatus.FallbackCenter;

    /// <summary>Crop region top-left X in original image coordinates.</summary>
    public int CropX { get; set; }

    /// <summary>Crop region top-left Y in original image coordinates.</summary>
    public int CropY { get; set; }

    /// <summary>Side length of the square crop region in original image pixels.</summary>
    public int CropSize { get; set; }

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }

    // Navigation
    public ICollection<ProcessingLog> Logs { get; set; } = new List<ProcessingLog>();
}
