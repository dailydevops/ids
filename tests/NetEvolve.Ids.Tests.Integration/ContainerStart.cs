namespace NetEvolve.Ids.Tests.Integration;

using DotNet.Testcontainers.Containers;

/// <summary>
/// Starts a container a second time when the first one exits while it starts. The SQL Server 2025 image crashes
/// right after the start now and then (microsoft/mssql-docker#974, #977); the fix is announced for CU12.
/// Remove this retry once mcr.microsoft.com/mssql/server publishes a 2025 CU12 tag. Only that
/// exit is retried, once. A second exit fails with both container logs, which the exception carries.
/// </summary>
internal static class ContainerStart
{
    public static async Task StartAsync(Func<CancellationToken, Task> attempt, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            await attempt(cancellationToken);
        }
        catch (ContainerNotRunningException first)
        {
            try
            {
                await attempt(cancellationToken);
            }
            catch (ContainerNotRunningException second)
            {
                throw new AggregateException("The container exited on both starts.", first, second);
            }
        }
    }
}
