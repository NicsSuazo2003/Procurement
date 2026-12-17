using Drmc.Procurement.Domain.Entities.Procurement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Drmc.Procurement.Infrastructure.Persistence.Configurations;

public class ProcurementProjectConfiguration : IEntityTypeConfiguration<ProcurementProject>
{
    public void Configure(EntityTypeBuilder<ProcurementProject> builder)
    {
        builder.ToTable("ProcurementProjects");
        builder.HasKey(p => p.ProcurementProjectId);

        builder.Property(p => p.ProjectCode)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(p => p.ProjectCode)
            .IsUnique();

        builder.Property(p => p.ProjectTitle)
            .IsRequired()
            .HasMaxLength(300);

        builder.Property(p => p.ProjectClassification)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(p => p.ModeOfProcurement)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(p => p.ExecutionTrack)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(p => p.FundSource)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(p => p.ApprovedBudget)
            .HasPrecision(18, 2);

        builder.Property(p => p.Status)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(p => p.PreProcVenue).HasMaxLength(200);
        builder.Property(p => p.PreProcAttendees).HasMaxLength(1000);
        builder.Property(p => p.PreProcNotes).HasMaxLength(2000);
        builder.Property(p => p.PreProcOutcome).HasMaxLength(50);

        builder.Property(p => p.LastFailedBiddingReason).HasMaxLength(1000);
        builder.Property(p => p.MandatoryReviewFindings).HasMaxLength(2000);
        builder.Property(p => p.MandatoryReviewAction).HasMaxLength(200);

        builder.HasOne(p => p.PlanningYear)
            .WithMany()
            .HasForeignKey(p => p.PlanningYearId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.CreatedByUser)
            .WithMany()
            .HasForeignKey(p => p.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.PreProcCompletedByUser)
            .WithMany()
            .HasForeignKey(p => p.PreProcCompletedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.MandatoryReviewCompletedByUser)
            .WithMany()
            .HasForeignKey(p => p.MandatoryReviewCompletedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(p => p.LinkedPurchaseRequests)
            .WithOne(l => l.ProcurementProject)
            .HasForeignKey(l => l.ProcurementProjectId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
