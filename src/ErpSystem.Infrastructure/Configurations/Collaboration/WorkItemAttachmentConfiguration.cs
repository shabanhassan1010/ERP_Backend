using ErpSystem.Domain.Models.Collaboration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Collaboration;

public class WorkItemAttachmentConfiguration : IEntityTypeConfiguration<WorkItemAttachment>
{
    public void Configure(EntityTypeBuilder<WorkItemAttachment> entity)
    {
        #region Table
        entity.ToTable("WORK_ITEM_ATTACHMENT");
        entity.HasKey(e => e.AttachmentId);
        #endregion

        #region Columns
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
        #endregion

        #region Relations
        entity.HasOne(e => e.WorkItem).WithMany(p => p.Attachments)
            .HasForeignKey(e => e.WorkItemId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_ITEM_ATTACHMENT_WorkItem");

        entity.HasOne(e => e.Comment).WithMany(p => p.Attachments)
            .HasForeignKey(e => e.CommentId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_ITEM_ATTACHMENT_Comment");

        entity.HasOne(e => e.Document).WithMany()
            .HasForeignKey(e => e.DocumentId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_ITEM_ATTACHMENT_Document");

        entity.HasOne(e => e.UploadedByEmployee).WithMany()
            .HasForeignKey(e => e.UploadedBy)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_ITEM_ATTACHMENT_UploadedByEmployee");
        #endregion
    }
}
