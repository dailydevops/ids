namespace NetEvolve.Ids.Tests.Unit.Generator;

using Microsoft.CodeAnalysis;

public class DebuggerAttributeTests
{
    private const string DebuggerDisplay = "System.Diagnostics.DebuggerDisplayAttribute";
    private const string DebuggerStepThrough = "System.Diagnostics.DebuggerStepThroughAttribute";
    private const string DebuggerNonUserCode = "System.Diagnostics.DebuggerNonUserCodeAttribute";

    [Test]
    [Arguments("int", "")]
    [Arguments("long", "")]
    [Arguments("string", "")]
    [Arguments("System.Guid", "")]
    [Arguments("int", "private static int NormalizeInput(int value) => value;")]
    [Arguments("string", "private static string? Validate(string value) => value.Length == 0 ? \"empty\" : null;")]
    public async Task Id_Generated_CarriesTheThreeAttributesOnceOnTheTypeAndNotOnItsMembers(
        string backingType,
        string hooks,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source = $$"""
            using NetEvolve.Ids;

            namespace Shop;

            [Id<{{backingType}}>]
            [IdSupportSystemTextJson]
            public partial struct OrderId
            {
                {{hooks}}
                public string Handwritten() => "x";
            }
            """;
        var (updated, id) = Generate(source, "Shop.OrderId", cancellationToken);

        _ = await Assert.That(Errors(updated)).IsEmpty();
        _ = await Assert.That(Count(id, DebuggerDisplay)).IsEqualTo(1);
        _ = await Assert.That(Count(id, DebuggerStepThrough)).IsEqualTo(1);
        _ = await Assert.That(Count(id, DebuggerNonUserCode)).IsEqualTo(1);

        // A field needs no function evaluation, so the value shows in a dump as well.
        var display = id.GetAttributes().Single(a => a.AttributeClass?.ToDisplayString() == DebuggerDisplay);
        _ = await Assert.That(display.ConstructorArguments[0].Value).IsEqualTo("{_value}");
        _ = await Assert.That(id.GetMembers("_value").OfType<IFieldSymbol>().Count()).IsEqualTo(1);

        // One attribute per member is what costs compile time; the type covers them.
        var members = id.GetMembers().Where(m => !m.IsImplicitlyDeclared).ToList();
        _ = await Assert.That(members.Count).IsGreaterThan(20);
        foreach (var member in members)
        {
            _ = await Assert.That(Count(member, DebuggerDisplay)).IsEqualTo(0).Because($"{member}");
            _ = await Assert.That(Count(member, DebuggerStepThrough)).IsEqualTo(0).Because($"{member}");
            _ = await Assert.That(Count(member, DebuggerNonUserCode)).IsEqualTo(0).Because($"{member}");
        }
    }

    [Test]
    [Arguments("[System.Diagnostics.DebuggerDisplay(\"user\")]", true, false, false)]
    [Arguments("[global::System.Diagnostics.DebuggerDisplayAttribute(\"user\")]", true, false, false)]
    [Arguments("[DebuggerDisplay(\"user\")]", true, false, false)]
    [Arguments("[Diagnostics.DebuggerDisplay(\"user\")]", true, false, false)]
    [Arguments("[Display(\"user\")]", true, false, false)]
    [Arguments("[DebuggerStepThrough]", false, true, false)]
    [Arguments("[System.Diagnostics.DebuggerStepThroughAttribute]", false, true, false)]
    [Arguments("[Step]", false, true, false)]
    [Arguments("[DebuggerNonUserCode]", false, false, true)]
    [Arguments("[Diagnostics.DebuggerNonUserCodeAttribute]", false, false, true)]
    [Arguments("[NonUser]", false, false, true)]
    [Arguments("[DebuggerStepThrough, DebuggerNonUserCode]", false, true, true)]
    [Arguments("[Display(\"user\"), Step, NonUser]", true, true, true)]
    public async Task Id_UserAlreadyHasAttributes_AreNotRepeatedAndTheOthersAreStillGenerated(
        string userAttributes,
        bool userDisplay,
        bool userStepThrough,
        bool userNonUserCode,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source = $$"""
            using System.Diagnostics;
            using Diagnostics = System.Diagnostics;
            using Display = System.Diagnostics.DebuggerDisplayAttribute;
            using Step = System.Diagnostics.DebuggerStepThroughAttribute;
            using NonUser = System.Diagnostics.DebuggerNonUserCodeAttribute;
            using NetEvolve.Ids;

            namespace Shop;

            {{userAttributes}}
            [Id<int>]
            public partial struct OrderId { }
            """;
        var (updated, id) = Generate(source, "Shop.OrderId", cancellationToken);

        // A repeated attribute would be CS0579.
        _ = await Assert.That(Errors(updated)).IsEmpty();
        var userTree = updated.SyntaxTrees.First();
        foreach (
            var (name, fromUser) in new[]
            {
                (DebuggerDisplay, userDisplay),
                (DebuggerStepThrough, userStepThrough),
                (DebuggerNonUserCode, userNonUserCode),
            }
        )
        {
            // The attribute of the user is the one that stays.
            var attribute = id.GetAttributes().Single(a => a.AttributeClass?.ToDisplayString() == name);
            _ = await Assert
                .That(attribute.ApplicationSyntaxReference?.SyntaxTree == userTree)
                .IsEqualTo(fromUser)
                .Because(name);
        }
    }

    [Test]
    [Arguments("namespace Shop { [Id<int>] public partial struct OrderId { } }", "Shop.OrderId")]
    [Arguments("[Id<string>] partial struct OrderId { }", "OrderId")]
    [Arguments(
        "namespace Shop { public partial class Outer { [Id<System.Guid>] internal partial struct OrderId { } } }",
        "Shop.Outer+OrderId"
    )]
    public async Task Id_NestedAndGlobalDeclarations_CarryTheAttributesOnce(
        string declaration,
        string metadataName,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (updated, id) = Generate("using NetEvolve.Ids;\n" + declaration, metadataName, cancellationToken);

        _ = await Assert.That(Errors(updated)).IsEmpty();
        _ = await Assert.That(Count(id, DebuggerDisplay)).IsEqualTo(1);
        _ = await Assert.That(Count(id, DebuggerStepThrough)).IsEqualTo(1);
        _ = await Assert.That(Count(id, DebuggerNonUserCode)).IsEqualTo(1);
    }

    private static (Compilation Compilation, INamedTypeSymbol Id) Generate(
        string source,
        string metadataName,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation("Consumer", source, cancellationToken: cancellationToken);
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);
        return (updated, updated.GetTypeByMetadataName(metadataName)!);
    }

    private static List<Diagnostic> Errors(Compilation compilation) =>
        [.. compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error)];

    private static int Count(ISymbol symbol, string name) =>
        symbol.GetAttributes().Count(a => a.AttributeClass?.ToDisplayString() == name);
}
