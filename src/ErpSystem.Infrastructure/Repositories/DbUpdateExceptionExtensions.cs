using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ErpSystem.Infrastructure.Repositories;

public static class DbUpdateExceptionExtensions
{
    // The two numbers that SQL Server uses when a unique index or a unique key refuses a row.
    public static bool IsDuplicate(this DbUpdateException exception)
    {
        return exception.InnerException is SqlException { Number: 2601 or 2627 };
    }
}
