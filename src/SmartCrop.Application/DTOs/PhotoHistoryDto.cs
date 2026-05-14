namespace SmartCrop.Application.DTOs;

public class PhotoHistoryDto
{
    public int Id { get; set; }
    public string? StudentId { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string? OutputFileName { get; set; }
    public string StatusLabel { get; set; } = string.Empty;
    public bool EyesDetected { get; set; }
    public DateTime UploadedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public string? ThumbnailUrl { get; set; }
    public string? DownloadUrl { get; set; }
}
