namespace NetEvolve.Ids.Tests.Unit;

using System.Reflection;
using Microsoft.CodeAnalysis;

/// <summary>
/// An ID whose backing type implements <see cref="IConvertible"/> (string and the integer types) implements it
/// as well and converts exactly like its raw value.
/// </summary>
public class ConvertibleTests
{
    [Test]
    [Arguments("byte", "(byte)7")]
    [Arguments("sbyte", "(sbyte)-7")]
    [Arguments("short", "(short)-300")]
    [Arguments("ushort", "(ushort)65000")]
    [Arguments("int", "42")]
    [Arguments("uint", "4000000000U")]
    [Arguments("long", "-4000000030L")]
    [Arguments("ulong", "18000000000000000000UL")]
    [Arguments("string", "\"42\"")]
    [Arguments("string", "\"abc\"")]
    public async Task Id_ConvertsLikeItsRawValue(string backing, string value, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assembly = Load(backing, value, string.Empty, cancellationToken);
        var id = assembly.GetType("Shop.OrderId", throwOnError: true)!;
        var probe = assembly.GetType("Shop.Probe", throwOnError: true)!;

        _ = await Assert.That(id.GetInterfaces()).Contains(typeof(IConvertible));

        var pairs = (string[][])probe.GetMethod("Compare")!.Invoke(null, null)!;
        _ = await Assert.That(pairs.Length).IsEqualTo(20);
        foreach (var pair in pairs)
        {
            _ = await Assert.That(pair[1]).IsEqualTo(pair[2]).Because(pair[0]);
        }

        // Converting to the ID type itself returns the ID.
        _ = await Assert.That((bool)probe.GetMethod("ToSelf")!.Invoke(null, null)!).IsTrue();
    }

    [Test]
    [Arguments("int", "42")]
    [Arguments("long", "42L")]
    [Arguments("string", "\"42\"")]
    public async Task Id_ConvertsWithoutMoreAllocationsThanItsRawValue(
        string backing,
        string value,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = Load(backing, value, string.Empty, cancellationToken).GetType("Shop.Probe", throwOnError: true)!;

        var bytes = (long[])probe.GetMethod("Allocations")!.Invoke(null, null)!;

        // [id, raw]
        _ = await Assert.That(bytes[0]).IsLessThanOrEqualTo(bytes[1]);
    }

    [Test]
    [Arguments("System.Guid")]
    public async Task Id_WithoutConvertibleBackingType_IsNotConvertible(
        string backing,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer" + Guid.NewGuid().ToString("N"),
            $"using NetEvolve.Ids; namespace Shop {{ [Id<{backing}>] public partial struct OrderId; }}",
            cancellationToken: cancellationToken
        );
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);
        _ = await Assert.That(updated.GetDiagnostics(cancellationToken)).IsEmpty();
        var id = GeneratorHarness.Load(updated).GetType("Shop.OrderId", throwOnError: true)!;

        _ = await Assert.That(id.GetInterfaces()).DoesNotContain(typeof(IConvertible));
    }

    [Test]
    public async Task UserDeclaredConversion_Wins(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = Load(
                "int",
                "42",
                "{ int System.IConvertible.ToInt32(System.IFormatProvider? provider) => 1000; }",
                cancellationToken
            )
            .GetType("Shop.Probe", throwOnError: true)!;

        var pairs = (string[][])probe.GetMethod("Compare")!.Invoke(null, null)!;

        _ = await Assert.That(pairs.Single(p => p[0] == "ToInt32")[1]).IsEqualTo("Int32:1000");
        _ = await Assert.That(pairs.Single(p => p[0] == "ToInt64")[1]).IsEqualTo("Int64:42");
    }

    private static Assembly Load(string backing, string value, string body, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer" + Guid.NewGuid().ToString("N"),
            $$"""
            #nullable enable
            using System;
            using System.Globalization;
            using NetEvolve.Ids;

            namespace Shop
            {
                [Id<{{backing}}>] public partial struct OrderId{{(body.Length == 0 ? ";" : " " + body)}}

                public static class Probe
                {
                    // [name, result for the ID, result for the raw value]
                    public static string[][] Compare()
                    {
                        var raw = {{value}};
                        object id = new OrderId(raw);
                        object boxed = raw;
                        var provider = CultureInfo.InvariantCulture;
                        return new[]
                        {
                            Pair("GetTypeCode", () => Convert.GetTypeCode(id), () => Convert.GetTypeCode(boxed)),
                            Pair("ToBoolean", () => Convert.ToBoolean(id, provider), () => Convert.ToBoolean(boxed, provider)),
                            Pair("ToByte", () => Convert.ToByte(id, provider), () => Convert.ToByte(boxed, provider)),
                            Pair("ToChar", () => Convert.ToChar(id, provider), () => Convert.ToChar(boxed, provider)),
                            Pair("ToDateTime", () => Convert.ToDateTime(id, provider), () => Convert.ToDateTime(boxed, provider)),
                            Pair("ToDecimal", () => Convert.ToDecimal(id, provider), () => Convert.ToDecimal(boxed, provider)),
                            Pair("ToDouble", () => Convert.ToDouble(id, provider), () => Convert.ToDouble(boxed, provider)),
                            Pair("ToInt16", () => Convert.ToInt16(id, provider), () => Convert.ToInt16(boxed, provider)),
                            Pair("ToInt32", () => Convert.ToInt32(id, provider), () => Convert.ToInt32(boxed, provider)),
                            Pair("ToInt64", () => Convert.ToInt64(id, provider), () => Convert.ToInt64(boxed, provider)),
                            Pair("ToSByte", () => Convert.ToSByte(id, provider), () => Convert.ToSByte(boxed, provider)),
                            Pair("ToSingle", () => Convert.ToSingle(id, provider), () => Convert.ToSingle(boxed, provider)),
                            Pair("ToString", () => Convert.ToString(id, provider)!, () => Convert.ToString(boxed, provider)!),
                            Pair("ToUInt16", () => Convert.ToUInt16(id, provider), () => Convert.ToUInt16(boxed, provider)),
                            Pair("ToUInt32", () => Convert.ToUInt32(id, provider), () => Convert.ToUInt32(boxed, provider)),
                            Pair("ToUInt64", () => Convert.ToUInt64(id, provider), () => Convert.ToUInt64(boxed, provider)),
                            Pair("ChangeType(string)", () => Convert.ChangeType(id, typeof(string), provider), () => Convert.ChangeType(boxed, typeof(string), provider)),
                            Pair("ChangeType(double)", () => Convert.ChangeType(id, typeof(double), provider), () => Convert.ChangeType(boxed, typeof(double), provider)),
                            Pair("ChangeType(Guid)", () => Convert.ChangeType(id, typeof(Guid), provider), () => Convert.ChangeType(boxed, typeof(Guid), provider)),
                            Pair("ChangeType(raw)", () => Convert.ChangeType(id, typeof({{backing}}), provider), () => Convert.ChangeType(boxed, typeof({{backing}}), provider)),
                        };
                    }

                    public static bool ToSelf()
                    {
                        var id = new OrderId({{value}});
                        return Convert.ChangeType(id, typeof(OrderId), CultureInfo.InvariantCulture) is OrderId same && same == id;
                    }

                    public static long[] Allocations()
                    {
                        var raw = {{value}};
                        var id = new OrderId(raw);
                        return new[] { Measure(() => Call(id)), Measure(() => Call(raw)) };
                    }

                    // A constrained call reaches the conversion without boxing the value.
                    private static long Call<T>(T value) where T : IConvertible =>
                        value.ToInt64(CultureInfo.InvariantCulture) + (long)value.GetTypeCode();

                    private static long Measure(Func<long> action)
                    {
                        for (var i = 0; i < 100; i++) { _ = action(); }
                        var before = GC.GetAllocatedBytesForCurrentThread();
                        for (var i = 0; i < 100; i++) { _ = action(); }
                        return GC.GetAllocatedBytesForCurrentThread() - before;
                    }

                    private static string[] Pair(string name, Func<object> id, Func<object> raw) =>
                        new[] { name, Run(id), Run(raw) };

                    private static string Run(Func<object> action)
                    {
                        try
                        {
                            var result = action();
                            return result.GetType().Name + ":" + Convert.ToString(result, CultureInfo.InvariantCulture);
                        }
                        catch (Exception exception)
                        {
                            return exception.GetType().Name;
                        }
                    }
                }
            }
            """,
            cancellationToken: cancellationToken
        );
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);
        var errors = updated.GetDiagnostics(cancellationToken).Where(d => d.Severity == DiagnosticSeverity.Error);
        return errors.Any()
            ? throw new InvalidOperationException(string.Join(Environment.NewLine, errors))
            : GeneratorHarness.Load(updated);
    }
}
