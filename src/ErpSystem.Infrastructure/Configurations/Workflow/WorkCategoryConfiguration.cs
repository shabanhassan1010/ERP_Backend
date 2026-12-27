using ErpSystem.Domain.Models.Workflow;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Workflow;

public class WorkCategoryConfiguration : IEntityTypeConfiguration<WorkCategory>
{
    public void Configure(EntityTypeBuilder<WorkCategory> entity)
    {
        #region Table
        entity.ToTable("WORK_CATEGORY");
        entity.HasKey(e => e.CategoryId);

        // Other tables point at these columns together, not only at the id.
        entity.HasAlternateKey(e => new { e.CategoryId, e.WorkDomainId }).HasName("AK_WORK_CATEGORY_Category_WorkDomain");
        #endregion

        #region Columns
        entity.Property(e => e.NameEn).HasMaxLength(150);
        entity.Property(e => e.NameAr).HasMaxLength(150);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
        #endregion

        #region Relations
        entity.HasOne(e => e.WorkDomain).WithMany(p => p.Categories)
            .HasForeignKey(e => e.WorkDomainId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_CATEGORY_WorkDomain");

        entity.HasOne(e => e.ParentCategory).WithMany(p => p.SubCategories)
            .HasForeignKey(e => e.ParentCategoryId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_CATEGORY_ParentCategory");

        entity.HasOne(e => e.DefaultTeam).WithMany()
            .HasForeignKey(e => e.DefaultTeamId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_CATEGORY_DefaultTeam");

        entity.HasOne(e => e.DefaultPriority).WithMany()
            .HasForeignKey(e => e.DefaultPriorityId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_CATEGORY_DefaultPriority");

        entity.HasOne(e => e.SlaPolicy).WithMany()
            .HasForeignKey(e => e.SlaPolicyId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_CATEGORY_SlaPolicy");
        #endregion
    }
}
