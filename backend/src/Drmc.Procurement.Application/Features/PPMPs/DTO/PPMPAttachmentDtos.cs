namespace Drmc.Procurement.Application.Features.PPMPs.DTO;

public sealed class PPMPMarketScopingDto
{
    public int PPMPMarketScopingId { get; set; }
    public int PPMPId { get; set; }

    public string ProjectName { get; set; } = string.Empty;
    public decimal EstimatedBudget { get; set; }
    public string PeriodFrom { get; set; } = string.Empty;
    public string PeriodTo { get; set; } = string.Empty;
    public string ExpectedDeliveryDate { get; set; } = string.Empty;
    public string RepresentativeName { get; set; } = string.Empty;
    public string RepresentativeDesignation { get; set; } = string.Empty;

    public bool ActivityConsultations { get; set; }
    public bool ActivitySummitsFora { get; set; }
    public bool ActivityTechnicalReports { get; set; }
    public bool ActivityBrochuresPublications { get; set; }
    public bool ActivityPriceSourcing { get; set; }
    public bool ActivityPhilGepsWebsite { get; set; }
    public bool ActivityOther { get; set; }
    public string? ActivityOtherText { get; set; }

    public string CostEstimateStatus { get; set; } = "Yes";
    public string? CostEstimateRecommendation { get; set; }
    public string DesignSpecStatus { get; set; } = "Yes";
    public string? DesignSpecRecommendation { get; set; }
    public string TechnicalCriteriaStatus { get; set; } = "Yes";
    public string? TechnicalCriteriaRecommendation { get; set; }
    public string DeliveryLeadTimeStatus { get; set; } = "Yes";
    public string? DeliveryLeadTimeRecommendation { get; set; }
    public string StorageWarehousingStatus { get; set; } = "Not Applicable";
    public string? StorageWarehousingRecommendation { get; set; }
    public string IdentifiedRisksStatus { get; set; } = "No";
    public string? IdentifiedRisksRecommendation { get; set; }

    public string? PreparedByName { get; set; }
    public string? PreparedByPosition { get; set; }
    public DateTime? PreparedAt { get; set; }

    public string? ApprovedByName { get; set; }
    public string? ApprovedByPosition { get; set; }
    public DateTime? ApprovedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}

public sealed class UpsertPPMPMarketScopingRequest
{
    public string ProjectName { get; set; } = string.Empty;
    public decimal EstimatedBudget { get; set; }
    public string PeriodFrom { get; set; } = string.Empty;
    public string PeriodTo { get; set; } = string.Empty;
    public string ExpectedDeliveryDate { get; set; } = string.Empty;
    public string RepresentativeName { get; set; } = string.Empty;
    public string RepresentativeDesignation { get; set; } = string.Empty;

    public bool ActivityConsultations { get; set; }
    public bool ActivitySummitsFora { get; set; }
    public bool ActivityTechnicalReports { get; set; }
    public bool ActivityBrochuresPublications { get; set; }
    public bool ActivityPriceSourcing { get; set; }
    public bool ActivityPhilGepsWebsite { get; set; }
    public bool ActivityOther { get; set; }
    public string? ActivityOtherText { get; set; }

    public string CostEstimateStatus { get; set; } = "Yes";
    public string? CostEstimateRecommendation { get; set; }
    public string DesignSpecStatus { get; set; } = "Yes";
    public string? DesignSpecRecommendation { get; set; }
    public string TechnicalCriteriaStatus { get; set; } = "Yes";
    public string? TechnicalCriteriaRecommendation { get; set; }
    public string DeliveryLeadTimeStatus { get; set; } = "Yes";
    public string? DeliveryLeadTimeRecommendation { get; set; }
    public string StorageWarehousingStatus { get; set; } = "Not Applicable";
    public string? StorageWarehousingRecommendation { get; set; }
    public string IdentifiedRisksStatus { get; set; } = "No";
    public string? IdentifiedRisksRecommendation { get; set; }
}

public sealed class PPMPDocumentDto
{
    public int PPMPDocumentId { get; set; }
    public int PPMPId { get; set; }
    public int? PPMPItemId { get; set; }
    public string DocumentType { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string? Remarks { get; set; }
    public int UploadedBy { get; set; }
    public string UploadedByName { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; }
}

public sealed record PPMPDocumentDownloadResult(
    byte[] Content,
    string ContentType,
    string FileName);
