using Drmc.Procurement.Domain.Entities.Procurement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Drmc.Procurement.Infrastructure.Persistence.Configurations;

public class PurchaseRequestItemConfiguration : IEntityTypeConfiguration<PurchaseRequestItem>
{
    public void Configure(EntityTypeBuilder<PurchaseRequestItem> builder)
    {
        builder.ToTable("PurchaseRequestItems");

        builder.HasKey(i => i.PurchaseRequestItemId);

        builder.Property(i => i.StockNo)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(i => i.Unit)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(i => i.ItemDescription)
            .HasMaxLength(2000)
            .IsRequired();

        builder.Property(i => i.ModeOfProcurement)
            .HasMaxLength(150);

        builder.Property(i => i.Quantity)
            .HasPrecision(18, 2);

        builder.Property(i => i.EstimatedUnitCost)
            .HasPrecision(18, 2);

        builder.Property(i => i.EstimatedTotalCost)
            .HasPrecision(18, 2);

        builder.HasOne(i => i.PurchaseRequest)
            .WithMany(pr => pr.Items)
            .HasForeignKey(i => i.PurchaseRequestId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(i => i.APPItem)
            .WithMany()
            .HasForeignKey(i => i.APPItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
