using ErpSystem.Domain.Models.WorkItems;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.WorkItems;

public class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> entity)
    {
        #region Table and checks
        entity.ToTable("TICKET", table =>
        {
            table.HasCheckConstraint("CK_TICKET_ItemKind", "[ItemKind] = 1");
        });
        entity.HasKey(e => e.WorkItemId);
        #endregion

        #region Indexes
        // For the lists: the tickets of a team, and of one person in it.
        entity.HasIndex(e => new { e.ResponsibleTeamId, e.AccountableEmployeeId }, "IX_TICKET_Team_Person");
        #endregion

        #region Columns
        entity.Property(e => e.WorkItemId).ValueGeneratedNever();   // the id of its parent row
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
        #endregion

        #region Relations
        // One to one with the header, on three columns: a ticket and its header are always the same kind and domain.
        entity.HasOne(e => e.WorkItem).WithOne(p => p.Ticket)
            .HasForeignKey<Ticket>(e => new { e.WorkItemId, e.ItemKind, e.WorkDomainId })
            .HasPrincipalKey<WorkItem>(p => new { p.WorkItemId, p.ItemKind, p.WorkDomainId })
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TICKET_WorkItem");

        entity.HasOne(e => e.WorkDomain).WithMany()
            .HasForeignKey(e => e.WorkDomainId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TICKET_WorkDomain");

        // With the domain, so an IT ticket can't get a type or a category of HR.
        entity.HasOne(e => e.TicketType).WithMany()
            .HasForeignKey(e => new { e.TicketTypeId, e.WorkDomainId })
            .HasPrincipalKey(p => new { p.TicketTypeId, p.WorkDomainId })
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TICKET_TicketType");

        entity.HasOne(e => e.Category).WithMany()
            .HasForeignKey(e => new { e.CategoryId, e.WorkDomainId })
            .HasPrincipalKey(p => new { p.CategoryId, p.WorkDomainId })
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TICKET_Category");

        entity.HasOne(e => e.Requester).WithMany()
            .HasForeignKey(e => e.RequesterEmployeeId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TICKET_Requester");

        entity.HasOne(e => e.RequesterDepartment).WithMany()
            .HasForeignKey(e => e.RequesterDepartmentId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TICKET_RequesterDepartment");

        entity.HasOne(e => e.RequesterCompany).WithMany()
            .HasForeignKey(e => e.RequesterCompanyId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TICKET_RequesterCompany");

        entity.HasOne(e => e.ServiceRecipient).WithMany()
            .HasForeignKey(e => e.ServiceRecipientId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TICKET_ServiceRecipient");

        entity.HasOne(e => e.ResponsibleTeam).WithMany()
            .HasForeignKey(e => e.ResponsibleTeamId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TICKET_ResponsibleTeam");

        entity.HasOne(e => e.AccountableEmployee).WithMany()
            .HasForeignKey(e => e.AccountableEmployeeId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TICKET_AccountableEmployee");
        #endregion
    }
}
