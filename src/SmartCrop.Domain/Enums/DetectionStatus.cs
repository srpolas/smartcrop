namespace SmartCrop.Domain.Enums;

public enum DetectionStatus
{
    /// <summary>Both face and eyes were detected; crop is eye-center based.</summary>
    EyeDetected,

    /// <summary>Face detected but eyes were not found; crop is face-center based.</summary>
    FaceOnly,

    /// <summary>No face detected; crop falls back to image center.</summary>
    FallbackCenter,

    /// <summary>Processing failed due to an unhandled error.</summary>
    Failed,

    /// <summary>Processing succeeded (general or resizer).</summary>
    Success
}
