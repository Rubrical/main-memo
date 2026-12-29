using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace MainMemo.Tests;

/// <summary>Conta as consultas que chegam ao banco.</summary>
public class CommandCounter : DbCommandInterceptor
{
    public int Count;

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData data,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellation = default
    )
    {
        Interlocked.Increment(ref Count);
        return ValueTask.FromResult(result);
    }
}
