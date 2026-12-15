using Drmc.Procurement.Domain.Entities.APP;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Drmc.Procurement.Infrastructure.Persistence.Configurations;

public class APPApprovalConfiguration : IEntityTypeConfiguration<APPApproval>
{
    public void Configure(EntityTypeBuilder<APPApproval> builder)
    {
        builder.ToTable("APPApprovals");
        builder.HasKey(x => x.APPApprovalId);
        builder.Property(x => x.ApprovalStage).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Action).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Remarks).HasMaxLength(2000);
        builder.HasOne(x => x.APP).WithMany(x => x.Approvals).HasForeignKey(x => x.APPId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Approver).WithMany().HasForeignKey(x => x.ApprovedBy).OnDelete(DeleteBehavior.Restrict);
    }
}
