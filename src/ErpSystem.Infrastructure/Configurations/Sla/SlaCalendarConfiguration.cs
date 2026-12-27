using ErpSystem.Domain.Models.Sla;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Sla;

public class SlaCalendarConfiguration : IEntityTypeConfiguration<SlaCalendar>
{
    public void Configure(EntityTypeBuilder<SlaCalendar> entity)
    {
        entity.ToTable("SLA_CALENDAR");
        entity.HasKey(e => e.CalendarId);

        entity.Property(e => e.Name).HasMaxLength(100);
        entity.Property(e => e.WorkingDays).HasMaxLength(30).IsUnicode(false);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
    }
}
