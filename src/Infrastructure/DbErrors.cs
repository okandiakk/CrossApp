using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

internal static class DbErrors
{
    // SQLITE_CONSTRAINT (19): порушено UNIQUE, FOREIGN KEY або NOT NULL
    public static bool IsConstraintViolation(DbUpdateException ex) =>
        ex.InnerException is SqliteException { SqliteErrorCode: 19 };
}