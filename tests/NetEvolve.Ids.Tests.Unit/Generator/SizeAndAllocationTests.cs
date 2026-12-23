namespace NetEvolve.Ids.Tests.Unit.Generator;

using System.Reflection;

public class SizeAndAllocationTests
{
    [Test]
    [SkipOnRoslyn44("the consumer code of the test uses C# 12 collection expressions")]
    [Arguments("byte", "1", "2")]
    [Arguments("sbyte", "1", "2")]
    [Arguments("short", "1", "2")]
    [Arguments("ushort", "1", "2")]
    [Arguments("int", "1", "2")]
    [Arguments("uint", "1", "2")]
    [Arguments("long", "1", "2")]
    [Arguments("ulong", "1", "2")]
    [Arguments(
        "System.Guid",
        "new System.Guid(\"7f9619ff-8b86-d011-b42d-00c04fc964ff\")",
        "new System.Guid(\"8f9619ff-8b86-d011-b42d-00c04fc964ff\")"
    )]
    public async Task Id_HasTheSizeOfTheRawValue(
        string backing,
        string first,
        string second,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (probe, id) = LoadProbe(backing, first, second, cancellationToken);

        var sizes = (int[])probe.GetMethod("Sizes")!.Invoke(null, null)!;

        // [id, raw]
        _ = await Assert.That(sizes[0]).IsEqualTo(sizes[1]);
        _ = await Assert.That(id.GetFields(BindingFlags.Instance | BindingFlags.NonPublic).Length).IsEqualTo(1);
    }

    [Test]
    [SkipOnRoslyn44("the consumer code of the test uses C# 12 collection expressions")]
    [Arguments("byte", "1", "2")]
    [Arguments("sbyte", "1", "2")]
    [Arguments("short", "1", "2")]
    [Arguments("ushort", "1", "2")]
    [Arguments("int", "1", "2")]
    [Arguments("uint", "1", "2")]
    [Arguments("long", "1", "2")]
    [Arguments("ulong", "1", "2")]
    [Arguments(
        "System.Guid",
        "new System.Guid(\"7f9619ff-8b86-d011-b42d-00c04fc964ff\")",
        "new System.Guid(\"8f9619ff-8b86-d011-b42d-00c04fc964ff\")"
    )]
    public async Task Id_Operations_AllocateNothing(
        string backing,
        string first,
        string second,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (probe, _) = LoadProbe(backing, first, second, cancellationToken);

        var bytes = (long[])probe.GetMethod("Allocations")!.Invoke(null, null)!;
        var names = (string[])probe.GetMethod("Names")!.Invoke(null, null)!;

        _ = await Assert.That(bytes.Length).IsEqualTo(names.Length);
        for (var i = 0; i < bytes.Length; i++)
        {
            _ = await Assert.That(bytes[i]).IsEqualTo(0L).Because(names[i]);
        }
    }

    private static (Type Probe, Type Id) LoadProbe(
        string backing,
        string first,
        string second,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer" + Guid.NewGuid().ToString("N"),
            $$"""
            using System;
            using System.Text;
            using System.Runtime.CompilerServices;
            using NetEvolve.Ids;
            namespace Shop
            {
                [Id<{{backing}}>] public partial struct OrderId;
                public static class Probe
                {
                    public static int[] Sizes() => [Unsafe.SizeOf<OrderId>(), Unsafe.SizeOf<{{backing}}>()];

                    public static string[] Names() =>
                        ["Equals", "GetHashCode", "CompareTo", "TryFormat(char)", "TryFormat(utf8)", "Parse(char)", "TryParse(char)", "Parse(utf8)", "TryParse(utf8)"];

                    public static long[] Allocations()
                    {
                        var a = new OrderId({{first}});
                        var b = new OrderId({{second}});
                        var text = a.ToString();
                        var chars = new char[64];
                        var utf8 = new byte[64];
                        var textBytes = Encoding.UTF8.GetBytes(text);
                        var number = 0;
                        var flag = false;
                        return
                        [
                            Measure(() => { flag = a.Equals(b); }),
                            Measure(() => { number = a.GetHashCode(); }),
                            Measure(() => { number = a.CompareTo(b); }),
                            Measure(() => { flag = a.TryFormat(chars, out number, default, null); }),
                            Measure(() => { flag = a.TryFormat(utf8, out number, default, null); }),
                            Measure(() => { a = OrderId.Parse(text.AsSpan(), null); }),
                            Measure(() => { flag = OrderId.TryParse(text.AsSpan(), null, out a); }),
                            Measure(() => { a = OrderId.Parse(textBytes, null); }),
                            Measure(() => { flag = OrderId.TryParse(textBytes, null, out a); }),
                        ];
                    }

                    // The test project disables tiered compilation, so every method is fully optimized when first jitted.
                    // One warm-up round absorbs one-time caches and initialization.
                    private static long Measure(Action action)
                    {
                        for (var i = 0; i < 100; i++) { action(); }
                        var before = GC.GetAllocatedBytesForCurrentThread();
                        for (var i = 0; i < 100; i++) { action(); }
                        return GC.GetAllocatedBytesForCurrentThread() - before;
                    }
                }
            }
            """,
            cancellationToken: cancellationToken
        );
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);
        var assembly = GeneratorHarness.Load(updated);
        return (
            assembly.GetType("Shop.Probe", throwOnError: true)!,
            assembly.GetType("Shop.OrderId", throwOnError: true)!
        );
    }
}
