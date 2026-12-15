using Drmc.Procurement.Domain.Entities.Procurement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Drmc.Procurement.Infrastructure.Persistence.Configurations;

public class ProcurementProjectPurchaseRequestConfiguration
    : IEntityTypeConfiguration<ProcurementProjectPurchaseRequest>
{
    public void Configure(EntityTypeBuilder<ProcurementProjectPurchaseRequest> builder)
    {
        builder.ToTable("ProcurementProjectPurchaseRequests");
        builder.HasKey(x => x.ProcurementProjectPurchaseRequestId);

        builder.HasIndex(x => new { x.ProcurementProjectId, x.PurchaseRequestId })
            .IsUnique();

        builder.HasOne(x => x.ProcurementProject)
            .WithMany(p => p.LinkedPurchaseRequests)
            .HasForeignKey(x => x.ProcurementProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.PurchaseRequest)
            .WithMany()
            .HasForeignKey(x => x.PurchaseRequestId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
