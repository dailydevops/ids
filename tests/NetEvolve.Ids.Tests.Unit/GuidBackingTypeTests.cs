namespace NetEvolve.Ids.Tests.Unit;

public class GuidBackingTypeTests
{
    [Test]
    public async Task New_ReturnsVersion7ValuesThatSortByCreationTime(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = Load("[Id<System.Guid>] public partial struct OrderId;", cancellationToken);
        var create = id.GetMethod("New", Type.EmptyTypes)!;
        var value = id.GetProperty("Value")!;

        Guid Create() => (Guid)value.GetValue(create.Invoke(null, null))!;

        // Guid.CreateVersion7 only orders by millisecond; values within one millisecond carry random bits.
        var burst = Enumerable.Range(0, 1000).Select(_ => Create()).ToList();
        await Task.Delay(50, cancellationToken);
        var later = Create();

        var timestamps = burst.Select(Timestamp).ToList();
        _ = await Assert.That(burst.Append(later).All(g => g.Version == 7)).IsTrue();
        _ = await Assert.That(timestamps).IsInOrder();
        _ = await Assert.That(Timestamp(later) > timestamps[^1]).IsTrue();
        _ = await Assert.That(burst.All(g => g.CompareTo(later) < 0)).IsTrue();
    }

    private static long Timestamp(Guid guid)
    {
        Span<byte> bytes = stackalloc byte[16];
        _ = guid.TryWriteBytes(bytes, bigEndian: true, out _);
        return (long)System.Buffers.Binary.BinaryPrimitives.ReadUInt64BigEndian(bytes) >> 16;
    }

    [Test]
    public async Task Empty_MapsToGuidEmpty(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = Load("[Id<System.Guid>] public partial struct OrderId;", cancellationToken);
        var empty = id.GetProperty("Empty")!.GetValue(null);

        _ = await Assert.That(id.GetProperty("Value")!.GetValue(empty)).IsEqualTo(Guid.Empty);
    }

    [Test]
    [Arguments("byte")]
    [Arguments("int")]
    [Arguments("long")]
    [Arguments("ulong")]
    public async Task New_IntegerBacking_IsNotExposed(string backing, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = Load($"[Id<{backing}>] public partial struct OrderId;", cancellationToken);

        _ = await Assert.That(id.GetMethod("New")).IsNull();
    }

    [Test]
    public async Task New_DeclaredByUser_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = Load(
            "[Id<System.Guid>] public partial struct OrderId { public static OrderId New() => default; }",
            cancellationToken
        );
        var created = id.GetMethod("New", Type.EmptyTypes)!.Invoke(null, null);

        _ = await Assert.That(id.GetMethods().Count(m => m.Name == "New")).IsEqualTo(1);
        _ = await Assert.That(id.GetProperty("Value")!.GetValue(created)).IsEqualTo(Guid.Empty);
    }

    private static Type Load(string source, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer" + Guid.NewGuid().ToString("N"),
            "using NetEvolve.Ids;\n" + source,
            cancellationToken: cancellationToken
        );
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);
        return GeneratorHarness.Load(updated).GetType("OrderId", throwOnError: true)!;
    }
}
