using Drmc.Procurement.Domain.Entities.Procurement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Drmc.Procurement.Infrastructure.Persistence.Configurations;

public class PPMPItemConfiguration : IEntityTypeConfiguration<PPMPItem>
{
    public void Configure(EntityTypeBuilder<PPMPItem> builder)
    {
        builder.ToTable("PPMPItems");

        builder.HasKey(i => i.PPMPItemId);

        // Internal/catalogue information
        builder.Property(i => i.ItemCode)
            .HasMaxLength(100);

        builder.Property(i => i.ItemDescription)
            .HasMaxLength(2000)
            .IsRequired();

        builder.Property(i => i.ItemType)
            .HasMaxLength(100);

        builder.Property(i => i.Unit)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(i => i.Specifications)
            .HasMaxLength(1000);

        // Official PPMP form fields
        builder.Property(i => i.GeneralDescriptionAndObjective)
            .HasMaxLength(2000)
            .IsRequired();

        builder.Property(i => i.ProjectType)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(i => i.PreProcurementConference)
            .IsRequired();
        builder.Property(i => i.RecommendedProcurementMode).HasMaxLength(100);
        builder.Property(i => i.PreProcurementConferenceMonth).HasMaxLength(20);
        builder.Property(i => i.ProcurementStartMonth).HasMaxLength(20);
        builder.Property(i => i.ProcurementEndMonth).HasMaxLength(20);
        builder.Property(i => i.ExpectedDeliveryPeriod).HasMaxLength(100);
        builder.Property(i => i.FundSource).HasMaxLength(100);
        builder.Property(i => i.SupportingDocuments).HasMaxLength(2000);
        builder.Property(i => i.Remarks).HasMaxLength(2000);

        builder.Property(i => i.RecommendedModeOfProcurement)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(i => i.StartOfProcurementActivity)
            .HasMaxLength(7)
            .IsRequired();

        builder.Property(i => i.EndOfProcurementActivity)
            .HasMaxLength(7)
            .IsRequired();

        builder.Property(i => i.ExpectedDeliveryImplementationPeriod)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(i => i.SourceOfFunds)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(i => i.AttachedSupportingDocuments)
            .HasMaxLength(500)
            .IsRequired();

        // Quantity and ABC
        builder.Property(i => i.Quantity)
            .HasPrecision(18, 2);

        builder.Property(i => i.UnitPrice)
            .HasPrecision(18, 2);

        builder.Property(i => i.EstimatedBudget)
            .HasPrecision(18, 2);

        builder.HasOne(i => i.Team)
            .WithMany()
            .HasForeignKey(i => i.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        // PPMP relationship
        builder.HasOne(i => i.PPMP)
            .WithMany(p => p.Items)
            .HasForeignKey(i => i.PPMPId)
            .OnDelete(DeleteBehavior.Restrict);

        // Catalogue item relationship
        builder.HasOne(i => i.Item)
            .WithMany()
            .HasForeignKey(i => i.ItemId)
            .OnDelete(DeleteBehavior.Restrict);

        // Procurement category relationship
        builder.HasOne(i => i.Category)
            .WithMany()
            .HasForeignKey(i => i.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // ---- Optimisation indexes ----

        // Parent lookup — used by GetAllAsync's Items.Count() subquery
        // and by GetByIdAsync / GetChangeHistoryAsync.
        builder.HasIndex(i => i.PPMPId);

        // Category-grouping on the details page.
        builder.HasIndex(i => new { i.PPMPId, i.CategoryId });

        // FK indexes.
        builder.HasIndex(i => i.ItemId);
        builder.HasIndex(i => i.CategoryId);
    }
}