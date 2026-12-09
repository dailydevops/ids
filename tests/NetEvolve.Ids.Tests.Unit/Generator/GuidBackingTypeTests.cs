namespace NetEvolve.Ids.Tests.Unit.Generator;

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

    private const string ProbeSource = """
        [Id<System.Guid>] public partial struct OrderId;
        public static class Probe
        {
            public static bool Try(byte[] utf8, out System.Guid value)
            {
                var ok = OrderId.TryParse((System.ReadOnlySpan<byte>)utf8, null, out var id);
                value = id.Value;
                return ok;
            }

            public static System.Guid Parse(byte[] utf8) => OrderId.Parse((System.ReadOnlySpan<byte>)utf8, null).Value;
        }
        """;

    // Synthetic UTF-8 inputs: valid, braces, empty, invalid text, invalid UTF-8, non-ASCII, and over-long (beyond any Guid format).
    public static IEnumerable<Func<byte[]>> Utf8Inputs() =>
        [
            () => "3f2504e0-4f89-11d3-9a0c-0305e82c3301"u8.ToArray(),
            () => "{3f2504e0-4f89-11d3-9a0c-0305e82c3301}"u8.ToArray(),
            () => "3f2504e04f8911d39a0c0305e82c3301"u8.ToArray(),
            () => [],
            () => "not-a-guid"u8.ToArray(),
            () => [0xFF, 0xFE, 0x41],
            () => System.Text.Encoding.UTF8.GetBytes("3f2504e0-4f89-11d3-9a0c-0305e82c33é"),
            () => System.Text.Encoding.UTF8.GetBytes(new string('a', 300)),
            () => System.Text.Encoding.UTF8.GetBytes(new string('a', 100_000)),
        ];

    [Test]
    [MethodDataSource(nameof(Utf8Inputs))]
    public async Task ParseUtf8_WithoutNet10Symbol_MatchesDirectOverload(
        byte[] input,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var fallback = Load(
            ProbeSource,
            cancellationToken,
            new CSharpParseOptions(preprocessorSymbols: ["NET9_0_OR_GREATER"]),
            "Probe"
        );
        var direct = Load(
            ProbeSource,
            cancellationToken,
            new CSharpParseOptions(preprocessorSymbols: ["NET10_0_OR_GREATER"]),
            "Probe"
        );

        var expected = Outcome(direct, input);
        var actual = Outcome(fallback, input);

        _ = await Assert.That(actual).IsEqualTo(expected);
    }

    // The fallback transcodes into a 256 char buffer: a valid Guid padded with whitespace is accepted up to 256 bytes and rejected beyond.
    [Test]
    [Arguments(256, true)]
    [Arguments(257, false)]
    public async Task ParseUtf8_WithoutNet10Symbol_PaddedGuid_IsBoundedTo256Bytes(
        int length,
        bool accepted,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var fallback = Load(
            ProbeSource,
            cancellationToken,
            new CSharpParseOptions(preprocessorSymbols: ["NET9_0_OR_GREATER"]),
            "Probe"
        );
        var input = System.Text.Encoding.UTF8.GetBytes("3f2504e0-4f89-11d3-9a0c-0305e82c3301".PadRight(length));

        var outcome = Outcome(fallback, input);

        _ = await Assert
            .That(outcome)
            .IsEqualTo(
                accepted
                    ? "True:3f2504e0-4f89-11d3-9a0c-0305e82c3301|3f2504e0-4f89-11d3-9a0c-0305e82c3301"
                    : "False:-|FormatException"
            );
    }

    private static string Outcome(Type probe, byte[] input)
    {
        var tryArgs = new object?[] { input, null };
        var ok = (bool)probe.GetMethod("Try")!.Invoke(null, tryArgs)!;
        string parsed;
        try
        {
            parsed = probe.GetMethod("Parse")!.Invoke(null, [input])!.ToString()!;
        }
        catch (System.Reflection.TargetInvocationException ex)
        {
            parsed = ex.InnerException!.GetType().Name;
        }

        return $"{ok}:{(ok ? tryArgs[1] : "-")}|{parsed}";
    }

    private static Type Load(
        string source,
        CancellationToken cancellationToken,
        CSharpParseOptions? parseOptions = null,
        string typeName = "OrderId"
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer" + Guid.NewGuid().ToString("N"),
            "using NetEvolve.Ids;\n" + source,
            cancellationToken: cancellationToken
        );
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken, parseOptions);
        return GeneratorHarness.Load(updated).GetType(typeName, throwOnError: true)!;
    }
}
