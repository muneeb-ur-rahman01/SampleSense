using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace SampleSense.Infrastructure.Persistence;

internal static class DbUpdateExceptionExtensions
{
    /// <summary>SQL Server error 2601/2627: duplicate key in a unique index / constraint.</summary>
    public static bool IsUniqueViolation(this DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };
}
