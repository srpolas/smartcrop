# SmartCrop — AI-Powered Student Photo Cropping Tool
### Detailed Application Plan
**Author:** MD. Shahinur Rahman Polas  
**Date:** April 2026  
**Platform:** ASP.NET Core 8 Web Application  
**Purpose:** Automatically crop student photos to 300×300 px @ 300 DPI for ID card production

---

## 1. Overview

**SmartCrop** is a web-based image processing tool that accepts a student photograph taken by a mobile camera or dedicated camera, detects the student's eyes using computer vision, and intelligently crops and resizes the image to a **300×300 px, 300 DPI** output — the standard format used for institutional ID card printing.

### Key Goals
- Accept raw student photos in any common orientation and resolution
- Detect face and eye positions automatically using AI/CV algorithms
- Calculate the optimal crop region based on eye positioning (centered, properly spaced)
- Output a 300×300 px image at 300 DPI with correct aspect ratio
- Preserve image quality and produce a natural-looking, ID card–ready portrait

### Sample Reference
The target output resembles the `sample.jpg` included in this repository:
- Subject is centered horizontally
- Eyes are approximately at the **upper-third** of the frame
- Ample space above the head and below the chin
- Clean, neutral background
- Output: square, 300×300 px, 300 DPI JPEG

---

## 2. Technology Stack

| Layer         | Technology                                      |
|---------------|-------------------------------------------------|
| Backend       | ASP.NET Core 8 Web API (C# 12)                  |
| Frontend      | Razor Pages / Blazor Server (or React TypeScript) |
| Image Processing | OpenCvSharp4 (OpenCV .NET bindings)          |
| Face/Eye Detection | OpenCV Haar Cascades or DNN face detector  |
| Image Export  | SkiaSharp or System.Drawing.Common              |
| Database      | SQLite (dev) → MS SQL Server (production)       |
| ORM           | Entity Framework Core 8                         |
| Storage       | Local FileSystem / Azure Blob Storage           |
| DI & Pattern  | Repository Pattern, Service Layer, DTOs         |
| Logging       | Serilog                                         |
| Docs          | Swagger / OpenAPI                               |

---

## 3. Core Functional Requirements

### 3.1 Image Upload
- Accept image formats: **JPEG, JPG, PNG, WEBP, HEIC**
- Maximum upload size: configurable (default 10 MB)
- Client-side preview before submission
- Store original image with a unique GUID filename
- Record upload metadata: original filename, size, resolution, uploaded at, student ID (optional)

### 3.2 Face & Eye Detection
- Use **OpenCV's Haar Cascade Classifier** (`haarcascade_frontalface_default.xml`) for face detection
- Refine detection using **eye cascade** (`haarcascade_eye.xml`) within the detected face region
- If face detection fails, fall back to center-crop with a warning to the operator
- If multiple faces detected, prompt the operator to select the correct face region
- Detection pipeline:
  1. Convert image to grayscale
  2. Equalize histogram for better accuracy in low-light photos
  3. Run face detector → get face bounding box
  4. Within face region, run eye detector → get both eye coordinates
  5. Compute midpoint between two eyes (the **eye center line**)

### 3.3 Crop Region Calculation

The crop logic is based on standard passport/ID photo composition rules:

```
Eye Line Position = 40% from top of the output frame
Head Room (above eyes) = eye_y * 1.5
Crop Width  = based on face width * padding_factor (default 2.5x face width)
Crop Height = same as Crop Width (to maintain square output)
Horizontal Center = midpoint of both eyes (horizontal axis)
```

**Step-by-step crop computation:**

1. Detect eye midpoint: `eyeMidX = (leftEye.X + rightEye.X) / 2`
2. Eye vertical position in output: `targetEyeY = outputSize * 0.40` (eyes at 40% from top)
3. Determine face padding: `cropSize = faceWidth * 2.5`  
4. Crop top-left:  
   - `cropX = eyeMidX - (cropSize / 2)`  
   - `cropY = eyeMidY - targetEyeY` (scale-adjusted)
5. Clamp crop region to image bounds
6. Extract crop and resize to 300×300 px

### 3.4 Output Image Specification
| Property     | Value                 |
|--------------|-----------------------|
| Width        | 300 px                |
| Height       | 300 px                |
| DPI (X & Y)  | 300 dpi               |
| Format       | JPEG                  |
| Quality      | 95%                   |
| Color Mode   | RGB                   |
| Aspect Ratio | 1:1 (square)          |

> **Note:** DPI metadata (300 dpi) is embedded into the JPEG EXIF/metadata. Pixel dimensions are 300×300. When printed at 300 DPI, the physical size is **1 inch × 1 inch** — standard passport/ID photo size.

### 3.5 ID Card Composition Preview (Optional Module)
- Display a live preview showing the cropped photo placed on a sample ID card template
- Allow the operator to fine-tune crop position with drag handles before final export
- Export cropped image standalone or embedded in ID card PDF

---

## 4. Application Architecture

```
SmartCrop/
├── SmartCrop.Web/                  ← ASP.NET Core Web UI (Razor Pages)
│   ├── Pages/
│   │   ├── Index.cshtml            ← Upload page
│   │   ├── Preview.cshtml          ← Crop preview & adjustment
│   │   └── Result.cshtml           ← Download processed image
│   ├── wwwroot/
│   │   ├── uploads/                ← Temp storage for originals
│   │   └── outputs/                ← Processed 300×300 images
│   └── Program.cs
│
├── SmartCrop.API/                  ← ASP.NET Core Web API
│   ├── Controllers/
│   │   ├── ImageController.cs      ← Upload, process, download endpoints
│   │   └── StudentController.cs    ← Student management (optional)
│   └── Program.cs
│
├── SmartCrop.Application/          ← Business Logic / Service Layer
│   ├── Services/
│   │   ├── IImageProcessingService.cs
│   │   ├── ImageProcessingService.cs   ← Core crop & resize logic
│   │   ├── IFaceDetectionService.cs
│   │   └── FaceDetectionService.cs     ← OpenCV integration
│   ├── DTOs/
│   │   ├── UploadImageDto.cs
│   │   ├── CropResultDto.cs
│   │   └── DetectionResultDto.cs
│   └── Interfaces/
│       └── IStudentPhotoRepository.cs
│
├── SmartCrop.Infrastructure/       ← Data Access & Storage
│   ├── Data/
│   │   ├── AppDbContext.cs
│   │   └── Migrations/
│   ├── Repositories/
│   │   └── StudentPhotoRepository.cs
│   └── Storage/
│       └── LocalFileStorageService.cs
│
├── SmartCrop.Domain/               ← Domain Entities
│   ├── Entities/
│   │   ├── StudentPhoto.cs
│   │   └── ProcessingLog.cs
│   └── Enums/
│       └── DetectionStatus.cs
│
└── SmartCrop.Tests/                ← Unit & Integration Tests
    ├── Services/
    │   └── ImageProcessingServiceTests.cs
    └── Controllers/
        └── ImageControllerTests.cs
```

---

## 5. Database Design

### Table: `StudentPhotos`
| Column           | Type         | Notes                              |
|------------------|--------------|------------------------------------|
| Id               | int (PK)     | Auto-increment                     |
| StudentId        | nvarchar(50) | Optional, nullable                 |
| OriginalFileName | nvarchar(255)| Original upload name               |
| StoredFileName   | nvarchar(255)| GUID-based stored name             |
| OutputFileName   | nvarchar(255)| Processed output filename          |
| OriginalWidth    | int          | Pixels                             |
| OriginalHeight   | int          | Pixels                             |
| FaceDetected     | bit          | True/False                         |
| EyesDetected     | bit          | True/False                         |
| DetectionStatus  | nvarchar(50) | Success / FallbackCenter / Failed  |
| CropX            | int          | Crop region top-left X             |
| CropY            | int          | Crop region top-left Y             |
| CropSize         | int          | Crop region size (square)          |
| UploadedAt       | datetime2    | Timestamp                          |
| ProcessedAt      | datetime2    | Timestamp                          |

### Table: `ProcessingLogs`
| Column     | Type          | Notes              |
|------------|---------------|--------------------|
| Id         | int (PK)      |                    |
| PhotoId    | int (FK)      | → StudentPhotos.Id |
| Step       | nvarchar(100) | Pipeline step name |
| Status     | nvarchar(50)  | Success / Error    |
| Message    | nvarchar(500) | Details / error    |
| LoggedAt   | datetime2     |                    |

---

## 6. API Endpoints

### `POST /api/image/upload`
- **Content-Type:** `multipart/form-data`
- **Body:** `file` (IFormFile), `studentId` (optional string)
- **Response:** `{ photoId, originalFileName, previewUrl, detectionStatus }`

### `POST /api/image/process/{photoId}`
- Triggers face detection + crop + resize pipeline
- **Response:** `{ outputUrl, cropX, cropY, cropSize, eyesDetected, status }`

### `POST /api/image/adjust/{photoId}`
- Accepts manual crop override: `{ cropX, cropY, cropSize }`
- Re-processes with user-defined crop region
- **Response:** `{ outputUrl }`

### `GET /api/image/download/{photoId}`
- Returns processed 300×300 px image file (JPEG, 300 DPI)

### `GET /api/image/history`
- Returns paginated list of processed photos

---

## 7. Processing Pipeline — Step by Step

```
[1] Upload Received
      │
      ▼
[2] Save Original to /uploads/{guid}.jpg
      │
      ▼
[3] Read image with OpenCvSharp
      │
      ▼
[4] Convert to Grayscale + Histogram Equalization
      │
      ▼
[5] Face Detection (Haar Cascade)
      │── Face Found? ──YES──► [6] Eye Detection within face ROI
      │                              │── Both Eyes Found? ──YES──► [7A] Eye-based crop calc
      │                              └── Eyes NOT Found?  ──────► [7B] Face-center crop calc
      └── NO Face? ──────────────────────────────────────────────► [7C] Image-center fallback
      │
      ▼
[8] Crop Region Clamped to Image Bounds
      │
      ▼
[9] Extract Crop from Original (color) image
      │
      ▼
[10] Resize to 300×300 px (Lanczos / high-quality interpolation)
      │
      ▼
[11] Set DPI metadata = 300 (EXIF XResolution / YResolution)
      │
      ▼
[12] Save to /outputs/{guid}_300x300.jpg (Quality 95%)
      │
      ▼
[13] Update DB record, log pipeline steps
      │
      ▼
[14] Return download URL to client
```

---

## 8. Eye-Based Crop Logic — Detailed Algorithm

```csharp
// Pseudocode — see ImageProcessingService.cs for full implementation

public CropRegion CalculateCropFromEyes(Point leftEye, Point rightEye, Size imageSize)
{
    const double EYE_POSITION_RATIO = 0.40;   // Eyes at 40% from top
    const double FACE_PADDING_SCALE = 2.5;    // Crop = 2.5× inter-eye distance

    // 1. Eye midpoint (horizontal center)
    double eyeMidX = (leftEye.X + rightEye.X) / 2.0;
    double eyeMidY = (leftEye.Y + rightEye.Y) / 2.0;

    // 2. Inter-eye distance as scale reference
    double interEyeDist = Math.Abs(rightEye.X - leftEye.X);

    // 3. Crop size (square)
    double cropSize = interEyeDist * FACE_PADDING_SCALE;

    // 4. Top-left of crop region
    double cropX = eyeMidX - (cropSize / 2.0);
    double cropY = eyeMidY - (cropSize * EYE_POSITION_RATIO);

    // 5. Clamp to image bounds
    cropX = Math.Max(0, Math.Min(cropX, imageSize.Width  - cropSize));
    cropY = Math.Max(0, Math.Min(cropY, imageSize.Height - cropSize));

    return new CropRegion((int)cropX, (int)cropY, (int)cropSize);
}
```

---

## 9. Frontend UI Design

### Page 1 — Upload Page (`/`)
- Drag-and-drop upload area with camera icon
- "Click to upload or drag photo here" prompt
- Instant client-side preview after file selection
- Student ID/Name input field (optional)
- "Process Photo" button (triggers API call)
- Progress bar / spinner during processing
- Display detection status badge: ✅ Eyes Detected | ⚠️ Face Only | ❌ Fallback Center

### Page 2 — Preview & Adjust (`/preview/{photoId}`)
- Side-by-side view: Original photo | Cropped 300×300 output
- Overlay crop rectangle on original (draggable/resizable if manual adjustment needed)
- Eye position markers shown on original
- "Re-crop" button if adjusting
- "Download" button — exports 300×300 px / 300 DPI JPEG
- "Process Another" link

### Page 3 — Batch Upload (Optional)
- Upload multiple photos at once (for class-level ID card production)
- Tabular results with thumbnail, name, status, download link
- "Download All as ZIP" button

---

## 10. NuGet Packages Required

| Package                       | Purpose                                  |
|-------------------------------|------------------------------------------|
| `OpenCvSharp4`                | OpenCV bindings for C#                   |
| `OpenCvSharp4.runtime.win`    | Native runtime for Windows               |
| `SkiaSharp`                   | High-quality image encode/DPI embedding  |
| `SixLabors.ImageSharp`        | Alternative: image resize & DPI metadata |
| `Microsoft.EntityFrameworkCore.SqlServer` | EF Core SQL Server          |
| `Microsoft.EntityFrameworkCore.Sqlite`    | EF Core SQLite (dev)         |
| `Serilog.AspNetCore`          | Structured logging                       |
| `Swashbuckle.AspNetCore`      | Swagger/OpenAPI                          |
| `FluentValidation.AspNetCore` | Model validation                         |

---

## 11. DPI Embedding Strategy

Standard JPEG images saved by cameras rarely have 300 DPI embedded. SmartCrop must explicitly set DPI metadata:

### Using SkiaSharp:
```csharp
using var bitmap = SKBitmap.Decode(croppedBytes);
using var resized = bitmap.Resize(new SKImageInfo(300, 300), SKFilterQuality.High);
using var image = SKImage.FromBitmap(resized);

var encodedData = image.Encode(SKEncodedImageFormat.Jpeg, 95);

// SkiaSharp does not natively set DPI — combine with ImageSharp for metadata
```

### Using SixLabors.ImageSharp (recommended for DPI control):
```csharp
using var img = SixLabors.ImageSharp.Image.Load(croppedBytes);
img.Mutate(x => x.Resize(300, 300));
img.Metadata.HorizontalResolution = 300;
img.Metadata.VerticalResolution   = 300;
img.Metadata.ResolutionUnits = SixLabors.ImageSharp.Metadata.PixelResolutionUnit.PixelsPerInch;
img.SaveAsJpeg(outputPath, new JpegEncoder { Quality = 95 });
```

---

## 12. Development Phases

### Phase 1 — Foundation (Week 1)
- [x] Create solution structure (5 projects)
- [x] Configure EF Core with SQLite
- [x] Set up Serilog + Swagger
- [x] Implement file upload endpoint
- [x] Save original image + DB record

### Phase 2 — Core CV Engine (Week 2)
- [ ] Integrate OpenCvSharp4
- [ ] Download and bundle Haar cascade XML files
- [ ] Implement `FaceDetectionService`
- [ ] Implement `ImageProcessingService` (crop + resize)
- [ ] Implement DPI embedding with ImageSharp
- [ ] Unit tests for crop calculation algorithm

### Phase 3 — API & Integration (Week 3)
- [ ] Complete all REST API endpoints
- [ ] Wire up service layer to controllers
- [ ] Implement processing pipeline with DB logging
- [ ] Handle fallback scenarios (no face, multiple faces)
- [ ] Integration tests with `WebApplicationFactory`

### Phase 4 — Frontend UI (Week 4)
- [ ] Upload page with drag-and-drop
- [ ] Preview & adjust page with crop overlay
- [ ] Download endpoint returning 300×300 JPEG
- [ ] Responsive design (mobile-friendly for on-site use)
- [ ] Batch upload page (optional)

### Phase 5 — Polish & Production (Week 5)
- [ ] Migrate SQLite → MS SQL Server
- [ ] Add authentication (operator login)
- [ ] Error handling & user feedback
- [ ] File cleanup (auto-delete originals after N days)
- [ ] Docker support (`Dockerfile` + `docker-compose.yml`)
- [ ] Deploy to IIS or Azure App Service

---

## 13. Edge Cases & Handling

| Scenario                         | Handling Strategy                                      |
|----------------------------------|--------------------------------------------------------|
| No face detected                 | Center-crop the image; show warning to operator        |
| Multiple faces detected          | Highlight all faces; ask operator to select one        |
| Eyes not found within face       | Use face bounding box center as eye reference          |
| Portrait photo (tall)            | Crop from wider dimension; no distortion               |
| Landscape/wide photo             | Same — always square crop from detected region         |
| Low-resolution input             | Warn if output quality may be poor; still process      |
| Very dark / blurry image         | Histogram equalization applied; detection may be reduced|
| HEIC format (iPhone)             | Convert to JPEG server-side before processing           |
| Image with glasses               | Eye detection may fail; fall back to face-center crop  |
| Image with head covering (hijab) | Face detection handles this; eye detection still works on visible eyes |

---

## 14. Security Considerations

- Validate MIME type server-side (not just file extension)
- Scan for embedded scripts in uploaded files
- Set maximum upload file size (e.g., 10 MB) in `Program.cs`
- Serve processed images from a secure, non-web-root directory via API
- Add CSRF protection on upload forms
- Rate limiting on upload endpoint (prevent abuse)
- Store original files in a path not directly accessible via URL

---

## 15. Configuration (`appsettings.json`)

```json
{
  "SmartCrop": {
    "UploadPath":        "uploads",
    "OutputPath":        "outputs",
    "MaxFileSizeMB":     10,
    "OutputWidthPx":     300,
    "OutputHeightPx":    300,
    "OutputDpi":         300,
    "JpegQuality":       95,
    "EyePositionRatio":  0.40,
    "FacePaddingScale":  2.50,
    "CleanupAfterDays":  30,
    "CascadeFiles": {
      "Face": "haarcascade_frontalface_default.xml",
      "Eye":  "haarcascade_eye.xml"
    }
  },
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=smartcrop.db"
  }
}
```

---

## 16. Expected Output Quality

Based on the `sample.jpg` reference:

| Attribute           | Expected Result                              |
|---------------------|----------------------------------------------|
| Subject position    | Horizontally centered                        |
| Eye line            | ~40% from the top of the frame               |
| Headroom            | Comfortable space above head                 |
| Chin clearance      | Natural lower space, not tight               |
| Background          | Preserved as-is (no background removal)      |
| Sharpness           | Original quality preserved, Lanczos resize   |
| Output format       | JPEG, 300×300 px, 300 DPI                    |
| Print size at 300DPI| 1 inch × 1 inch (standard ID card photo)     |

---

## 17. Future Enhancements (Post-MVP)

- **Background Removal:** Integrate `rembg` or Azure AI to produce clean white backgrounds
- **Skin Tone Correction:** Auto white-balance for consistent color output
- **Batch QR Export:** Embed student ID QR code alongside cropped photo
- **ID Card PDF Generator:** Generate full printable ID card using cropped photo
- **Mobile App:** Xamarin MAUI or Flutter app that captures and sends photos directly
- **Cloud AI Option:** Replace OpenCV Haar with Azure Face API or AWS Rekognition for higher accuracy
- **Admin Dashboard:** View all processed photos, re-process, download ZIP of entire batch

---

*End of SmartCrop Application Plan*  
*SmartCrop — Intelligent Student Photo Cropping for ID Card Production*
