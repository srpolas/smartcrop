namespace SmartCrop.Application.Settings;

public class SmartCropSettings
{
    public const string SectionName = "SmartCrop";

    public string UploadPath { get; set; } = "uploads";
    public string OutputPath { get; set; } = "outputs";
    public int MaxFileSizeMB { get; set; } = 10;
    public int OutputWidthPx { get; set; } = 300;
    public int OutputHeightPx { get; set; } = 300;
    public int OutputDpi { get; set; } = 300;
    public int JpegQuality { get; set; } = 95;

    /// <summary>Eyes should appear at this fraction from the top of the output (0.40 = 40%).</summary>
    public double EyePositionRatio { get; set; } = 0.40;

    /// <summary>Crop side = inter-eye-distance × FacePaddingScale.</summary>
    public double FacePaddingScale { get; set; } = 2.50;

    /// <summary>Delete original uploads older than this many days (0 = never).</summary>
    public int CleanupAfterDays { get; set; } = 30;

    public CascadeFileSettings CascadeFiles { get; set; } = new();
}

public class CascadeFileSettings
{
    public string Face { get; set; } = "haarcascade_frontalface_default.xml";
    public string Eye { get; set; } = "haarcascade_eye.xml";
}
