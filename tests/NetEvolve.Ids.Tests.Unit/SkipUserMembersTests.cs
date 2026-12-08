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

            public OrderId(int value) => _value = value + 1;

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

        // The user constructor adds one to the raw value.
        var instance = Activator.CreateInstance(id, [5])!;
        _ = await Assert.That(instance.ToString()).IsEqualTo("custom");
        _ = await Assert.That(instance.GetHashCode()).IsEqualTo(7);
        _ = await Assert.That(id.GetProperty("Value")!.GetValue(instance)).IsEqualTo(99);
        _ = await Assert.That((bool)id.GetProperty("IsEmpty")!.GetValue(instance)!).IsFalse();
        _ = await Assert.That(((IComparable)instance).CompareTo(null)).IsEqualTo(42);
        var explicitToInt = id.GetMethods(BindingFlags.Static | BindingFlags.Public)
            .Single(m => m.Name == "op_Explicit" && m.ReturnType == typeof(int));
        _ = await Assert.That(explicitToInt.Invoke(null, [instance])).IsEqualTo(1234);

        // Everything the user did not declare is still generated, and the generated helper stays in use.
        _ = await Assert.That(id.GetMethod("ToString", [typeof(string), typeof(IFormatProvider)])).IsNotNull();
        var buffer = new char[8];
        _ = await Assert.That(((ISpanFormattable)instance).TryFormat(buffer, out var written, default, null)).IsTrue();
        _ = await Assert.That(written).IsEqualTo(1);
        _ = await Assert.That(buffer[0]).IsEqualTo('6'); // 5 through the user constructor, which adds one
    }

    [Test]
    public async Task Id_UlidUserDeclaredHelperName_GeneratedHelperIsRenamedAndUserMemberStays(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            """
            using System;
            using NetEvolve.Ids;

            namespace Shop;

            [Id<ByteAether.Ulid.Ulid>]
            public partial struct OrderId
            {
                private static bool TryFormatCore<T>(
                    T value,
                    Span<char> destination,
                    out int charsWritten,
                    ReadOnlySpan<char> format,
                    IFormatProvider? provider
                ) where T : ISpanFormattable
                {
                    destination[0] = 'u';
                    charsWritten = 1;
                    return true;
                }
            }
            """,
            ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
                .Split(Path.PathSeparator)
                .Where(path => Path.GetFileName(path) == "ByteAether.Ulid.dll")
                .Select(path => GeneratorHarness.CreateFileReference(path)),
            cancellationToken
        );
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);

        // Without the unique name the generated char helper would be a second TryFormatCore<T> with the same signature.
        _ = await Assert.That(updated.GetDiagnostics(cancellationToken)).IsEmpty();

        var id = GeneratorHarness.Load(updated).GetType("Shop.OrderId", throwOnError: true)!;
        var instance = Activator.CreateInstance(id)!;
        // The generated code calls its renamed helper, so the ID formats its real value (a Ulid is 26 characters) ...
        var buffer = new char[40];
        _ = await Assert.That(((ISpanFormattable)instance).TryFormat(buffer, out var written, default, null)).IsTrue();
        _ = await Assert.That(written).IsEqualTo(26);
        var utf8 = new byte[40];
        _ = await Assert.That(((IUtf8SpanFormattable)instance).TryFormat(utf8, out var bytes, default, null)).IsTrue();
        _ = await Assert.That(bytes).IsEqualTo(26);

        // ... and the user's own member stays the only TryFormatCore; the generated helpers carry the renamed name.
        var helpers = id.GetMethods(BindingFlags.Static | BindingFlags.NonPublic);
        _ = await Assert.That(helpers.Count(m => m.Name == "TryFormatCore")).IsEqualTo(1);
        _ = await Assert.That(helpers.Count(m => m.Name == "TryFormatCore_")).IsEqualTo(2);
    }

    [Test]
    public async Task Id_GuidUserDeclaredGetHashCode_IsTheOneThatRuns(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            """
            using NetEvolve.Ids;

            namespace Shop;

            [Id<System.Guid>]
            public partial struct OrderId
            {
                public override int GetHashCode() => 7;
            }
            """,
            cancellationToken: cancellationToken
        );
        var (updated, driver) = GeneratorHarness.Run(compilation, cancellationToken);

        _ = await Assert.That(updated.GetDiagnostics(cancellationToken)).IsEmpty();
        var generated = driver
            .GetRunResult()
            .Results.Single()
            .GeneratedSources.Single(source => source.HintName != MarkerAttributes.HintName)
            .SourceText.ToString();
        _ = await Assert.That(generated).DoesNotContain("GetHashCode");

        var id = GeneratorHarness.Load(updated).GetType("Shop.OrderId", throwOnError: true)!;
        var instance = Activator.CreateInstance(id, [Guid.NewGuid()])!;
        _ = await Assert.That(instance.GetHashCode()).IsEqualTo(7);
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
        _ = await Assert.That((bool)id.GetMethod("Equals", [id])!.Invoke(one, [two])!).IsTrue(); // user Equals(OrderId)
        _ = await Assert.That(one.Equals(two)).IsTrue(); // generated Equals(object) delegates to it
        _ = await Assert.That(Activator.CreateInstance(id, ["5"])).IsNotNull();
    }

    [Test]
    [Arguments("int")]
    [Arguments("System.Guid")]
    public async Task Id_AllGeneratedMembersDeclaredByUser_GeneratesNoMember(
        string backing,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (_, firstDriver) = GeneratorHarness.Run(
            GeneratorHarness.CreateCompilation(
                "Consumer",
                $"using NetEvolve.Ids;\n[Id<{backing}>] partial struct OrderId;",
                cancellationToken: cancellationToken
            ),
            cancellationToken
        );
        var generated = firstDriver
            .GetRunResult()
            .Results.Single()
            .GeneratedSources.Single(source => source.HintName != MarkerAttributes.HintName)
            .SourceText.ToString();

        // Feeding the generated struct back as user code declares every member by signature: nothing may be generated twice.
        var asUserCode =
            "using NetEvolve.Ids;\n"
            + generated.Replace(
                "internal readonly partial",
                $"[Id<{backing}>] internal readonly partial",
                StringComparison.Ordinal
            );
        var (updated, driver) = GeneratorHarness.Run(
            GeneratorHarness.CreateCompilation("Consumer", asUserCode, cancellationToken: cancellationToken),
            cancellationToken
        );

        _ = await Assert.That(updated.GetDiagnostics(cancellationToken)).IsEmpty();
        var regenerated = driver
            .GetRunResult()
            .Results.Single()
            .GeneratedSources.Single(source => source.HintName != MarkerAttributes.HintName)
            .SourceText.ToString();
        _ = await Assert.That(regenerated).DoesNotContain("public ");
        _ = await Assert.That(regenerated).DoesNotContain("private ");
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
