namespace NetEvolve.Ids.Tests.Unit;

using Microsoft.CodeAnalysis.CSharp;

public class GuidBackingTypeTests
{
    [Test]
    public async Task New_ReturnsVersion7ValuesThatSortByCreationTime(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = Load(
            "[Id<System.Guid>] public partial struct OrderId;",
            cancellationToken,
            new CSharpParseOptions(preprocessorSymbols: ["NET9_0_OR_GREATER"])
        );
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

    [Test]
    public async Task New_WithoutNet9Symbol_UsesNewGuid(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // The generated source is parsed with the consumer's preprocessor symbols: no NET9_0_OR_GREATER is a .NET 8 target.
        var id = Load(
            "[Id<System.Guid>] public partial struct OrderId;",
            cancellationToken,
            new CSharpParseOptions(preprocessorSymbols: ["NET8_0"])
        );

        var created = (Guid)
            id.GetProperty("Value")!.GetValue(id.GetMethod("New", Type.EmptyTypes)!.Invoke(null, null))!;

        _ = await Assert.That(created.Version).IsEqualTo(4);
    }

    [Test]
    public async Task New_WithNet9Symbol_UsesVersion7(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = Load(
            "[Id<System.Guid>] public partial struct OrderId;",
            cancellationToken,
            new CSharpParseOptions(preprocessorSymbols: ["NET9_0_OR_GREATER"])
        );

        var created = (Guid)
            id.GetProperty("Value")!.GetValue(id.GetMethod("New", Type.EmptyTypes)!.Invoke(null, null))!;

        _ = await Assert.That(created.Version).IsEqualTo(7);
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

    private static Type Load(
        string source,
        CancellationToken cancellationToken,
        CSharpParseOptions? parseOptions = null
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer" + Guid.NewGuid().ToString("N"),
            "using NetEvolve.Ids;\n" + source,
            cancellationToken: cancellationToken
        );
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken, parseOptions);
        return GeneratorHarness.Load(updated).GetType("OrderId", throwOnError: true)!;
    }
}
