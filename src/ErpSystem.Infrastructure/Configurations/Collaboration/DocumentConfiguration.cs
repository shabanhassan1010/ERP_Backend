using ErpSystem.Domain.Models.Collaboration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Collaboration;

public class DocumentConfiguration : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> entity)
    {
        entity.ToTable("DOCUMENT");
        entity.HasKey(e => e.DocumentId);

        entity.Property(e => e.FileName).HasMaxLength(260);
        entity.Property(e => e.StoragePath).HasMaxLength(500).IsUnicode(false);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
    }
}
