namespace NetEvolve.Ids.Tests.Unit.Documentation;

using System.Globalization;
using System.Reflection;
using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Tests.Unit.Generator;

public class ComparisonMembersTests
{
    private static readonly string[] _linqReferencePaths =
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => Path.GetFileName(path) is "System.Linq.dll" or "System.Collections.dll"),
    ];

    [Test]
    [Arguments("int", typeof(int), "30", "10", "20")]
    [Arguments("long", typeof(long), "4000000030", "-5", "4000000020")]
    [Arguments(
        "System.Guid",
        typeof(Guid),
        "7f9619ff-8b86-d011-b42d-00c04fc964ff",
        "1f9619ff-8b86-d011-b42d-00c04fc964ff",
        "6f9619ff-8b86-d011-b42d-00c04fc964ff"
    )]
    public async Task Id_OrdersLikeItsRawValue(
        string backing,
        Type backingType,
        string high,
        string low,
        string middle,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer" + Guid.NewGuid().ToString("N"),
            $$"""
            using NetEvolve.Ids;
            using System.Linq;

            namespace Shop
            {
                [Id<{{backing}}>] public partial struct OrderId;

                public static class Probe
                {
                    public static {{backing}}[] ViaSort({{backing}}[] raw)
                    {
                        var ids = raw.Select(r => new OrderId(r)).ToList();
                        ids.Sort();
                        return ids.Select(i => i.Value).ToArray();
                    }

                    public static {{backing}}[] ViaOrderBy({{backing}}[] raw) =>
                        raw.Select(r => new OrderId(r)).OrderBy(i => i).Select(i => i.Value).ToArray();
                }
            }
            """,
            _linqReferencePaths.Select(path => GeneratorHarness.CreateFileReference(path)),
            cancellationToken
        );
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);
        _ = await Assert.That(updated.GetDiagnostics(cancellationToken)).IsEmpty();
        var assembly = GeneratorHarness.Load(updated);
        var id = assembly.GetType("Shop.OrderId", throwOnError: true)!;
        var probe = assembly.GetType("Shop.Probe", throwOnError: true)!;

        var raw = Array.CreateInstance(backingType, 3);
        raw.SetValue(Raw(backingType, high), 0);
        raw.SetValue(Raw(backingType, low), 1);
        raw.SetValue(Raw(backingType, middle), 2);
        var expected = (Array)raw.Clone();
        Array.Sort(expected);

        // List<T>.Sort and OrderBy yield the order of the raw values
        foreach (var method in new[] { "ViaSort", "ViaOrderBy" })
        {
            var result = (Array)probe.GetMethod(method)!.Invoke(null, [raw.Clone()])!;
            _ = await Assert.That(result.Cast<object>()).IsEquivalentTo(expected.Cast<object>());
        }

        // IComparable<TSelf> and IComparable
        var lowId = Create(id, Raw(backingType, low));
        var middleId = Create(id, Raw(backingType, middle));
        var highId = Create(id, Raw(backingType, high));
        _ = await Assert.That(id.GetInterfaces()).Contains(typeof(IComparable<>).MakeGenericType(id));
        _ = await Assert.That(id.GetInterfaces()).Contains(typeof(IComparable));
        var typed = typeof(IComparable<>).MakeGenericType(id).GetMethod("CompareTo")!;
        _ = await Assert.That(Math.Sign((int)typed.Invoke(lowId, [highId])!)).IsEqualTo(-1);
        _ = await Assert.That(Math.Sign((int)typed.Invoke(highId, [lowId])!)).IsEqualTo(1);
        _ = await Assert
            .That(Math.Sign((int)typed.Invoke(middleId, [Create(id, Raw(backingType, middle))])!))
            .IsEqualTo(0);
        var untyped = (IComparable)lowId;
        _ = await Assert.That(Math.Sign(untyped.CompareTo(highId))).IsEqualTo(-1);
        _ = await Assert.That(Math.Sign(untyped.CompareTo(null))).IsEqualTo(1);
        _ = await Assert.That(() => untyped.CompareTo(Raw(backingType, low))).Throws<ArgumentException>();

        // operators
        var operators = id.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        bool Op(string name, object left, object right) =>
            Convert.ToBoolean(
                operators.Single(m => m.Name == name).Invoke(null, [left, right]),
                CultureInfo.InvariantCulture
            );
        _ = await Assert.That(Op("op_LessThan", lowId, highId)).IsTrue();
        _ = await Assert.That(Op("op_LessThan", highId, lowId)).IsFalse();
        _ = await Assert.That(Op("op_LessThan", lowId, Create(id, Raw(backingType, low)))).IsFalse();
        _ = await Assert.That(Op("op_LessThanOrEqual", lowId, Create(id, Raw(backingType, low)))).IsTrue();
        _ = await Assert.That(Op("op_LessThanOrEqual", highId, lowId)).IsFalse();
        _ = await Assert.That(Op("op_GreaterThan", highId, lowId)).IsTrue();
        _ = await Assert.That(Op("op_GreaterThan", lowId, highId)).IsFalse();
        _ = await Assert.That(Op("op_GreaterThan", highId, Create(id, Raw(backingType, high)))).IsFalse();
        _ = await Assert.That(Op("op_GreaterThanOrEqual", highId, Create(id, Raw(backingType, high)))).IsTrue();
        _ = await Assert.That(Op("op_GreaterThanOrEqual", lowId, highId)).IsFalse();
    }

    private static object Raw(Type type, string text) =>
        type == typeof(Guid) ? Guid.Parse(text) : Convert.ChangeType(text, type, CultureInfo.InvariantCulture)!;

    private static object Create(Type id, object raw) =>
        id.GetConstructor([raw.GetType()])!.Invoke([raw]) ?? throw new InvalidOperationException();
}
