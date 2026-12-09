namespace NetEvolve.Ids.Tests.Unit.Generator;

using System.Globalization;
using System.Runtime.CompilerServices;
using NetEvolve.Ids.Generator;

public class IntegerBackingTypeTests
{
    [Test]
    [Arguments("byte", typeof(byte))]
    [Arguments("sbyte", typeof(sbyte))]
    [Arguments("short", typeof(short))]
    [Arguments("ushort", typeof(ushort))]
    [Arguments("int", typeof(int))]
    [Arguments("uint", typeof(uint))]
    [Arguments("long", typeof(long))]
    [Arguments("ulong", typeof(ulong))]
    public async Task Id_BehavesLikeItsRawInteger(string backing, Type backingType, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer" + Guid.NewGuid().ToString("N"),
            $"using NetEvolve.Ids;\n[Id<{backing}>] public partial struct OrderId;",
            cancellationToken: cancellationToken
        );
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);
        var id = GeneratorHarness.Load(updated).GetType("OrderId", throwOnError: true)!;
        var one = Convert.ChangeType(1, backingType, CultureInfo.InvariantCulture);
        var two = Convert.ChangeType(2, backingType, CultureInfo.InvariantCulture);
        var a = Create(id, one);
        var b = Create(id, two);

        _ = await Assert.That(updated.GetDiagnostics(cancellationToken)).IsEmpty();

        var sizeOf = typeof(Unsafe).GetMethod(nameof(Unsafe.SizeOf))!;
        _ = await Assert
            .That(sizeOf.MakeGenericMethod(id).Invoke(null, null))
            .IsEqualTo(sizeOf.MakeGenericMethod(backingType).Invoke(null, null));

        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        _ = await Assert.That(a.Equals(Create(id, one))).IsTrue();
        _ = await Assert.That(a.Equals(b)).IsFalse();
        _ = await Assert.That(a.GetHashCode()).IsEqualTo(one.GetHashCode());
        _ = await Assert.That(a.ToString()).IsEqualTo(one.ToString());

        var isEmpty = id.GetProperty("IsEmpty")!;
        _ = await Assert
            .That(Convert.ToBoolean(isEmpty.GetValue(Activator.CreateInstance(id)), CultureInfo.InvariantCulture))
            .IsTrue();
        _ = await Assert.That(Convert.ToBoolean(isEmpty.GetValue(a), CultureInfo.InvariantCulture)).IsFalse();

        var compareTo = id.GetMethod("CompareTo", [id])!;
        _ = await Assert.That(compareTo.Invoke(a, [b])).IsEqualTo(-1);
        _ = await Assert.That(compareTo.Invoke(b, [a])).IsEqualTo(1);

        var parse = id.GetMethod("Parse", [typeof(string), typeof(IFormatProvider)])!;
        var parsed = parse.Invoke(null, [a.ToString(), CultureInfo.InvariantCulture]);
        _ = await Assert.That(parsed).IsEqualTo(a);
    }

    [Test]
    [Arguments("byte")]
    [Arguments("sbyte")]
    [Arguments("short")]
    [Arguments("ushort")]
    [Arguments("int")]
    [Arguments("uint")]
    [Arguments("long")]
    [Arguments("ulong")]
    public async Task Id_Integer_UsesDirectComparison(string backing, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var generated = Generate(backing, cancellationToken);

        _ = await Assert.That(generated).DoesNotContain("EqualityComparer");
        _ = await Assert.That(generated).Contains("public bool IsEmpty => _value == default;");
        _ = await Assert.That(generated).Contains("public bool Equals(OrderId other) => _value == other._value;");
        _ = await Assert.That(generated).Contains("public override int GetHashCode() => _value.GetHashCode();");
    }

    [Test]
    [Arguments("byte")]
    [Arguments("sbyte")]
    [Arguments("short")]
    [Arguments("ushort")]
    [Arguments("int")]
    [Arguments("uint")]
    [Arguments("long")]
    [Arguments("ulong")]
    public async Task Id_Integer_UsesDirectRelationalOperators(string backing, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var generated = Generate(backing, cancellationToken);

        _ = await Assert
            .That(generated)
            .Contains("operator <(OrderId left, OrderId right) => left._value < right._value;");
        _ = await Assert
            .That(generated)
            .Contains("operator <=(OrderId left, OrderId right) => left._value <= right._value;");
        _ = await Assert
            .That(generated)
            .Contains("operator >(OrderId left, OrderId right) => left._value > right._value;");
        _ = await Assert
            .That(generated)
            .Contains("operator >=(OrderId left, OrderId right) => left._value >= right._value;");
    }

    [Test]
    public async Task Id_Integer_WithUserCompareTo_KeepsCompareToOperators(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            "using NetEvolve.Ids;\n[Id<int>] public partial struct OrderId { public int CompareTo(OrderId other) => 0; }",
            cancellationToken: cancellationToken
        );
        var (_, driver) = GeneratorHarness.Run(compilation, cancellationToken);
        var generated = driver
            .GetRunResult()
            .Results.Single()
            .GeneratedSources.Single(s => s.HintName != MarkerAttributes.HintName)
            .SourceText.ToString();

        _ = await Assert.That(generated).Contains("left.CompareTo(right) < 0;");
        _ = await Assert.That(generated).DoesNotContain("left._value < right._value");
    }

    [Test]
    [Arguments("System.Guid")]
    public async Task Id_NonInteger_KeepsCompareToOperators(string backing, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _ = await Assert.That(Generate(backing, cancellationToken)).Contains("left.CompareTo(right) < 0;");
    }

    [Test]
    [Arguments("System.Guid")]
    [Arguments("ByteAether.Ulid.Ulid")]
    public async Task Id_NonInteger_KeepsGenericComparerForEqualsAndHashesDirectly(
        string backing,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var generated = Generate(backing, cancellationToken);

        _ = await Assert.That(generated).Contains("EqualityComparer<");
        _ = await Assert.That(generated).Contains("public override int GetHashCode() => _value.GetHashCode();");
        _ = await Assert.That(generated).DoesNotContain(".Default.GetHashCode(");
    }

    private static string Generate(string backing, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            $"using NetEvolve.Ids;\n[Id<{backing}>] public partial struct OrderId;",
            cancellationToken: cancellationToken
        );
        var (_, driver) = GeneratorHarness.Run(compilation, cancellationToken);
        return driver
            .GetRunResult()
            .Results.Single()
            .GeneratedSources.Single(s => s.HintName != MarkerAttributes.HintName)
            .SourceText.ToString();
    }

    private static object Create(Type id, object raw) =>
        id.GetConstructor([raw.GetType()])!.Invoke([raw]) ?? throw new InvalidOperationException();
}
