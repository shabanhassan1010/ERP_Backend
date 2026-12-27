using ErpSystem.Domain.Models.Sla;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Sla;

public class SlaCalendarHolidayConfiguration : IEntityTypeConfiguration<SlaCalendarHoliday>
{
    public void Configure(EntityTypeBuilder<SlaCalendarHoliday> entity)
    {
        entity.ToTable("SLA_CALENDAR_HOLIDAY");
        entity.HasKey(e => new { e.CalendarId, e.HolidayDate });

        entity.Property(e => e.Name).HasMaxLength(100);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.Calendar).WithMany(p => p.Holidays)
            .HasForeignKey(e => e.CalendarId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_SLA_CALENDAR_HOLIDAY_Calendar");
    }
}
