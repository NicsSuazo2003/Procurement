using Drmc.Procurement.Domain.Entities.Identity;

namespace Drmc.Procurement.Domain.Entities.Procurement;

public class PPMPDocument
{
    public int PPMPDocumentId { get; set; }

    public int PPMPId { get; set; }

    public int? PPMPItemId { get; set; }

    public string DocumentType { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string StoredFileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = "application/octet-stream";

    public long FileSizeBytes { get; set; }

    public string? Remarks { get; set; }

    public int UploadedBy { get; set; }

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    public PPMP PPMP { get; set; } = null!;

    public PPMPItem? PPMPItem { get; set; }

    public User Uploader { get; set; } = null!;
}
