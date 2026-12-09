namespace NetEvolve.Ids.Tests.Unit.Generator;

using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NetEvolve.Ids.Generator;
using NetEvolve.Ids.Tests.Unit.Integration;

public class StructCoreTests
{
    [Test]
    [Arguments("int", typeof(int), "42", "7")]
    [Arguments("long", typeof(long), "4000000000", "7")]
    [Arguments(
        "System.Guid",
        typeof(Guid),
        "6f9619ff-8b86-d011-b42d-00c04fc964ff",
        "7f9619ff-8b86-d011-b42d-00c04fc964ff"
    )]
    public async Task Id_BehavesLikeItsRawValue(
        string backing,
        Type backingType,
        string first,
        string second,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (assembly, compilation) = Build(
            $"using NetEvolve.Ids;\nnamespace Shop {{ [Id<{backing}>] partial struct OrderId; }}",
            cancellationToken
        );
        var id = assembly.GetType("Shop.OrderId", throwOnError: true)!;
        var rawFirst = Raw(backingType, first);
        var rawSecond = Raw(backingType, second);
        var created = Create(id, rawFirst);
        var other = Create(id, rawSecond);

        _ = await Assert.That(compilation.GetTypeByMetadataName("Shop.OrderId")!.IsReadOnly).IsTrue();
        _ = await Assert.That(compilation.GetDiagnostics(cancellationToken)).IsEmpty();

        // exactly one instance field, private, of the backing type
        var field = id.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Single();
        _ = await Assert.That(field.IsPrivate).IsTrue();
        _ = await Assert.That(field.FieldType).IsEqualTo(backingType);

        // no extra storage: same size as the raw value
        var sizeOf = typeof(Unsafe).GetMethod(nameof(Unsafe.SizeOf))!;
        _ = await Assert
            .That(sizeOf.MakeGenericMethod(id).Invoke(null, null))
            .IsEqualTo(sizeOf.MakeGenericMethod(backingType).Invoke(null, null));

        // construction and Value
        _ = await Assert.That(id.GetProperty("Value")!.GetValue(created)).IsEqualTo(rawFirst);

        // explicit casts in both directions, no implicit ones
        var operators = id.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        _ = await Assert.That(operators.Where(m => m.Name == "op_Implicit")).IsEmpty();
        var toId = operators.Single(m => m.Name == "op_Explicit" && m.ReturnType == id);
        var toRaw = operators.Single(m => m.Name == "op_Explicit" && m.ReturnType == backingType);
        _ = await Assert.That(toId.Invoke(null, [rawFirst])).IsEqualTo(created);
        _ = await Assert.That(toRaw.Invoke(null, [created])).IsEqualTo(rawFirst);

        // equality
        _ = await Assert.That(id.GetInterfaces()).Contains(typeof(IEquatable<>).MakeGenericType(id));
        var equals = id.GetMethod("Equals", [id])!;
        _ = await Assert
            .That(Convert.ToBoolean(equals.Invoke(created, [Create(id, rawFirst)]), CultureInfo.InvariantCulture))
            .IsTrue();
        _ = await Assert
            .That(Convert.ToBoolean(equals.Invoke(created, [other]), CultureInfo.InvariantCulture))
            .IsFalse();
        _ = await Assert.That(created.Equals(Create(id, rawFirst))).IsTrue();
        _ = await Assert.That(created.Equals(rawFirst)).IsFalse();
        _ = await Assert.That(created.Equals(null)).IsFalse();
        var equality = operators.Single(m => m.Name == "op_Equality");
        var inequality = operators.Single(m => m.Name == "op_Inequality");
        _ = await Assert
            .That(
                Convert.ToBoolean(equality.Invoke(null, [created, Create(id, rawFirst)]), CultureInfo.InvariantCulture)
            )
            .IsTrue();
        _ = await Assert
            .That(Convert.ToBoolean(equality.Invoke(null, [created, other]), CultureInfo.InvariantCulture))
            .IsFalse();
        _ = await Assert
            .That(Convert.ToBoolean(inequality.Invoke(null, [created, other]), CultureInfo.InvariantCulture))
            .IsTrue();
        _ = await Assert
            .That(
                Convert.ToBoolean(
                    inequality.Invoke(null, [created, Create(id, rawFirst)]),
                    CultureInfo.InvariantCulture
                )
            )
            .IsFalse();

        // hash code and string form are the raw value's
        ArgumentNullException.ThrowIfNull(created);
        var hash = created.GetHashCode();
        var rawHash = rawFirst.GetHashCode();
        _ = await Assert.That(hash).IsEqualTo(rawHash);
        _ = await Assert.That(created.ToString()).IsEqualTo(Convert.ToString(rawFirst, CultureInfo.CurrentCulture));

        // Empty and IsEmpty
        var empty = id.GetProperty("Empty", BindingFlags.Static | BindingFlags.Public)!.GetValue(null)!;
        _ = await Assert.That(empty).IsEqualTo(Activator.CreateInstance(id));
        var isEmpty = id.GetProperty("IsEmpty")!;
        _ = await Assert.That(Convert.ToBoolean(isEmpty.GetValue(empty), CultureInfo.InvariantCulture)).IsTrue();
        _ = await Assert.That(Convert.ToBoolean(isEmpty.GetValue(created), CultureInfo.InvariantCulture)).IsFalse();
        _ = await Assert
            .That(
                Convert.ToBoolean(
                    isEmpty.GetValue(Create(id, Activator.CreateInstance(backingType)!)),
                    CultureInfo.InvariantCulture
                )
            )
            .IsTrue();
    }

    [Test]
    [Arguments("int x = new OrderId(1);", "CS0266")]
    [Arguments("OrderId x = 1;", "CS0266")]
    [Arguments("OrderId a = default; OtherId b = a;", "CS0029")]
    [Arguments("OtherId a = default; OrderId b = a;", "CS0029")]
    public async Task Id_ImplicitConversion_DoesNotCompile(
        string statement,
        string expectedCode,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            $$"""
            using NetEvolve.Ids;

            [Id<int>] partial struct OrderId;
            [Id<int>] partial struct OtherId;

            static class Probe { static void Run() { {{statement}} } }
            """,
            cancellationToken: cancellationToken
        );

        var (updated, driver) = GeneratorHarness.Run(compilation, cancellationToken);

        // Without the generated members the statements fail for another reason, so require the generated types.
        _ = await Assert.That(GeneratedIds(driver)).Count().IsEqualTo(2);
        _ = await Assert.That(updated.GetDiagnostics(cancellationToken).Select(d => d.Id)).Contains(expectedCode);
    }

    [Test]
    [Arguments("[Id<int>] partial struct OrderId;")]
    [Arguments("namespace Shop { [Id<int>] partial struct OrderId; }")]
    [Arguments("namespace Shop; [Id<int>] partial struct OrderId;")]
    [Arguments("namespace Shop { public partial class Outer { [Id<int>] internal partial struct OrderId; } }")]
    [Arguments("partial class Outer { internal partial struct Mid { [Id<long>] public partial struct OrderId; } }")]
    [Arguments("partial record Outer { [Id<int>] internal partial struct OrderId; }")]
    [Arguments("partial interface IOuter { [Id<int>] partial struct OrderId; }")]
    [Arguments("[Id<System.Guid>] public partial struct OrderId;")]
    public async Task Id_Declaration_CompilesWithoutDiagnostics(string declaration, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            "using NetEvolve.Ids;\n" + declaration,
            cancellationToken: cancellationToken
        );

        var (updated, driver) = GeneratorHarness.Run(compilation, cancellationToken);

        _ = await Assert.That(GeneratedIds(driver)).HasSingleItem();
        _ = await Assert.That(updated.GetDiagnostics(cancellationToken)).IsEmpty();
    }

    [Test]
    [Arguments("[Id<int>] partial class OrderId;")]
    [Arguments("[Id<int>] partial record OrderId;")]
    [Arguments("[Id<int>] partial record struct OrderId;")]
    [Arguments("[Id<int>] partial interface OrderId;")]
    [Arguments("[Id<int>] struct OrderId;")]
    [Arguments("[Id<int>] partial struct OrderId<T>;")]
    [Arguments("[Id<int>] partial ref struct OrderId;")]
    [Arguments("class Outer { [Id<int>] partial struct OrderId; }")]
    [Arguments("partial class Outer<T> { [Id<int>] partial struct OrderId; }")]
    public async Task Id_InvalidDeclaration_GeneratesNothing(string declaration, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            "using NetEvolve.Ids;\n" + declaration,
            cancellationToken: cancellationToken
        );

        var (_, driver) = GeneratorHarness.Run(compilation, cancellationToken);

        _ = await Assert.That(driver.GetRunResult().Results.Single().Exception).IsNull();
        _ = await Assert.That(GeneratedIds(driver)).IsEmpty();
    }

    [Test]
    public async Task Id_DeclaredTwiceAcrossParts_DoesNotCrash(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            "using NetEvolve.Ids;\n[Id<int>] partial struct OrderId;\n[Id<int>] partial struct OrderId;",
            cancellationToken: cancellationToken
        );

        var (_, driver) = GeneratorHarness.Run(compilation, cancellationToken);

        _ = await Assert.That(driver.GetRunResult().Results.Single().Exception).IsNull();
    }

    [Test]
    public async Task Id_AttributeOnlyOnLaterPart_StillGenerates(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness
            .CreateCompilation("Consumer", "partial struct OrderId;", cancellationToken: cancellationToken)
            .AddSyntaxTrees(
                CSharpSyntaxTree.ParseText(
                    "using NetEvolve.Ids;\n[Id<int>] partial struct OrderId;",
                    cancellationToken: cancellationToken
                )
            );

        var (updated, driver) = GeneratorHarness.Run(compilation, cancellationToken);

        _ = await Assert.That(GeneratedIds(driver)).HasSingleItem();
        _ = await Assert.That(updated.GetDiagnostics(cancellationToken)).IsEmpty();
    }

    [Test]
    public async Task Id_SameNameInDifferentScopes_GetsUniqueHintNames(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            """
            using NetEvolve.Ids;

            [Id<int>] partial struct OrderId;
            namespace A { [Id<int>] partial struct OrderId; }
            namespace B { [Id<int>] partial struct OrderId; }
            namespace A.B { [Id<int>] partial struct OrderId; }
            namespace A { partial class Outer { [Id<int>] internal partial struct OrderId; } }
            namespace B { partial class Outer { [Id<int>] internal partial struct OrderId; } }
            namespace B { partial class Outer { internal partial class Inner { [Id<int>] internal partial struct OrderId; } } }
            """,
            cancellationToken: cancellationToken
        );

        var (updated, driver) = GeneratorHarness.Run(compilation, cancellationToken);

        var hintNames = GeneratedIds(driver).Select(source => source.HintName).ToList();
        _ = await Assert.That(hintNames).Count().IsEqualTo(7);
        _ = await Assert.That(hintNames.Distinct()).Count().IsEqualTo(7);
        _ = await Assert.That(updated.GetDiagnostics(cancellationToken)).IsEmpty();
    }

    [Test]
    public async Task Pipeline_UnrelatedEdit_DoesNotRegenerateSource(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness
            .CreateCompilation(
                "Synthetic",
                "using NetEvolve.Ids;\n[Id<int>] partial struct OrderId;",
                cancellationToken: cancellationToken
            )
            .AddSyntaxTrees(CSharpSyntaxTree.ParseText("class Unrelated { }", cancellationToken: cancellationToken));
        var driver = GeneratorHarness.CreateTrackingDriver().RunGenerators(compilation, cancellationToken);
        var edited = compilation.ReplaceSyntaxTree(
            compilation.SyntaxTrees.Last(),
            CSharpSyntaxTree.ParseText("class Unrelated { int Changed; }", cancellationToken: cancellationToken)
        );

        driver = driver.RunGenerators(edited, cancellationToken);
        var result = driver.GetRunResult().Results.Single();

        _ = await Assert.That(GeneratedIds(driver)).HasSingleItem();
        var outputs = result
            .TrackedOutputSteps.SelectMany(step => step.Value)
            .SelectMany(step => step.Outputs)
            .ToList();
        _ = await Assert.That(outputs).IsNotEmpty();
        _ = await Assert
            .That(
                outputs.Where(o =>
                    o.Reason is not (IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged)
                )
            )
            .IsEmpty();
    }

    [Test]
    public Task Snapshot_Int(CancellationToken cancellationToken) =>
        Snapshot("using NetEvolve.Ids;\n[Id<int>] partial struct OrderId;", cancellationToken);

    [Test]
    public Task Snapshot_Long(CancellationToken cancellationToken) =>
        Snapshot(
            "using NetEvolve.Ids;\nnamespace Shop { [Id<long>] public partial struct OrderId; }",
            cancellationToken
        );

    [Test]
    public Task Snapshot_Guid(CancellationToken cancellationToken) =>
        Snapshot(
            "using NetEvolve.Ids;\nnamespace Shop.Orders;\n[Id<System.Guid>] public partial struct OrderId;",
            cancellationToken
        );

    [Test]
    public Task Snapshot_Nested(CancellationToken cancellationToken) =>
        Snapshot(
            "using NetEvolve.Ids;\nnamespace Shop { public partial class Outer { internal partial struct Middle { [Id<int>] internal partial struct OrderId; } } }",
            cancellationToken
        );

    [Test]
    public Task Snapshot_GlobalNamespace(CancellationToken cancellationToken) =>
        Snapshot("using NetEvolve.Ids;\n[Id<int>] internal partial struct OrderId;", cancellationToken);

    [Test]
    [Arguments("int")]
    [Arguments("long")]
    [Arguments("System.Guid")]
    [Arguments("ByteAether.Ulid.Ulid")]
    public async Task TryFormat_CallsTheBackingTypeDirectlyWithoutAHelper(
        string backing,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            $"using NetEvolve.Ids;\n[Id<{backing}>] partial struct OrderId;",
            MessagePackReferences.Ulid(),
            cancellationToken
        );
        var (updated, driver) = GeneratorHarness.Run(compilation, cancellationToken);

        var generated = GeneratedIds(driver).Single().SourceText.ToString();

        _ = await Assert.That(generated.Contains("TryFormatCore", StringComparison.Ordinal)).IsFalse();
        _ = await Assert.That(updated.GetDiagnostics(cancellationToken)).IsEmpty();
    }

    private static async Task Snapshot(string source, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation("Consumer", source, cancellationToken: cancellationToken);

        var (_, driver) = GeneratorHarness.Run(compilation, cancellationToken);

        // Verify does not fail on missing content when the generator emits nothing, so guard explicitly.
        var generated = GeneratedIds(driver).Single().SourceText.ToString();
        _ = await Assert.That(generated).IsNotEmpty();
        _ = await Verify(generated, "cs");
    }

    private static List<GeneratedSourceResult> GeneratedIds(GeneratorDriver driver) =>
        [
            .. driver
                .GetRunResult()
                .Results.Single()
                .GeneratedSources.Where(source => source.HintName != MarkerAttributes.HintName),
        ];

    private static (Assembly Assembly, Compilation Compilation) Build(
        string source,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer" + Guid.NewGuid().ToString("N"),
            source,
            cancellationToken: cancellationToken
        );
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);
        return (GeneratorHarness.Load(updated), updated);
    }

    private static object Raw(Type type, string text) =>
        type == typeof(Guid) ? Guid.Parse(text) : Convert.ChangeType(text, type, CultureInfo.InvariantCulture)!;

    private static object Create(Type id, object raw) =>
        id.GetConstructor([raw.GetType()])!.Invoke([raw]) ?? throw new InvalidOperationException();
}
