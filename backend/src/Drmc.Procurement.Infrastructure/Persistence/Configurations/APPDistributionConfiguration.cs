using Drmc.Procurement.Domain.Entities.APP;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Drmc.Procurement.Infrastructure.Persistence.Configurations;

public class APPDistributionConfiguration : IEntityTypeConfiguration<APPDistribution>
{
    public void Configure(EntityTypeBuilder<APPDistribution> builder)
    {
        builder.ToTable("APPDistributions");
        builder.HasKey(x => x.APPDistributionId);
        builder.Property(x => x.RecipientUnit).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Remarks).HasMaxLength(2000);
        builder.HasOne(x => x.APP).WithMany(x => x.Distributions).HasForeignKey(x => x.APPId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Distributor).WithMany().HasForeignKey(x => x.DistributedBy).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Acknowledger).WithMany().HasForeignKey(x => x.AcknowledgedBy).OnDelete(DeleteBehavior.Restrict);
    }
}
