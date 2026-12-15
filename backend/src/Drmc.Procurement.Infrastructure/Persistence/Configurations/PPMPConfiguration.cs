using Drmc.Procurement.Domain.Entities.Procurement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Drmc.Procurement.Infrastructure.Persistence.Configurations;

public class PPMPConfiguration : IEntityTypeConfiguration<PPMP>
{
    public void Configure(EntityTypeBuilder<PPMP> builder)
    {
        builder.ToTable("PPMPs");

        builder.HasKey(p => p.PPMPId);

        builder.Property(p => p.PPMPReference)
            .HasMaxLength(50)
            .IsRequired();
        builder.Property(p => p.PPMPNumber).HasMaxLength(100);
        builder.Property(p => p.IsAddendum)
            .HasDefaultValue(false)
            .IsRequired();
        builder.Property(p => p.PlanType)
            .HasMaxLength(20)
            .HasDefaultValue("Indicative")
            .IsRequired();
        builder.Property(p => p.PBDCStatus)
            .HasMaxLength(30)
            .HasDefaultValue("Not Submitted")
            .IsRequired();
        builder.Property(p => p.PBDCRecordNumber).HasMaxLength(100);
        builder.Property(p => p.PBDCRemarks).HasMaxLength(2000);
        builder.Property(p => p.ApprovedWFPBudget).HasPrecision(18, 2);

        builder.Property(p => p.PPMPType)
            .HasMaxLength(20)
            .HasDefaultValue(PPMPTypes.Initial)
            .IsRequired();

        builder.HasIndex(p => p.PPMPReference)
            .IsUnique();

        builder.Property(p => p.Status)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(p => p.EstimatedBudget)
            .HasPrecision(18, 2);

        builder.Property(p => p.CreatedAt)
            .IsRequired();

        builder.HasOne(p => p.Department)
            .WithMany()
            .HasForeignKey(p => p.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.PlanningYear)
            .WithMany()
            .HasForeignKey(p => p.PlanningYearId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Creator)
            .WithMany()
            .HasForeignKey(p => p.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);

        // ---- Optimisation indexes ----

        // Composite index for GetAllAsync(departmentId) and list views
        // that combine a department filter with a status filter.
        builder.HasIndex(p => new { p.DepartmentId, p.Status });

        builder.HasIndex(p => new { p.DepartmentId, p.PlanningYearId })
            .IsUnique()
            .HasFilter("[PPMPType] = 'Initial'");

        // Filtered index for the two sidebar badge queries.
        // 99% of PPMPs are in other statuses (Reviewed, Included in APP,
        // Draft), so this index stays small (~KB) even at 10,000 rows.
        builder.HasIndex(p => p.Status)
            .HasFilter(
                "[Status] IN ('For Unit Head Approval', 'Approved by Unit Head')");

        // FK indexes — not created automatically by EF Core.
        builder.HasIndex(p => p.PlanningYearId);
        builder.HasIndex(p => p.CreatedBy);
    }
}