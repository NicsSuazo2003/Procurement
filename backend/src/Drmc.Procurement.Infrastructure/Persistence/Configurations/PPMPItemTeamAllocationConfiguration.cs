using Drmc.Procurement.Domain.Entities.Procurement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Drmc.Procurement.Infrastructure.Persistence.Configurations;

public class PPMPItemTeamAllocationConfiguration
    : IEntityTypeConfiguration<PPMPItemTeamAllocation>
{
    public void Configure(EntityTypeBuilder<PPMPItemTeamAllocation> builder)
    {
        builder.ToTable("PPMPItemTeamAllocations");

        builder.HasKey(allocation => allocation.PPMPItemTeamAllocationId);

        builder.Property(allocation => allocation.Quantity)
            .HasPrecision(18, 2);

        builder.HasOne(allocation => allocation.PPMPItem)
            .WithMany(item => item.TeamAllocations)
            .HasForeignKey(allocation => allocation.PPMPItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(allocation => allocation.Team)
            .WithMany()
            .HasForeignKey(allocation => allocation.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(allocation => new
        {
            allocation.PPMPItemId,
            allocation.TeamId
        }).IsUnique();
    }
}
