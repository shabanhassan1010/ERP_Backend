using ErpSystem.Domain.Models.Workflow;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Workflow;

public class TicketTypeConfiguration : IEntityTypeConfiguration<TicketType>
{
    public void Configure(EntityTypeBuilder<TicketType> entity)
    {
        entity.ToTable("TICKET_TYPE");
        entity.HasKey(e => e.TicketTypeId);

        // Other tables point at these columns together, not only at the id.
        entity.HasAlternateKey(e => new { e.TicketTypeId, e.WorkDomainId }).HasName("AK_TICKET_TYPE_TicketType_WorkDomain");

        entity.Property(e => e.Code).HasMaxLength(20).IsUnicode(false);
        entity.Property(e => e.NameEn).HasMaxLength(100);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.WorkDomain).WithMany(p => p.TicketTypes)
            .HasForeignKey(e => e.WorkDomainId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TICKET_TYPE_WorkDomain");
    }
}
