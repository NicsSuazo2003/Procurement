using Drmc.Procurement.Domain.Entities.Procurement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Drmc.Procurement.Infrastructure.Persistence.Configurations;

public class PPMPDocumentConfiguration : IEntityTypeConfiguration<PPMPDocument>
{
    public void Configure(EntityTypeBuilder<PPMPDocument> builder)
    {
        builder.ToTable("PPMPDocuments");

        builder.HasKey(x => x.PPMPDocumentId);

        builder.HasIndex(x => x.PPMPId);

        builder.Property(x => x.DocumentType).HasMaxLength(120).IsRequired();
        builder.Property(x => x.FileName).HasMaxLength(260).IsRequired();
        builder.Property(x => x.StoredFileName).HasMaxLength(120).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Remarks).HasMaxLength(500);

        builder.HasOne(x => x.PPMP)
            .WithMany(p => p.Documents)
            .HasForeignKey(x => x.PPMPId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.PPMPItem)
            .WithMany()
            .HasForeignKey(x => x.PPMPItemId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.Uploader)
            .WithMany()
            .HasForeignKey(x => x.UploadedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
