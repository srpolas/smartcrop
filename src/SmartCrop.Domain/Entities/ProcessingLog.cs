namespace SmartCrop.Domain.Entities;

public class ProcessingLog
{
    public int Id { get; set; }
    public int PhotoId { get; set; }

    /// <summary>Pipeline step name (e.g., "FaceDetection", "Crop", "Resize").</summary>
    public string Step { get; set; } = string.Empty;

    /// <summary>"Success" or "Error".</summary>
    public string Status { get; set; } = string.Empty;

    public string? Message { get; set; }
    public DateTime LoggedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public StudentPhoto Photo { get; set; } = null!;
}
