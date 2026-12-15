using Drmc.Procurement.Domain.Entities.Procurement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Drmc.Procurement.Infrastructure.Persistence.Configurations;

public class PPMPMarketScopingConfiguration : IEntityTypeConfiguration<PPMPMarketScoping>
{
    public void Configure(EntityTypeBuilder<PPMPMarketScoping> builder)
    {
        builder.ToTable("PPMPMarketScopings");

        builder.HasKey(x => x.PPMPMarketScopingId);

        builder.HasIndex(x => x.PPMPId).IsUnique();

        builder.Property(x => x.ProjectName).HasMaxLength(300).IsRequired();
        builder.Property(x => x.EstimatedBudget).HasPrecision(18, 2);
        builder.Property(x => x.PeriodFrom).HasMaxLength(20).IsRequired();
        builder.Property(x => x.PeriodTo).HasMaxLength(20).IsRequired();
        builder.Property(x => x.ExpectedDeliveryDate).HasMaxLength(20).IsRequired();
        builder.Property(x => x.RepresentativeName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.RepresentativeDesignation).HasMaxLength(200).IsRequired();

        builder.Property(x => x.ActivityOtherText).HasMaxLength(500);

        builder.Property(x => x.CostEstimateStatus).HasMaxLength(30).IsRequired();
        builder.Property(x => x.CostEstimateRecommendation).HasMaxLength(1000);
        builder.Property(x => x.DesignSpecStatus).HasMaxLength(30).IsRequired();
        builder.Property(x => x.DesignSpecRecommendation).HasMaxLength(1000);
        builder.Property(x => x.TechnicalCriteriaStatus).HasMaxLength(30).IsRequired();
        builder.Property(x => x.TechnicalCriteriaRecommendation).HasMaxLength(1000);
        builder.Property(x => x.DeliveryLeadTimeStatus).HasMaxLength(30).IsRequired();
        builder.Property(x => x.DeliveryLeadTimeRecommendation).HasMaxLength(1000);
        builder.Property(x => x.StorageWarehousingStatus).HasMaxLength(30).IsRequired();
        builder.Property(x => x.StorageWarehousingRecommendation).HasMaxLength(1000);
        builder.Property(x => x.IdentifiedRisksStatus).HasMaxLength(30).IsRequired();
        builder.Property(x => x.IdentifiedRisksRecommendation).HasMaxLength(1000);

        builder.Property(x => x.PreparedByName).HasMaxLength(200);
        builder.Property(x => x.PreparedByPosition).HasMaxLength(200);
        builder.Property(x => x.ApprovedByName).HasMaxLength(200);
        builder.Property(x => x.ApprovedByPosition).HasMaxLength(200);

        builder.HasOne(x => x.PPMP)
            .WithOne(p => p.MarketScoping)
            .HasForeignKey<PPMPMarketScoping>(x => x.PPMPId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
