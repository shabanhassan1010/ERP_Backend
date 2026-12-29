using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ErpSystem.Infrastructure.Repositories;

public static class DbUpdateExceptionExtensions
{
    // The two numbers that SQL Server uses when a unique index or a unique key refuses a row.
    public static bool IsDuplicate(this SqlException exception)
    {
        return exception.Number is 2601 or 2627;
    }

    // SaveChanges wraps the error of SQL Server in its own. ExecuteUpdate does not.
    public static bool IsDuplicate(this DbUpdateException exception)
    {
        return exception.InnerException is SqlException sqlException && sqlException.IsDuplicate();
    }
}
