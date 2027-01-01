namespace NetEvolve.Ids.Tests.Unit.Declarations;

using System.Reflection;
using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Declarations;
using NetEvolve.Ids.Generator;
using NetEvolve.Ids.Infrastructure;
using NetEvolve.Ids.Tests.Unit.Generator;

/// <summary>Keeps the validity rules and the diagnostics of a declaration in step.</summary>
public class DeclarationValidityTests
{
    [Test]
    [Arguments("NEID0001", "[Id<int>] struct OrderId;")]
    [Arguments("NEID0002", "[Id<int>] partial class OrderId;")]
    [Arguments("NEID0002", "[Id<int>] partial record struct OrderId;")]
    [Arguments("NEID0002", "[Id<int>] ref partial struct OrderId;")]
    [Arguments("NEID0003", "[Id<int>] partial struct OrderId<T>;")]
    [Arguments("NEID0003", "partial class Outer<T> { [Id<int>] partial struct OrderId; }")]
    [Arguments("NEID0004", "class Outer { [Id<int>] partial struct OrderId; }")]
    [Arguments("NEID0004", "partial class Outer { struct Middle { [Id<int>] partial struct OrderId; } }")]
    [Arguments("NEID0005", "[Id<int>] [Id<long>] partial struct OrderId;")]
    [Arguments("NEID0007", "partial class Outer { [Id<int>] private partial struct OrderId; }")]
    [Arguments("NEID0007", "partial class Outer { [Id<int>] partial struct OrderId; }")]
    [Arguments("NEID0007", "partial class Outer { [Id<int>] protected partial struct OrderId; }")]
    [Arguments("NEID0007", "partial class Outer { [Id<int>] private protected partial struct OrderId; }")]
    [Arguments("NEID0007", "partial class Outer { [Id<int>] protected internal partial struct OrderId; }")]
    [Arguments(
        "NEID0007",
        "public partial class Outer { private partial class Middle { [Id<int>] public partial struct OrderId; } }"
    )]
    [Arguments("NEID0010", "[Id<decimal>] partial struct OrderId;")]
    public async Task Declaration_ReportingAnError_IsNotValidAndHasLocations(
        string id,
        string declaration,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "DiagnosticTests",
            "using NetEvolve.Ids;\n" + declaration,
            cancellationToken: cancellationToken
        );
        var result = GeneratorHarness
            .CreateTrackingDriver()
            .RunGenerators(compilation, cancellationToken)
            .GetRunResult()
            .Results.Single();

        var errors = result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
        _ = await Assert.That(errors.Select(d => d.Id)).Contains(id);
        _ = await Assert
            .That(errors.All(d => d.Location.Kind != LocationKind.None && d.Location.SourceSpan.Length > 0))
            .IsTrue();

        var model = (IdDeclaration)result.TrackedSteps[TrackingNames.Declarations].Single().Outputs.Single().Value;
        _ = await Assert.That(DeclarationRules.IsValid(model)).IsFalse();
        _ = await Assert.That(model.Location).IsNotEqualTo(SourceLocation.None);
        _ = await Assert.That(model.BackingTypeLocation).IsNotEqualTo(SourceLocation.None);
        _ = await Assert
            .That(model.DuplicateAttributeLocations.AsImmutableArray().Contains(SourceLocation.None))
            .IsFalse();
    }

    [Test]
    public async Task Rules_EveryDescriptor_IsCoveredByAnInvalidDeclaration(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var covered = typeof(DeclarationValidityTests)
            .GetMethod(nameof(Declaration_ReportingAnError_IsNotValidAndHasLocations))!
            .GetCustomAttributesData()
            .Where(a => a.AttributeType.Name == "ArgumentsAttribute")
            .Select(a =>
                (string)((IReadOnlyList<CustomAttributeTypedArgument>)a.ConstructorArguments[0].Value!)[0].Value!
            );

        _ = await Assert.That(DeclarationRules.Descriptors.Select(d => d.Id).Except(covered)).IsEmpty();
    }

    // The compiler rejects the attribute on an enum. The model must still describe it as no struct instead of failing.
    [Test]
    public async Task Build_Enum_IsNoPlainPartialStruct(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (compilation, _) = GeneratorHarness.Run(
            GeneratorHarness.CreateCompilation(
                "EnumTests",
                "using NetEvolve.Ids;\n[Id<int>] public enum OrderId { }",
                cancellationToken: cancellationToken
            ),
            cancellationToken
        );
        var symbol = compilation.GetTypeByMetadataName("OrderId")!;
        var attributes = IdDeclarationFactory.Scan(
            symbol,
            symbol.GetAttributes().Single().AttributeClass!.OriginalDefinition
        );

        var declaration = IdDeclarationFactory.Build(symbol, attributes, cancellationToken);

        _ = await Assert.That(declaration.Keyword).IsEqualTo("type");
        _ = await Assert.That(declaration.IsPartial).IsFalse();
        _ = await Assert.That(DeclarationRules.IsValid(declaration)).IsFalse();
    }
}
