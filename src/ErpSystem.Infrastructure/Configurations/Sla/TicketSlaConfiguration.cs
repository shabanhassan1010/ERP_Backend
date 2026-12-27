using ErpSystem.Domain.Models.Sla;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Sla;

public class TicketSlaConfiguration : IEntityTypeConfiguration<TicketSla>
{
    public void Configure(EntityTypeBuilder<TicketSla> entity)
    {
        entity.ToTable("TICKET_SLA");
        entity.HasKey(e => e.TicketId);

        // The worker reads only the clocks that still run.
        entity.HasIndex(e => e.ResolutionDueAt, "IX_TICKET_SLA_Running").HasFilter("[StoppedAt] IS NULL");

        entity.Property(e => e.TicketId).ValueGeneratedNever();   // the id of its parent row
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.Ticket).WithOne(p => p.Sla)
            .HasForeignKey<TicketSla>(e => e.TicketId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TICKET_SLA_Ticket");

        entity.HasOne(e => e.SlaPolicy).WithMany()
            .HasForeignKey(e => e.SlaPolicyId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TICKET_SLA_SlaPolicy");

        entity.HasOne(e => e.Calendar).WithMany()
            .HasForeignKey(e => e.CalendarId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TICKET_SLA_Calendar");
    }
}
