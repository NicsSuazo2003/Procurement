
using Drmc.Procurement.Domain.Entities.APP;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Drmc.Procurement.Infrastructure.Persistence.Configurations;

public class APPConfiguration : IEntityTypeConfiguration<APP>
{
    public void Configure(EntityTypeBuilder<APP> builder)
    {
        builder.ToTable("APPs");

        builder.HasKey(a => a.APPId);

        builder.Property(a => a.APPReference)
            .HasMaxLength(50)
            .IsRequired();

        builder.HasIndex(a => a.APPReference)
            .IsUnique();

        builder.Property(a => a.Status)
            .HasMaxLength(50)
            .IsRequired();
        builder.Property(a => a.APPType)
            .HasMaxLength(30)
            .HasDefaultValue("Indicative")
            .IsRequired();
        builder.Property(a => a.RevisedReason).HasMaxLength(2000);
        builder.Property(a => a.PostingReference).HasMaxLength(300);

        builder.Property(a => a.RevisionNo)
            .IsRequired();

        builder.Property(a => a.CreatedAt)
            .IsRequired();

        builder.HasOne(a => a.PlanningYear)
            .WithMany()
            .HasForeignKey(a => a.PlanningYearId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Creator)
            .WithMany()
            .HasForeignKey(a => a.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.PreparedByUser)
            .WithMany()
            .HasForeignKey(a => a.PreparedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.CAORecommendedByUser)
            .WithMany()
            .HasForeignKey(a => a.CAORecommendedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.RecommendedByUser)
            .WithMany()
            .HasForeignKey(a => a.RecommendedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.ApprovedByUser)
            .WithMany()
            .HasForeignKey(a => a.ApprovedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
