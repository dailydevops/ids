namespace NetEvolve.Ids.Tests.Unit.Foreign;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NetEvolve.Ids.Declarations;
using NetEvolve.Ids.Foreign;
using NetEvolve.Ids.Generator;
using NetEvolve.Ids.Infrastructure;
using NetEvolve.Ids.Integration;
using NetEvolve.Ids.Tests.Unit.Generator;

public class ForeignIdPipelineTests
{
    private static string Domain(string backing) =>
        $"using NetEvolve.Ids;\nnamespace Domain {{ [Id<{backing}>] public partial struct OrderId; }}";

    private const string Request = "using NetEvolve.Ids;\n[assembly: IdSupportEntityFramework<Domain.OrderId>]";

    [Test]
    public async Task Pipeline_UnrelatedEdit_LeavesEveryForeignStepAndOutputCached(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (driver, compilation) = Start(cancellationToken);
        var edited = compilation.ReplaceSyntaxTree(
            compilation.SyntaxTrees.Last(),
            CSharpSyntaxTree.ParseText("class Unrelated { int Changed; }", cancellationToken: cancellationToken)
        );

        var result = driver.RunGenerators(edited, cancellationToken).GetRunResult().Results.Single();

        foreach (
            var name in new[]
            {
                TrackingNames.ForeignRequests,
                TrackingNames.ForeignModels,
                TrackingNames.ForeignResolvedModels,
            }
        )
        {
            var reasons = Reasons(result, name);
            _ = await Assert.That(reasons).IsNotEmpty();
            _ = await Assert
                .That(
                    reasons.Where(r => r is not (IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged))
                )
                .IsEmpty();
        }

        var outputs = result
            .TrackedOutputSteps.SelectMany(step => step.Value)
            .SelectMany(step => step.Outputs)
            .Select(o => o.Reason)
            .ToList();
        _ = await Assert
            .That(outputs.Where(r => r is not (IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged)))
            .IsEmpty();
    }

    [Test]
    public async Task Pipeline_EditShiftingTheRequest_KeepsModelsAndRegistrationUnchanged(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (driver, compilation) = Start(cancellationToken);
        var edited = compilation.ReplaceSyntaxTree(
            compilation.SyntaxTrees.First(),
            CSharpSyntaxTree.ParseText("// shifts every span below\n" + Request, cancellationToken: cancellationToken)
        );

        var result = driver.RunGenerators(edited, cancellationToken).GetRunResult().Results.Single();

        // The position is part of the request (diagnostics need it) but of nothing downstream.
        _ = await Assert
            .That(Reasons(result, TrackingNames.ForeignRequests).Single())
            .IsEqualTo(IncrementalStepRunReason.Modified);
        _ = await Assert
            .That(Reasons(result, TrackingNames.ForeignModels).Single())
            .IsEqualTo(IncrementalStepRunReason.Unchanged);
        _ = await Assert
            .That(Reasons(result, TrackingNames.ForeignResolvedModels).Single())
            .IsEqualTo(IncrementalStepRunReason.Cached);
        _ = await Assert
            .That(Reasons(result, TrackingNames.Conventions).Single())
            .IsIn(IncrementalStepRunReason.Cached, IncrementalStepRunReason.Unchanged);
    }

    [Test]
    public async Task Pipeline_ChangeOfTheReferencedId_ModifiesModelAndRegistration(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (driver, compilation) = Start(cancellationToken);
        var original = compilation.References.Last();
        var changed = MetadataReference.CreateFromImage(
            GeneratorHarness.EmitDomain(
                "Domain" + Guid.NewGuid().ToString("N"),
                Domain("long"),
                cancellationToken: cancellationToken
            )
        );

        var result = driver
            .RunGenerators(compilation.ReplaceReference(original, changed), cancellationToken)
            .GetRunResult()
            .Results.Single();

        _ = await Assert
            .That(Reasons(result, TrackingNames.ForeignRequests).Single())
            .IsEqualTo(IncrementalStepRunReason.Modified);
        _ = await Assert
            .That(Reasons(result, TrackingNames.ForeignModels).Single())
            .IsEqualTo(IncrementalStepRunReason.Modified);
        _ = await Assert
            .That(Reasons(result, TrackingNames.ForeignResolvedModels).Single())
            .IsEqualTo(IncrementalStepRunReason.Modified);
        var model = (ResolvedDeclaration)
            result.TrackedSteps[TrackingNames.ForeignResolvedModels].Single().Outputs.Single().Value;
        _ = await Assert.That(model.Declaration.BackingType).IsEqualTo("long");
        _ = await Assert.That(model.Declaration.IsForeign).IsTrue();
    }

    [Test]
    public async Task Pipeline_AddedLocalId_KeepsTheForeignResolvedModelCached(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (driver, compilation) = Start(cancellationToken);
        var edited = compilation.ReplaceSyntaxTree(
            compilation.SyntaxTrees.Last(),
            CSharpSyntaxTree.ParseText(
                "[NetEvolve.Ids.Id<int>] public partial struct LocalId;",
                cancellationToken: cancellationToken
            )
        );

        var result = driver.RunGenerators(edited, cancellationToken).GetRunResult().Results.Single();

        _ = await Assert
            .That(Reasons(result, TrackingNames.ForeignResolvedModels).Single())
            .IsEqualTo(IncrementalStepRunReason.Cached);
        _ = await Assert
            .That(Reasons(result, TrackingNames.Conventions).Single())
            .IsEqualTo(IncrementalStepRunReason.Modified);
    }

    [Test]
    public async Task Pipeline_AdditionalRequestForTheSameId_MergesIntoOneModel(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (driver, compilation) = Start(cancellationToken);
        var edited = compilation.ReplaceSyntaxTree(
            compilation.SyntaxTrees.First(),
            CSharpSyntaxTree.ParseText(
                Request + "\n[assembly: IdSupportSystemTextJson<Domain.OrderId>]",
                cancellationToken: cancellationToken
            )
        );

        var result = driver.RunGenerators(edited, cancellationToken).GetRunResult().Results.Single();

        var model =
            (EquatableArray<ForeignModel>)
                result.TrackedSteps[TrackingNames.ForeignModels].Single().Outputs.Single().Value;
        _ = await Assert
            .That(Reasons(result, TrackingNames.ForeignModels).Single())
            .IsEqualTo(IncrementalStepRunReason.Modified);
        _ = await Assert
            .That(model.AsImmutableArray().Single().Requested)
            .IsEqualTo(Integrations.EntityFramework | Integrations.SystemTextJson);
    }

    [Test]
    public async Task Model_OfAForeignId_IsEqualByValueAndCarriesNoLocation(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (driver, _) = Start(cancellationToken);
        var first = ModelOf(driver);
        var (secondDriver, _) = Start(cancellationToken);
        var second = ModelOf(secondDriver);

        _ = await Assert.That(ReferenceEquals(first, second)).IsFalse();
        _ = await Assert.That(first).IsEqualTo(second);
        _ = await Assert.That(first.GetHashCode()).IsEqualTo(second.GetHashCode());
        _ = await Assert.That(first.Declaration.Location).IsEqualTo(SourceLocation.None);
    }

    private static ForeignModel ModelOf(GeneratorDriver driver) =>
        (
            (EquatableArray<ForeignModel>)
                driver
                    .GetRunResult()
                    .Results.Single()
                    .TrackedSteps[TrackingNames.ForeignModels]
                    .Single()
                    .Outputs.Single()
                    .Value
        )
            .AsImmutableArray()
            .Single();

    private static List<IncrementalStepRunReason> Reasons(GeneratorRunResult result, string trackingName) =>
        [.. result.TrackedSteps[trackingName].SelectMany(step => step.Outputs).Select(output => output.Reason)];

    private static (GeneratorDriver Driver, CSharpCompilation Compilation) Start(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var domain = GeneratorHarness.EmitDomain(
            "Domain" + Guid.NewGuid().ToString("N"),
            Domain("int"),
            cancellationToken: cancellationToken
        );
        var compilation = GeneratorHarness
            .CreateCompilation(
                "Infra",
                Request,
                [.. GeneratorHarness.EfCoreReferences(), MetadataReference.CreateFromImage(domain)],
                cancellationToken
            )
            .AddSyntaxTrees(CSharpSyntaxTree.ParseText("class Unrelated { }", cancellationToken: cancellationToken));
        return (GeneratorHarness.CreateTrackingDriver().RunGenerators(compilation, cancellationToken), compilation);
    }
}
