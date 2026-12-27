using ErpSystem.Domain.Models.Workflow;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Workflow;

public class ProjectTypeConfiguration : IEntityTypeConfiguration<ProjectType>
{
    public void Configure(EntityTypeBuilder<ProjectType> entity)
    {
        entity.ToTable("PROJECT_TYPE");
        entity.HasKey(e => e.ProjectTypeId);

        entity.Property(e => e.NameEn).HasMaxLength(100);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.WorkDomain).WithMany(p => p.ProjectTypes)
            .HasForeignKey(e => e.WorkDomainId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_PROJECT_TYPE_WorkDomain");
    }
}
