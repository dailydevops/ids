namespace NetEvolve.Ids.Tests.Unit;

using System.Reflection;

public class SkipUserMembersTests
{
    private const string UserMembers = """
        using System;
        using NetEvolve.Ids;

        namespace Shop;

        [Id<int>]
        public partial struct OrderId
        {
            public override string ToString() => "custom";

            public bool Equals(OrderId other) => true;

            public override bool Equals(object? obj) => true;

            public override int GetHashCode() => 7;

            public int Value => 99;

            public bool IsEmpty => false;

            public OrderId(int value) => throw new NotSupportedException();

            public static bool operator ==(OrderId left, OrderId right) => true;

            public static bool operator !=(OrderId left, OrderId right) => false;

            public static explicit operator int(OrderId id) => 1234;

            int IComparable.CompareTo(object? obj) => 42;

            private static bool TryFormatCore<T>(
                T value,
                Span<char> destination,
                out int charsWritten,
                ReadOnlySpan<char> format,
                IFormatProvider? provider
            ) where T : ISpanFormattable
            {
                charsWritten = 0;
                return false;
            }
        }
        """;

    [Test]
    public async Task Id_UserDeclaredMembers_CompileAndAreTheOnesThatRun(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            UserMembers,
            cancellationToken: cancellationToken
        );
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);

        _ = await Assert.That(updated.GetDiagnostics(cancellationToken)).IsEmpty();

        var id = GeneratorHarness.Load(updated).GetType("Shop.OrderId", throwOnError: true)!;

        // The user constructor throws, so the instance comes from default.
        var instance = Activator.CreateInstance(id)!;
        _ = await Assert.That(instance.ToString()).IsEqualTo("custom");
        _ = await Assert.That(instance.GetHashCode()).IsEqualTo(7);
        _ = await Assert.That(id.GetProperty("Value")!.GetValue(instance)).IsEqualTo(99);
        _ = await Assert.That(id.GetProperty("IsEmpty")!.GetValue(instance)).IsEqualTo(false);
        _ = await Assert.That(((IComparable)instance).CompareTo(null)).IsEqualTo(42);
        var explicitToInt = id.GetMethods(BindingFlags.Static | BindingFlags.Public)
            .Single(m => m.Name == "op_Explicit" && m.ReturnType == typeof(int));
        _ = await Assert.That(explicitToInt.Invoke(null, [instance])).IsEqualTo(1234);

        // Everything the user did not declare is still generated, and the generated helper stays in use.
        _ = await Assert.That(id.GetMethod("ToString", [typeof(string), typeof(IFormatProvider)])).IsNotNull();
        var buffer = new char[8];
        _ = await Assert.That(((ISpanFormattable)instance).TryFormat(buffer, out var written, default, null)).IsTrue();
        _ = await Assert.That(written).IsEqualTo(1);
    }

    [Test]
    public async Task Id_UserDeclaredOverload_OnlySkipsTheSameSignature(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            """
            using NetEvolve.Ids;

            namespace Shop;

            [Id<int>]
            public partial struct OrderId
            {
                public bool Equals(OrderId other) => true;

                public OrderId(string text) : this(int.Parse(text)) { }
            }
            """,
            cancellationToken: cancellationToken
        );
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);

        _ = await Assert.That(updated.GetDiagnostics(cancellationToken)).IsEmpty();

        var id = GeneratorHarness.Load(updated).GetType("Shop.OrderId", throwOnError: true)!;
        var one = Activator.CreateInstance(id, [1])!;
        var two = Activator.CreateInstance(id, [2])!;
        _ = await Assert.That(id.GetMethod("Equals", [id])!.Invoke(one, [two])).IsEqualTo(true); // user Equals(OrderId)
        _ = await Assert.That(one.Equals(two)).IsTrue(); // generated Equals(object) delegates to it
        _ = await Assert.That(Activator.CreateInstance(id, ["5"])).IsNotNull();
    }

    [Test]
    public async Task Snapshot_UserDeclaredMembers_AreAbsentFromGeneratedSource(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            """
            using NetEvolve.Ids;

            [Id<int>]
            partial struct OrderId
            {
                public override string ToString() => "custom";

                public bool Equals(OrderId other) => true;
            }
            """,
            cancellationToken: cancellationToken
        );

        var (_, driver) = GeneratorHarness.Run(compilation, cancellationToken);

        var generated = driver
            .GetRunResult()
            .Results.Single()
            .GeneratedSources.Single(source => source.HintName != MarkerAttributes.HintName)
            .SourceText.ToString();
        _ = await Assert.That(generated).IsNotEmpty();
        _ = await Verify(generated, "cs");
    }
}
