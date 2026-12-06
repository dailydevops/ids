namespace NetEvolve.Ids.Tests.Integration;

/// <summary>Runs an async factory once, however many tests ask for the value at the same time.</summary>
internal sealed class AsyncOnce<T>(Func<CancellationToken, Task<T>> factory)
{
    private readonly Lock _gate = new();
    private Task<T>? _task;

    public async Task<T> GetAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Task<T> task;
        lock (_gate)
        {
            task = _task ??= factory(CancellationToken.None);
        }

        return await task.WaitAsync(cancellationToken);
    }
}
