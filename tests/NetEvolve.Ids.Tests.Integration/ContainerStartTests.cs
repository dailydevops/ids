namespace NetEvolve.Ids.Tests.Integration;

using DotNet.Testcontainers.Containers;

public class ContainerStartTests
{
    private static ContainerNotRunningException Exited(string log) =>
        new("0123456789ab", log, string.Empty, 1, new InvalidOperationException(log));

    [Test]
    public async Task StartAsync_StartsOnce_WhenTheContainerRuns(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var calls = 0;

        await ContainerStart.StartAsync(
            _ =>
            {
                calls++;
                return Task.CompletedTask;
            },
            cancellationToken
        );

        _ = await Assert.That(calls).IsEqualTo(1);
    }

    [Test]
    public async Task StartAsync_StartsASecondContainer_WhenTheFirstExitsWhileStarting(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var calls = 0;

        await ContainerStart.StartAsync(
            _ => ++calls == 1 ? Task.FromException(Exited("first")) : Task.CompletedTask,
            cancellationToken
        );

        _ = await Assert.That(calls).IsEqualTo(2);
    }

    [Test]
    public async Task StartAsync_ReportsTheLogOfBothStarts_WhenTheSecondExitsToo(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var calls = 0;

        var exception = await Assert.ThrowsAsync<AggregateException>(async () =>
            await ContainerStart.StartAsync(
                _ => Task.FromException(Exited($"log of start {++calls}")),
                cancellationToken
            )
        );

        _ = await Assert.That(calls).IsEqualTo(2);
        _ = await Assert.That(exception!.Message).Contains("log of start 1").And.Contains("log of start 2");
    }

    [Test]
    public async Task StartAsync_DoesNotRetry_WhenTheStartFailsForAnotherReason(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var calls = 0;

        _ = await Assert.ThrowsAsync<TimeoutException>(async () =>
            await ContainerStart.StartAsync(
                _ =>
                {
                    calls++;
                    return Task.FromException(new TimeoutException());
                },
                cancellationToken
            )
        );

        _ = await Assert.That(calls).IsEqualTo(1);
    }
}
