using Drmc.Procurement.Domain.Entities.Procurement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Drmc.Procurement.Infrastructure.Persistence.Configurations;

public class PurchaseRequestConfiguration : IEntityTypeConfiguration<PurchaseRequest>
{
    public void Configure(EntityTypeBuilder<PurchaseRequest> builder)
    {
        builder.ToTable("PurchaseRequests");

        builder.HasKey(pr => pr.PurchaseRequestId);

        builder.Property(pr => pr.PRNumber)
            .HasMaxLength(50)
            .IsRequired();

        builder.HasIndex(pr => pr.PRNumber)
            .IsUnique();

        builder.Property(pr => pr.Purpose)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(pr => pr.Status)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(pr => pr.ReturnReason)
            .HasMaxLength(1000);

        builder.Property(pr => pr.TotalEstimatedCost)
            .HasPrecision(18, 2);

        builder.Property(pr => pr.ALOBSNumber)
            .HasMaxLength(100);

        builder.Property(pr => pr.FundSource)
            .HasMaxLength(150);

        builder.Property(pr => pr.ALOBSRemarks)
            .HasMaxLength(1000);

        builder.HasOne(pr => pr.APP)
            .WithMany()
            .HasForeignKey(pr => pr.APPId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(pr => pr.PlanningYear)
            .WithMany()
            .HasForeignKey(pr => pr.PlanningYearId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(pr => pr.Department)
            .WithMany()
            .HasForeignKey(pr => pr.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(pr => pr.Section)
            .WithMany()
            .HasForeignKey(pr => pr.SectionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(pr => pr.RequestedByUser)
            .WithMany()
            .HasForeignKey(pr => pr.RequestedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(pr => pr.UnitHeadApprovedByUser)
            .WithMany()
            .HasForeignKey(pr => pr.UnitHeadApprovedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(pr => pr.ALOBSCertifiedByUser)
            .WithMany()
            .HasForeignKey(pr => pr.ALOBSCertifiedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(pr => pr.ApprovedByUser)
            .WithMany()
            .HasForeignKey(pr => pr.ApprovedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
