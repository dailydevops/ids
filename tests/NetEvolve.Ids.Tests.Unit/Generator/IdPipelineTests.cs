namespace NetEvolve.Ids.Tests.Unit.Generator;

using System.Collections.Immutable;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NetEvolve.Ids.Declarations;
using NetEvolve.Ids.Foreign;
using NetEvolve.Ids.Generator;
using NetEvolve.Ids.Infrastructure;
using NetEvolve.Ids.Tests.Unit.Integration;

public class IdPipelineTests
{
    [Test]
    [Arguments("[Id<int>] partial struct OrderId;", null, "", "OrderId")]
    [Arguments("namespace Shop { [Id<int>] partial struct OrderId; }", "Shop", "", "OrderId")]
    [Arguments("namespace Shop.Orders; [Id<int>] partial struct OrderId;", "Shop.Orders", "", "OrderId")]
    [Arguments("partial class Outer { [Id<int>] partial struct OrderId; }", null, "Outer", "OrderId")]
    [Arguments(
        "namespace Shop; partial class Outer { partial struct Middle { [Id<int>] partial struct OrderId; } }",
        "Shop",
        "Outer.Middle",
        "OrderId"
    )]
    public async Task Pipeline_Declaration_IsDiscovered(
        string declaration,
        string? expectedNamespace,
        string expectedContainingTypes,
        string expectedName,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var model = Discover("using NetEvolve.Ids;\n" + declaration, cancellationToken).Single();

        _ = await Assert.That(model.Namespace).IsEqualTo(expectedNamespace);
        _ = await Assert
            .That(string.Join(".", model.ContainingTypes.AsImmutableArray().Select(t => t.Name)))
            .IsEqualTo(expectedContainingTypes);
        _ = await Assert.That(model.Name).IsEqualTo(expectedName);
    }

    [Test]
    public async Task Pipeline_Declaration_CarriesAccessibilityBackingTypeAndDeclaredMembers(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var model = Discover(
                """
                using NetEvolve.Ids;

                namespace Shop;

                public partial class Outer
                {
                    [Id<System.Guid>]
                    internal partial struct OrderId
                    {
                        private int _extra;

                        public string Label => "x";

                        public void Touch() { }
                    }
                }
                """,
                cancellationToken
            )
            .Single();

        _ = await Assert.That(model.Accessibility).IsEqualTo(Accessibility.Internal);
        _ = await Assert.That(model.BackingType).IsEqualTo("global::System.Guid");
        _ = await Assert.That(model.Keyword).IsEqualTo("struct");
        _ = await Assert.That(model.IsPartial).IsTrue();
        _ = await Assert
            .That(model.DeclaredMembers.AsImmutableArray())
            .IsEquivalentTo(["N:_extra", "N:Label", "M:Touch()"]);
        var outer = model.ContainingTypes.AsImmutableArray().Single();
        _ = await Assert.That(outer.Name).IsEqualTo("Outer");
        _ = await Assert.That(outer.Keyword).IsEqualTo("class");
        _ = await Assert.That(outer.Accessibility).IsEqualTo(Accessibility.Public);
        _ = await Assert.That(outer.IsPartial).IsTrue();
    }

    [Test]
    [Arguments("int", "int")]
    [Arguments("string", "string")]
    [Arguments("System.Guid", "global::System.Guid")]
    public async Task Pipeline_BackingType_IsFullyQualified(
        string argument,
        string expected,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var model = Discover($"using NetEvolve.Ids;\n[Id<{argument}>] partial struct OrderId;", cancellationToken)
            .Single();

        _ = await Assert.That(model.BackingType).IsEqualTo(expected);
    }

    [Test]
    public async Task Model_FromEqualSources_IsEqualByValue(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        const string Source =
            "using NetEvolve.Ids;\nnamespace Shop { partial class Outer { [Id<int>] partial struct OrderId { int _a; } } }";

        var first = Discover(Source, cancellationToken).Single();
        var second = Discover(Source, cancellationToken).Single();

        _ = await Assert.That(ReferenceEquals(first, second)).IsFalse();
        _ = await Assert.That(first).IsEqualTo(second);
        _ = await Assert.That(first.GetHashCode()).IsEqualTo(second.GetHashCode());
    }

    [Test]
    public async Task Model_WithDifferentMembers_IsNotEqual(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var first = Discover("using NetEvolve.Ids;\n[Id<int>] partial struct OrderId { int _a; }", cancellationToken)
            .Single();
        var second = Discover("using NetEvolve.Ids;\n[Id<int>] partial struct OrderId { int _b; }", cancellationToken)
            .Single();

        _ = await Assert.That(first).IsNotEqualTo(second);
    }

    [Test]
    public async Task EquatableArray_ComparesElementsByValue()
    {
        var first = new EquatableArray<string>(["a", "b"]);
        var second = new EquatableArray<string>(ImmutableArray.Create("a", "b"));

        _ = await Assert.That(first).IsEqualTo(second);
        _ = await Assert.That(first.GetHashCode()).IsEqualTo(second.GetHashCode());
        _ = await Assert.That(first).IsNotEqualTo(new EquatableArray<string>(["a", "c"]));
        _ = await Assert.That(first).IsNotEqualTo(new EquatableArray<string>(["a"]));
        _ = await Assert.That(default(EquatableArray<string>)).IsEqualTo(new EquatableArray<string>([]));
        _ = await Assert
            .That(default(EquatableArray<string>).GetHashCode())
            .IsEqualTo(new EquatableArray<string>([]).GetHashCode());
    }

    // The builder of the containing types is only worth its allocation for a nested ID. An empty array and a default one
    // compare equal, so only the wrapped array tells whether one was built.
    [Test]
    public async Task Model_WithoutContainingType_WrapsNoArray(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var model = Discover("using NetEvolve.Ids;\n[Id<int>] partial struct OrderId;", cancellationToken).Single();

        var array =
            (ImmutableArray<ContainingType>)
                typeof(EquatableArray<ContainingType>)
                    .GetField("_array", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .GetValue(model.ContainingTypes)!;

        _ = await Assert.That(array.IsDefault).IsTrue();
        _ = await Assert.That(model.ContainingTypes).IsEqualTo(new EquatableArray<ContainingType>([]));
    }

    [Test]
    [Arguments(typeof(IdDeclaration))]
    [Arguments(typeof(ContainingType))]
    [Arguments(typeof(SourceLocation))]
    [Arguments(typeof(ForeignRequest))]
    [Arguments(typeof(ForeignModel))]
    public async Task Model_HoldsNoRoslynReferences(Type modelType)
    {
        ArgumentNullException.ThrowIfNull(modelType);
        var offending = modelType
            .GetProperties()
            .Select(p => p.PropertyType)
            .Where(t =>
                typeof(ISymbol).IsAssignableFrom(t)
                || typeof(SyntaxNode).IsAssignableFrom(t)
                || typeof(Compilation).IsAssignableFrom(t)
                || typeof(Location).IsAssignableFrom(t)
                || (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(ImmutableArray<>))
            )
            .ToList();

        _ = await Assert.That(offending).IsEmpty();
    }

    [Test]
    public async Task Pipeline_SharedFiles_CombineWithOneAssemblyNameStep(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (driver, _) = Start(cancellationToken);
        var steps = driver.GetRunResult().Results.Single().TrackedSteps;

        // Each of these steps combines its IDs (first input) with the assembly name (second input). The JSON schema step
        // combines that pair with another input, so the name is one level further up.
        var names = new[]
        {
            TrackingNames.Conventions,
            TrackingNames.JsonConverters,
            TrackingNames.OpenApiSchemas,
            TrackingNames.NSwagSchemas,
            TrackingNames.SwashbuckleSchemas,
            TrackingNames.DapperTypeHandlers,
            TrackingNames.MessagePackFormatters,
            TrackingNames.SerilogDestructuring,
        }
            .Select(name => steps[name].Single().Inputs[1].Source)
            .Append(steps[TrackingNames.JsonSchemas].Single().Inputs[0].Source.Inputs[1].Source)
            .ToList();

        _ = await Assert.That(names.Select(step => step.Outputs.Single().Value)).All(value => value is "Synthetic");
        _ = await Assert.That(names.Distinct().Count()).IsEqualTo(1);
    }

    [Test]
    public async Task Pipeline_UnrelatedEdit_LeavesAllStepsCachedOrUnchanged(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (driver, compilation) = Start(cancellationToken);
        var edited = compilation.ReplaceSyntaxTree(
            compilation.SyntaxTrees.Last(),
            TestSyntaxTree.ParseText("class Unrelated { int Changed; }", cancellationToken: cancellationToken)
        );

        var result = driver.RunGenerators(edited, cancellationToken).GetRunResult().Results.Single();

        // Roslyn's own input steps (Compilation, the attribute lookup grouping) change with every edit by design;
        // every step this generator defines, including its outputs, must be reused.
        var reasons = result
            .TrackedSteps[TrackingNames.Declarations]
            .Concat(result.TrackedOutputSteps.SelectMany(step => step.Value))
            .SelectMany(step => step.Outputs)
            .Select(output => output.Reason)
            .ToList();
        _ = await Assert.That(reasons).IsNotEmpty();
        _ = await Assert
            .That(reasons.Where(r => r is not (IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged)))
            .IsEmpty();
    }

    [Test]
    [Arguments("", false, false)]
    [Arguments("[System.CodeDom.Compiler.GeneratedCode(\"x\", \"1\")]", true, false)]
    [Arguments("[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]", false, true)]
    [Arguments("[A.GeneratedCodeAttribute(\"x\", \"1\"), ExcludeFromCodeCoverage]", true, true)]
    public async Task Pipeline_UserAttributes_AreRecordedAndCachedAcrossUnrelatedEdits(
        string attributes,
        bool generatedCode,
        bool coverage,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source =
            "using NetEvolve.Ids;\nusing A = System.CodeDom.Compiler;\nusing System.Diagnostics.CodeAnalysis;\n"
            + attributes
            + "\n[Id<int>] partial struct OrderId;";
        var compilation = GeneratorHarness
            .CreateCompilation("Synthetic", source, cancellationToken: cancellationToken)
            .AddSyntaxTrees(TestSyntaxTree.ParseText("class Unrelated { }", cancellationToken: cancellationToken));
        var driver = GeneratorHarness.CreateTrackingDriver().RunGenerators(compilation, cancellationToken);
        var model =
            driver
                .GetRunResult()
                .Results.Single()
                .TrackedSteps[TrackingNames.Declarations]
                .Single()
                .Outputs.Single()
                .Value as IdDeclaration;
        _ = await Assert.That(model!.HasGeneratedCodeAttribute).IsEqualTo(generatedCode);
        _ = await Assert.That(model.HasExcludeFromCodeCoverageAttribute).IsEqualTo(coverage);

        var edited = compilation.ReplaceSyntaxTree(
            compilation.SyntaxTrees.Last(),
            TestSyntaxTree.ParseText("class Unrelated { int Changed; }", cancellationToken: cancellationToken)
        );
        var result = driver.RunGenerators(edited, cancellationToken).GetRunResult().Results.Single();
        var reasons = result
            .TrackedSteps[TrackingNames.Declarations]
            .Concat(result.TrackedOutputSteps.SelectMany(step => step.Value))
            .SelectMany(step => step.Outputs)
            .Select(output => output.Reason);
        _ = await Assert
            .That(reasons.Where(r => r is not (IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged)))
            .IsEmpty();
    }

    [Test]
    public async Task Pipeline_EditShiftingDeclaration_KeepsGenerationModelUnchanged(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (driver, compilation) = Start(cancellationToken);
        var edited = compilation.ReplaceSyntaxTree(
            compilation.SyntaxTrees.First(),
            TestSyntaxTree.ParseText(
                "using NetEvolve.Ids;\n// shifts every span below\n[Id<int>] partial struct OrderId;",
                cancellationToken: cancellationToken
            )
        );

        var result = driver.RunGenerators(edited, cancellationToken).GetRunResult().Results.Single();

        // A valid ID carries no source location, so the model stays equal and nothing downstream runs again.
        _ = await Assert
            .That(result.TrackedSteps[TrackingNames.Declarations].Single().Outputs.Single().Reason)
            .IsIn(IncrementalStepRunReason.Unchanged, IncrementalStepRunReason.Cached);
        _ = await Assert
            .That(result.TrackedSteps[TrackingNames.GenerationModels].Single().Outputs.Single().Reason)
            .IsEqualTo(IncrementalStepRunReason.Cached);
    }

    [Test]
    public async Task Pipeline_EditShiftingDeclaration_KeepsDapperRegistrationAndMergedNodeCached(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Synthetic",
            "using NetEvolve.Ids;\n[Id<int>] partial struct OrderId;",
            [GeneratorHarness.CreateReference(DapperReferences.Current, cancellationToken)],
            cancellationToken
        );
        var driver = GeneratorHarness.CreateTrackingDriver().RunGenerators(compilation, cancellationToken);
        var edited = compilation.ReplaceSyntaxTree(
            compilation.SyntaxTrees.First(),
            TestSyntaxTree.ParseText(
                "using NetEvolve.Ids;\n// shifts every span below\n[Id<int>] partial struct OrderId;",
                cancellationToken: cancellationToken
            )
        );

        var result = driver.RunGenerators(edited, cancellationToken).GetRunResult().Results.Single();

        foreach (
            var name in new[]
            {
                TrackingNames.Declarations,
                TrackingNames.AllResolvedModels,
                TrackingNames.DapperTypeHandlers,
            }
        )
        {
            var reasons = result.TrackedSteps[name].SelectMany(step => step.Outputs).Select(o => o.Reason).ToList();
            _ = await Assert.That(reasons).IsNotEmpty();
            _ = await Assert
                .That(
                    reasons.Where(r => r is not (IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged))
                )
                .IsEmpty();
        }
    }

    [Test]
    [Arguments("[Id<int>] struct OrderId;", "NEID0001")]
    [Arguments("[Id<int>] [IdSupportEntityFramework] partial struct OrderId;", "NEID0009")]
    public async Task Pipeline_EditShiftingInvalidDeclaration_ReportsDiagnosticAtShiftedLocation(
        string declaration,
        string expectedId,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Synthetic",
            "using NetEvolve.Ids;\n" + declaration,
            cancellationToken: cancellationToken
        );
        var driver = GeneratorHarness.CreateTrackingDriver().RunGenerators(compilation, cancellationToken);
        var edited = compilation.ReplaceSyntaxTree(
            compilation.SyntaxTrees.First(),
            TestSyntaxTree.ParseText(
                "using NetEvolve.Ids;\n// shifts every span below\n" + declaration,
                cancellationToken: cancellationToken
            )
        );

        var first = driver.GetRunResult().Diagnostics.Single(d => d.Id == expectedId);
        var second = driver
            .RunGenerators(edited, cancellationToken)
            .GetRunResult()
            .Diagnostics.Single(d => d.Id == expectedId);

        _ = await Assert.That(first.Location.GetLineSpan().StartLinePosition.Line).IsEqualTo(1);
        _ = await Assert.That(second.Location.GetLineSpan().StartLinePosition.Line).IsEqualTo(2);
    }

    [Test]
    public async Task Pipeline_EditOfDeclaration_ProducesModifiedModel(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (driver, compilation) = Start(cancellationToken);
        var edited = compilation.ReplaceSyntaxTree(
            compilation.SyntaxTrees.First(),
            TestSyntaxTree.ParseText(
                "using NetEvolve.Ids;\n[Id<long>] partial struct OrderId;",
                cancellationToken: cancellationToken
            )
        );

        var result = driver.RunGenerators(edited, cancellationToken).GetRunResult().Results.Single();

        var (value, reason) = result.TrackedSteps[TrackingNames.Declarations].Single().Outputs.Single();
        _ = await Assert.That(reason).IsEqualTo(IncrementalStepRunReason.Modified);
        _ = await Assert.That(((IdDeclaration)value).BackingType).IsEqualTo("long");
    }

    [Test]
    [Arguments("int")]
    [Arguments("System.Guid")]
    [Arguments("string")]
    public async Task Pipeline_SupportedBackingType_IsFlaggedAsSupported(
        string argument,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var model = Discover($"using NetEvolve.Ids;\n[Id<{argument}>] partial struct OrderId;", cancellationToken)
            .Single();

        _ = await Assert.That(model.BackingIsSupported).IsTrue();
    }

    [Test]
    [Arguments("decimal")]
    [Arguments("Bare")]
    [Arguments("Holder")]
    public async Task Pipeline_UnsupportedBackingType_IsFlaggedAsUnsupported(
        string argument,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var model = Discover(
                $"using NetEvolve.Ids;\nstruct Bare {{ }}\nclass Holder {{ }}\n[Id<{argument}>] partial struct OrderId;",
                cancellationToken
            )
            .Single();

        _ = await Assert.That(model.BackingIsSupported).IsFalse();
        _ = await Assert.That(model.HasUnsupportedBackingType).IsTrue();
    }

    [Test]
    public async Task Pipeline_AssemblyLevelIntegrationAttribute_StaysCachedOnUnrelatedEdit(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness
            .CreateCompilation(
                "Synthetic",
                "using NetEvolve.Ids;\n[assembly: IdAutoGeneration(false)]\n[assembly: IdSupportTypeConverter]\n[Id<int>] partial struct OrderId;",
                cancellationToken: cancellationToken
            )
            .AddSyntaxTrees(TestSyntaxTree.ParseText("class Unrelated { }", cancellationToken: cancellationToken));
        var driver = GeneratorHarness.CreateTrackingDriver().RunGenerators(compilation, cancellationToken);
        var edited = compilation.ReplaceSyntaxTree(
            compilation.SyntaxTrees.Last(),
            TestSyntaxTree.ParseText("class Unrelated { int Changed; }", cancellationToken: cancellationToken)
        );

        var result = driver.RunGenerators(edited, cancellationToken).GetRunResult().Results.Single();

        var reasons = result
            .TrackedSteps[TrackingNames.Integrations]
            .SelectMany(step => step.Outputs)
            .Select(output => output.Reason)
            .ToList();
        _ = await Assert.That(reasons).IsNotEmpty();
        _ = await Assert
            .That(reasons.Where(r => r is not (IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged)))
            .IsEmpty();
    }

    [Test]
    public async Task Pipeline_EditShiftingAssemblyLevelRequests_KeepsModelsCachedAndReportsAtShiftedLocation(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        // EF Core and the TypeConverter are referenced, Newtonsoft.Json and Dapper are not.
        const string Requests = """
            using NetEvolve.Ids;
            [assembly: IdSupportTypeConverter]
            [assembly: IdSupportEntityFramework]
            [assembly: IdSupportNewtonsoftJson]
            [assembly: IdSupportEntityFramework<Domain.OrderId>]
            [assembly: IdSupportEntityFramework<Domain.CustomerId>]
            [assembly: IdSupportDapper<Domain.OrderId>]
            [assembly: IdSupportEntityFramework<Domain.NotAnId>]
            """;
        var domain = GeneratorHarness.EmitDomain(
            "Domain" + Guid.NewGuid().ToString("N"),
            "using NetEvolve.Ids;\nnamespace Domain { [Id<int>] public partial struct OrderId; [Id<long>] public partial struct CustomerId; public struct NotAnId { } }",
            cancellationToken: cancellationToken
        );
        var compilation = GeneratorHarness
            .CreateCompilation(
                "Infra",
                "using NetEvolve.Ids;\n[Id<int>] partial struct LocalId;\n[Id<System.Guid>] partial struct OtherId;",
                [.. GeneratorHarness.EfCoreReferences(), MetadataReference.CreateFromImage(domain)],
                cancellationToken
            )
            .AddSyntaxTrees(TestSyntaxTree.ParseText(Requests, cancellationToken: cancellationToken));
        var driver = GeneratorHarness.CreateTrackingDriver().RunGenerators(compilation, cancellationToken);
        var edited = compilation.ReplaceSyntaxTree(
            compilation.SyntaxTrees.Last(),
            TestSyntaxTree.ParseText("// shifts every span below\n" + Requests, cancellationToken: cancellationToken)
        );

        var first = RequestDiagnostics(driver.GetRunResult());
        var second = driver.RunGenerators(edited, cancellationToken).GetRunResult();

        // Only the diagnostics need the position of the requests; nothing on the generation path runs again.
        foreach (
            var name in new[]
            {
                TrackingNames.ResolvedModels,
                TrackingNames.ForeignModels,
                TrackingNames.ForeignResolvedModels,
            }
        )
        {
            var reasons = second
                .Results.Single()
                .TrackedSteps[name]
                .SelectMany(step => step.Outputs)
                .Select(o => o.Reason)
                .ToList();
            _ = await Assert.That(reasons).IsNotEmpty();
            _ = await Assert.That(reasons.Where(r => r is not IncrementalStepRunReason.Cached)).IsEmpty();
        }

        // Of all outputs only the two that report the requests (assembly-level and foreign) run again; the per-ID
        // diagnostics and every source output stay cached.
        var outputReasons = second
            .Results.Single()
            .TrackedOutputSteps.SelectMany(pair => pair.Value)
            .SelectMany(step => step.Outputs)
            .Select(o => o.Reason)
            .ToList();
        _ = await Assert.That(outputReasons.Count(r => r is not IncrementalStepRunReason.Cached)).IsEqualTo(2);

        _ = await Assert.That(first).IsEquivalentTo([("NEID0009", 3), ("NEID0009", 6), ("NEID0012", 7)]);
        _ = await Assert
            .That(RequestDiagnostics(second))
            .IsEquivalentTo([("NEID0009", 4), ("NEID0009", 7), ("NEID0012", 8)]);
    }

    private static List<(string Id, int Line)> RequestDiagnostics(GeneratorDriverRunResult result) =>
        [
            .. result
                .Diagnostics.Where(d => d.Id is "NEID0009" or "NEID0012")
                .Select(d => (d.Id, d.Location.GetLineSpan().StartLinePosition.Line)),
        ];

    [Test]
    public async Task Pipeline_ChangedIntegrations_KeepConventionsStepUnchangedWhenNoNameChanges(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (driver, compilation) = Start(cancellationToken);
        var edited = compilation.ReplaceSyntaxTree(
            compilation.SyntaxTrees.Last(),
            TestSyntaxTree.ParseText(
                "[assembly: NetEvolve.Ids.IdSupportTypeConverter]\nclass Unrelated { }",
                cancellationToken: cancellationToken
            )
        );

        var result = driver.RunGenerators(edited, cancellationToken).GetRunResult().Results.Single();

        var reasons = result
            .TrackedSteps[TrackingNames.Conventions]
            .SelectMany(step => step.Outputs)
            .Select(output => output.Reason)
            .ToList();
        _ = await Assert.That(reasons).IsNotEmpty();
        _ = await Assert
            .That(reasons.Where(r => r is not (IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged)))
            .IsEmpty();
    }

    [Test]
    public async Task Pipeline_EditShiftingDeclaration_KeepsResolvedModelUnchanged(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (driver, compilation) = Start(cancellationToken);
        var edited = compilation.ReplaceSyntaxTree(
            compilation.SyntaxTrees.First(),
            TestSyntaxTree.ParseText(
                "using NetEvolve.Ids;\n// shifts every span below\n[Id<int>] partial struct OrderId;",
                cancellationToken: cancellationToken
            )
        );

        var result = driver.RunGenerators(edited, cancellationToken).GetRunResult().Results.Single();

        _ = await Assert
            .That(result.TrackedSteps[TrackingNames.ResolvedModels].Single().Outputs.Single().Reason)
            .IsEqualTo(IncrementalStepRunReason.Cached);
    }

    [Test]
    public async Task Pipeline_ChangedIntegrations_ModifiesResolvedModel(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness
            .CreateCompilation(
                "Synthetic",
                "using NetEvolve.Ids;\n[Id<int>] partial struct OrderId;",
                [GeneratorHarness.CreateFileReference(typeof(System.Text.Json.JsonSerializer).Assembly.Location)],
                cancellationToken
            )
            .AddSyntaxTrees(TestSyntaxTree.ParseText("class Unrelated { }", cancellationToken: cancellationToken));
        var driver = GeneratorHarness.CreateTrackingDriver().RunGenerators(compilation, cancellationToken);
        var edited = compilation.ReplaceSyntaxTree(
            compilation.SyntaxTrees.Last(),
            TestSyntaxTree.ParseText(
                "[assembly: NetEvolve.Ids.IdAutoGeneration(false)]\nclass Unrelated { }",
                cancellationToken: cancellationToken
            )
        );

        var result = driver.RunGenerators(edited, cancellationToken).GetRunResult().Results.Single();

        _ = await Assert
            .That(result.TrackedSteps[TrackingNames.ResolvedModels].Single().Outputs.Single().Reason)
            .IsEqualTo(IncrementalStepRunReason.Modified);
    }

    [Test]
    [Arguments("[Id<int>] partial struct OrderId;", true, "OrderId")]
    [Arguments("[Id<int>] struct OrderId;", false, "OrderId")]
    public async Task Pipeline_ResolvedModel_CarriesValidityOncePerDeclaration(
        string declaration,
        bool expectedValid,
        string expectedName,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Synthetic",
            "using NetEvolve.Ids;\n" + declaration,
            cancellationToken: cancellationToken
        );

        var result = GeneratorHarness
            .CreateTrackingDriver()
            .RunGenerators(compilation, cancellationToken)
            .GetRunResult()
            .Results.Single();

        var resolved = (ResolvedDeclaration)
            result.TrackedSteps[TrackingNames.ResolvedModels].Single().Outputs.Single().Value;
        _ = await Assert.That(resolved.Declaration.Name).IsEqualTo(expectedName);
        _ = await Assert.That(resolved.IsValid).IsEqualTo(expectedValid);
    }

    private static (GeneratorDriver Driver, CSharpCompilation Compilation) Start(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness
            .CreateCompilation(
                "Synthetic",
                "using NetEvolve.Ids;\n[Id<int>] partial struct OrderId;",
                cancellationToken: cancellationToken
            )
            .AddSyntaxTrees(TestSyntaxTree.ParseText("class Unrelated { }", cancellationToken: cancellationToken));
        var driver = GeneratorHarness.CreateTrackingDriver().RunGenerators(compilation, cancellationToken);
        return (driver, compilation);
    }

    internal static List<IdDeclaration> Discover(string source, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation("Synthetic", source, cancellationToken: cancellationToken);
        var result = GeneratorHarness
            .CreateTrackingDriver()
            .RunGenerators(compilation, cancellationToken)
            .GetRunResult()
            .Results.Single();

        return
        [
            .. result
                .TrackedSteps[TrackingNames.Declarations]
                .SelectMany(step => step.Outputs)
                .Select(output => (IdDeclaration)output.Value),
        ];
    }
}
