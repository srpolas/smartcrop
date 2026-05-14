namespace SmartCrop.Application.DTOs;

public class UploadImageDto
{
    public string OriginalFileName { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public string? StudentId { get; set; }
    public int OriginalWidth { get; set; }
    public int OriginalHeight { get; set; }
}
