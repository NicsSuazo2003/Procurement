using Drmc.Procurement.Domain.Entities.Planning;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Drmc.Procurement.Infrastructure.Persistence.Configurations;

public class PlanningOptionConfiguration : IEntityTypeConfiguration<PlanningOption>
{
    public void Configure(EntityTypeBuilder<PlanningOption> builder)
    {
        builder.ToTable("PlanningOptions");

        builder.HasKey(o => o.PlanningOptionId);

        builder.Property(o => o.OptionType)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(o => o.Value)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(o => o.IsActive)
            .HasDefaultValue(true);

        builder.HasIndex(o => new { o.OptionType, o.Value })
            .IsUnique();
    }
}
