namespace NetEvolve.Ids.Tests.Integration;

using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Testcontainers.MsSql;
using Testcontainers.PostgreSql;

internal sealed class CommandRecorder : DbCommandInterceptor
{
    public List<ExecutedCommand> Commands { get; } = [];

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        Commands.Add(
            new ExecutedCommand(
                command.CommandText,
                [.. command.Parameters.Cast<DbParameter>().Select(p => p.Value is DBNull ? null : p.Value)]
            )
        );
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }
}
