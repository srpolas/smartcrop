using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenCvSharp;
using SmartCrop.Application.DTOs;
using SmartCrop.Application.Interfaces;
using SmartCrop.Application.Settings;
using SmartCrop.Domain.Enums;

namespace SmartCrop.Infrastructure.Services;

public class FaceDetectionService : IFaceDetectionService
{
    private readonly SmartCropSettings _settings;
    private readonly ILogger<FaceDetectionService> _logger;

    // Cascade XML files are bundled in the CascadeData/ folder
    private static readonly string CascadeBasePath =
        Path.Combine(AppContext.BaseDirectory, "CascadeData");

    public FaceDetectionService(IOptions<SmartCropSettings> settings,
                                ILogger<FaceDetectionService> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public Task<DetectionResultDto> DetectAsync(string imagePath)
    {
        var result = new DetectionResultDto();

        try
        {
            string faceCascadePath = Path.Combine(CascadeBasePath, _settings.CascadeFiles.Face);
            string eyeCascadePath  = Path.Combine(CascadeBasePath, _settings.CascadeFiles.Eye);

            if (!File.Exists(faceCascadePath))
            {
                _logger.LogWarning("Face cascade not found at {Path}. Using fallback.", faceCascadePath);
                result.Status = DetectionStatus.FallbackCenter;
                result.StatusMessage = "Cascade file missing — center crop fallback.";
                return Task.FromResult(result);
            }

            using var faceCascade = new CascadeClassifier(faceCascadePath);
            using var original    = Cv2.ImRead(imagePath, ImreadModes.Color);

            if (original.Empty())
            {
                _logger.LogError("Could not read image: {Path}", imagePath);
                result.Status = DetectionStatus.Failed;
                result.StatusMessage = "Image file could not be read.";
                return Task.FromResult(result);
            }

            using var gray = new Mat();
            Cv2.CvtColor(original, gray, ColorConversionCodes.BGR2GRAY);
            Cv2.EqualizeHist(gray, gray);

            // ── Face detection ────────────────────────────────────────────────
            var faces = faceCascade.DetectMultiScale(
                gray,
                scaleFactor: 1.1,
                minNeighbors: 5,
                flags: HaarDetectionTypes.ScaleImage,
                minSize: new Size(60, 60));

            if (faces.Length == 0)
            {
                _logger.LogInformation("No face detected in {Path}. Using center fallback.", imagePath);
                result.FaceDetected = false;
                result.Status = DetectionStatus.FallbackCenter;
                result.StatusMessage = "No face detected — image center crop applied.";
                return Task.FromResult(result);
            }

            // Use the largest detected face
            Rect face = faces.OrderByDescending(f => f.Width * f.Height).First();
            result.FaceDetected = true;
            result.FaceX      = face.X;
            result.FaceY      = face.Y;
            result.FaceWidth  = face.Width;
            result.FaceHeight = face.Height;

            _logger.LogInformation("Face detected: [{X},{Y},{W},{H}]",
                face.X, face.Y, face.Width, face.Height);

            // ── Eye detection within face ROI ─────────────────────────────────
            if (!File.Exists(eyeCascadePath))
            {
                result.Status = DetectionStatus.FaceOnly;
                result.StatusMessage = "Eye cascade missing — face-center crop applied.";
                result.EyeMidX = face.X + face.Width  / 2;
                result.EyeMidY = face.Y + face.Height / 3; // estimate upper-third of face
                return Task.FromResult(result);
            }

            using var eyeCascade = new CascadeClassifier(eyeCascadePath);
            using var faceRoi    = new Mat(gray, face);

            var eyes = eyeCascade.DetectMultiScale(
                faceRoi,
                scaleFactor: 1.1,
                minNeighbors: 8,
                flags: HaarDetectionTypes.ScaleImage,
                minSize: new Size(20, 20));

            if (eyes.Length < 2)
            {
                _logger.LogInformation("Eyes not detected (found {Count}). Using face-center.", eyes.Length);
                result.EyesDetected = false;
                result.Status = DetectionStatus.FaceOnly;
                result.StatusMessage = "Eyes not found — face-center crop applied.";
                result.EyeMidX = face.X + face.Width  / 2;
                result.EyeMidY = face.Y + (int)(face.Height * 0.35);
                return Task.FromResult(result);
            }

            // Take the two eyes with highest Y (lowest in the face = most realistic)
            var topEyes = eyes.OrderBy(e => e.Y).Take(2).ToArray();
            int leftEyeCenterX  = face.X + topEyes[0].X + topEyes[0].Width  / 2;
            int rightEyeCenterX = face.X + topEyes[1].X + topEyes[1].Width  / 2;
            int leftEyeCenterY  = face.Y + topEyes[0].Y + topEyes[0].Height / 2;
            int rightEyeCenterY = face.Y + topEyes[1].Y + topEyes[1].Height / 2;

            result.EyesDetected = true;
            result.EyeMidX = (leftEyeCenterX + rightEyeCenterX) / 2;
            result.EyeMidY = (leftEyeCenterY + rightEyeCenterY) / 2;
            result.Status  = DetectionStatus.EyeDetected;
            result.StatusMessage = "Eyes detected — precise crop applied.";

            _logger.LogInformation("Eyes detected. Midpoint: ({X},{Y})", result.EyeMidX, result.EyeMidY);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Detection failed for {Path}", imagePath);
            result.Status = DetectionStatus.Failed;
            result.StatusMessage = $"Detection error: {ex.Message}";
        }

        return Task.FromResult(result);
    }
}
