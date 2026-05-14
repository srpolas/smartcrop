using SmartCrop.Application.DTOs;

namespace SmartCrop.Application.Interfaces;

public interface IImageProcessingService
{
    /// <summary>
    /// Runs the full pipeline: detect → calculate crop → crop → resize → embed DPI → save.
    /// Returns a CropResultDto with the output file path and detection metadata.
    /// </summary>
    Task<CropResultDto> ProcessAsync(int photoId, string inputImagePath, string? studentId = null);

    /// <summary>
    /// Re-crops using a manually specified crop region (operator override).
    /// </summary>
    Task<CropResultDto> AdjustCropAsync(int photoId, string inputImagePath, int cropX, int cropY, int cropSize);

    /// <summary>
    /// Resizes the image to be under the specified file size limit (in bytes).
    /// Iteratively adjusts quality and dimensions if necessary.
    /// </summary>
    Task<CropResultDto> ResizeToUnderLimitAsync(int photoId, string inputImagePath, long limitBytes);
}
