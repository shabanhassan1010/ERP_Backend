using ErpSystem.Domain.Models.WorkItems;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.WorkItems;

public class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> entity)
    {
        #region Table and checks
        entity.ToTable("PROJECT", table =>
        {
            table.HasCheckConstraint("CK_PROJECT_ItemKind", "[ItemKind] = 3");
        });
        entity.HasKey(e => e.WorkItemId);
        #endregion

        #region Indexes
        // One project per ticket.
        entity.HasIndex(e => e.SourceTicketId, "UX_PROJECT_SourceTicketId")
            .IsUnique()
            .HasFilter("[SourceTicketId] IS NOT NULL");
        #endregion

        #region Columns
        entity.Property(e => e.WorkItemId).ValueGeneratedNever();   // the id of its parent row
        entity.Property(e => e.ProgressPercent).HasPrecision(5, 2);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
        #endregion

        #region Relations
        // One to one with the header. ItemKind is part of the key, so a project can't sit on the header of a ticket.
        entity.HasOne(e => e.WorkItem).WithOne(p => p.Project)
            .HasForeignKey<Project>(e => new { e.WorkItemId, e.ItemKind })
            .HasPrincipalKey<WorkItem>(p => new { p.WorkItemId, p.ItemKind })
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_PROJECT_WorkItem");

        entity.HasOne(e => e.ProjectType).WithMany()
            .HasForeignKey(e => e.ProjectTypeId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_PROJECT_ProjectType");

        entity.HasOne(e => e.OwnerDepartment).WithMany()
            .HasForeignKey(e => e.OwnerDepartmentId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_PROJECT_OwnerDepartment");

        entity.HasOne(e => e.ProjectManager).WithMany()
            .HasForeignKey(e => e.ProjectManagerEmployeeId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_PROJECT_ProjectManager");

        entity.HasOne(e => e.SourceTicket).WithMany()
            .HasForeignKey(e => e.SourceTicketId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_PROJECT_SourceTicket");

        entity.HasOne(e => e.ServiceRecipient).WithMany()
            .HasForeignKey(e => e.ServiceRecipientId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_PROJECT_ServiceRecipient");
        #endregion
    }
}
