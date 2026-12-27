using ErpSystem.Domain.Models.Sla;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Sla;

public class TicketEvaluationConfiguration : IEntityTypeConfiguration<TicketEvaluation>
{
    public void Configure(EntityTypeBuilder<TicketEvaluation> entity)
    {
        entity.ToTable("TICKET_EVALUATION", table =>
        {
            table.HasCheckConstraint("CK_TICKET_EVALUATION_Stars", "[Stars] BETWEEN 1 AND 5");
        });
        entity.HasKey(e => e.TicketEvaluationId);

        // One rating per ticket.
        entity.HasIndex(e => e.TicketId, "UQ_TICKET_EVALUATION_TicketId").IsUnique();

        entity.Property(e => e.Comment).HasMaxLength(1000);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.Ticket).WithOne(p => p.Evaluation)
            .HasForeignKey<TicketEvaluation>(e => e.TicketId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TICKET_EVALUATION_Ticket");

        entity.HasOne(e => e.ReasonItem).WithMany()
            .HasForeignKey(e => e.ReasonItemId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TICKET_EVALUATION_ReasonItem");

        entity.HasOne(e => e.Evaluator).WithMany()
            .HasForeignKey(e => e.EvaluatorEmployeeId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TICKET_EVALUATION_Evaluator");
    }
}
