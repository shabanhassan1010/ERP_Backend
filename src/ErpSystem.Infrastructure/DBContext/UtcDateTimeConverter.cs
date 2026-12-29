using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ErpSystem.Infrastructure.DBContext;

// SQL Server keeps a time without saying where. All our times are UTC, so we say it when we read one.
// Then the JSON ends with Z, and the browser shows the time of Cairo. Without it the bell would be 2 or 3 hours wrong.
public class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
{
    public UtcDateTimeConverter()
        : base(toDatabase => toDatabase, fromDatabase => DateTime.SpecifyKind(fromDatabase, DateTimeKind.Utc))
    {
    }
}
