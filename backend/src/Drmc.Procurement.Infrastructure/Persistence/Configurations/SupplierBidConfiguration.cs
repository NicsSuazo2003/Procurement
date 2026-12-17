using Drmc.Procurement.Domain.Entities.Procurement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Drmc.Procurement.Infrastructure.Persistence.Configurations;

public class SupplierBidConfiguration : IEntityTypeConfiguration<SupplierBid>
{
    public void Configure(EntityTypeBuilder<SupplierBid> builder)
    {
        builder.ToTable("SupplierBids");
        builder.HasKey(b => b.SupplierBidId);

        builder.Property(b => b.SupplierName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(b => b.SupplierAddress).HasMaxLength(300);
        builder.Property(b => b.SupplierContact).HasMaxLength(150);
        builder.Property(b => b.PhilGEPSRegistrationNo).HasMaxLength(100);
        builder.Property(b => b.QuotedAmount).HasPrecision(18, 2);
        builder.Property(b => b.DisqualificationReason).HasMaxLength(500);
        builder.Property(b => b.Remarks).HasMaxLength(1000);

        builder.HasOne(b => b.ProcurementExecution)
            .WithMany(e => e.SupplierBids)
            .HasForeignKey(b => b.ProcurementExecutionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
