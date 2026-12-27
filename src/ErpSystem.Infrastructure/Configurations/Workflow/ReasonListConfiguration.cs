using ErpSystem.Domain.Models.Workflow;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Workflow;

public class ReasonListConfiguration : IEntityTypeConfiguration<ReasonList>
{
    public void Configure(EntityTypeBuilder<ReasonList> entity)
    {
        entity.ToTable("REASON_LIST");
        entity.HasKey(e => e.ReasonListId);

        entity.Property(e => e.Purpose).HasMaxLength(20).IsUnicode(false);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.WorkDomain).WithMany(p => p.ReasonLists)
            .HasForeignKey(e => e.WorkDomainId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_REASON_LIST_WorkDomain");
    }
}
