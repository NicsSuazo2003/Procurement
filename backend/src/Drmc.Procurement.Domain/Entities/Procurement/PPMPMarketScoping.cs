namespace Drmc.Procurement.Domain.Entities.Procurement;

public class PPMPMarketScoping
{
    public int PPMPMarketScopingId { get; set; }

    public int PPMPId { get; set; }

    // Agency & Project Overview (RA 12009 Sec. 10)
    public string ProjectName { get; set; } = string.Empty;
    public decimal EstimatedBudget { get; set; }
    public string PeriodFrom { get; set; } = string.Empty;
    public string PeriodTo { get; set; } = string.Empty;
    public string ExpectedDeliveryDate { get; set; } = string.Empty;
    public string RepresentativeName { get; set; } = string.Empty;
    public string RepresentativeDesignation { get; set; } = string.Empty;

    // Market Scoping Activity/ies Conducted
    public bool ActivityConsultations { get; set; }
    public bool ActivitySummitsFora { get; set; }
    public bool ActivityTechnicalReports { get; set; }
    public bool ActivityBrochuresPublications { get; set; }
    public bool ActivityPriceSourcing { get; set; }
    public bool ActivityPhilGepsWebsite { get; set; }
    public bool ActivityOther { get; set; }
    public string? ActivityOtherText { get; set; }

    // Market Scoping Results (RA 12009 IRR Sec. 10.4)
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

    // Signatories
    public string? PreparedByName { get; set; }
    public string? PreparedByPosition { get; set; }
    public DateTime? PreparedAt { get; set; }

    public string? ApprovedByName { get; set; }
    public string? ApprovedByPosition { get; set; }
    public DateTime? ApprovedAt { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public PPMP PPMP { get; set; } = null!;
}
