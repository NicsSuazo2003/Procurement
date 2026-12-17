using Drmc.Procurement.Domain.Entities.Procurement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Drmc.Procurement.Infrastructure.Persistence.Configurations;

public class ProcurementExecutionConfiguration : IEntityTypeConfiguration<ProcurementExecution>
{
    public void Configure(EntityTypeBuilder<ProcurementExecution> builder)
    {
        builder.ToTable("ProcurementExecutions");
        builder.HasKey(e => e.ProcurementExecutionId);

        builder.Property(e => e.ReferenceNumber)
            .IsRequired()
            .HasMaxLength(60);

        builder.HasIndex(e => e.ReferenceNumber)
            .IsUnique();

        builder.Property(e => e.ExecutionTrack)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(e => e.Status)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(e => e.PhilGEPSReferenceNo).HasMaxLength(100);
        builder.Property(e => e.SolicitationNotes).HasMaxLength(1000);
        builder.Property(e => e.PostQualRemarks).HasMaxLength(1500);
        builder.Property(e => e.BACResolutionNumber).HasMaxLength(100);
        builder.Property(e => e.BACResolutionRemarks).HasMaxLength(1500);
        builder.Property(e => e.NOANumber).HasMaxLength(100);
        builder.Property(e => e.AwardedAmount).HasPrecision(18, 2);
        builder.Property(e => e.NOARemarks).HasMaxLength(1500);

        builder.HasOne(e => e.ProcurementProject)
            .WithMany()
            .HasForeignKey(e => e.ProcurementProjectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.CreatedByUser)
            .WithMany()
            .HasForeignKey(e => e.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.PostQualByUser)
            .WithMany()
            .HasForeignKey(e => e.PostQualByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.BACRecommendedByUser)
            .WithMany()
            .HasForeignKey(e => e.BACRecommendedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.AwardedByUser)
            .WithMany()
            .HasForeignKey(e => e.AwardedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(e => e.SupplierBids)
            .WithOne(b => b.ProcurementExecution)
            .HasForeignKey(b => b.ProcurementExecutionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
