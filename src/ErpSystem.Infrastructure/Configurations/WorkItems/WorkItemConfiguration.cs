using ErpSystem.Domain.Models.WorkItems;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.WorkItems;

public class WorkItemConfiguration : IEntityTypeConfiguration<WorkItem>
{
    public void Configure(EntityTypeBuilder<WorkItem> entity)
    {
        #region Table
        entity.ToTable("WORK_ITEM");
        entity.HasKey(e => e.WorkItemId);

        // Other tables point at these columns together, not only at the id.
        entity.HasAlternateKey(e => new { e.WorkItemId, e.ItemKind }).HasName("AK_WORK_ITEM_WorkItem_ItemKind");
        entity.HasAlternateKey(e => new { e.WorkItemId, e.ItemKind, e.WorkDomainId }).HasName("AK_WORK_ITEM_WorkItem_ItemKind_WorkDomain");
        #endregion

        #region Indexes
        entity.HasIndex(e => e.ReferenceNo, "UQ_WORK_ITEM_ReferenceNo").IsUnique();

        // For the lists: the open items of a department.
        entity.HasIndex(e => new { e.StatusCategoryId, e.WorkDomainId }, "IX_WORK_ITEM_Category_Domain");
        #endregion

        #region Columns
        entity.Property(e => e.ReferenceNo).HasMaxLength(30).IsUnicode(false);
        entity.Property(e => e.Title).HasMaxLength(250);
        entity.Property(e => e.RowVersion).IsRowVersion();
        entity.Ignore(e => e.CreatedBy);   // CreatedByUserId says it here
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
        #endregion

        #region Relations
        entity.HasOne(e => e.WorkDomain).WithMany()
            .HasForeignKey(e => e.WorkDomainId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_ITEM_WorkDomain");

        // Four columns, so an IT ticket can only get a ticket status of IT, with the right category.
        entity.HasOne(e => e.Status).WithMany()
            .HasForeignKey(e => new { e.StatusId, e.StatusCategoryId, e.WorkDomainId, e.ItemKind })
            .HasPrincipalKey(p => new { p.StatusId, p.StatusCategoryId, p.WorkDomainId, p.ItemKind })
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_ITEM_Status");

        entity.HasOne(e => e.StatusCategory).WithMany()
            .HasForeignKey(e => e.StatusCategoryId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_ITEM_StatusCategory");

        // Two columns, so an item can only get a priority of its own domain.
        entity.HasOne(e => e.Priority).WithMany()
            .HasForeignKey(e => new { e.PriorityId, e.WorkDomainId })
            .HasPrincipalKey(p => new { p.PriorityId, p.WorkDomainId })
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_ITEM_Priority");

        entity.HasOne(e => e.CreatedByUser).WithMany()
            .HasForeignKey(e => e.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_ITEM_CreatedByUser");
        #endregion
    }
}
