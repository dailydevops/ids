namespace NetEvolve.Ids.Tests.Unit.Declarations;

using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Tests.Unit.Generator;
using NetEvolve.Ids.Tests.Unit.Integration;

public class EscapedKeywordTests
{
    [Test]
    [Arguments("namespace @class.@event { [Id<int>] partial struct OrderId; }")]
    [Arguments("namespace Shop { [Id<int>] partial struct @event; }")]
    [Arguments("namespace Shop { public partial class @class { [Id<int>] public partial struct @event; } }")]
    public async Task Generator_EscapedKeywords_GeneratesCompilingCodeWithCleanHintNames(
        string declaration,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "EscapedKeywords",
            "using NetEvolve.Ids;\n" + declaration,
            cancellationToken: cancellationToken
        );

        var (updated, driver) = GeneratorHarness.Run(compilation, cancellationToken);
        var result = driver.GetRunResult();

        _ = await Assert.That(result.Diagnostics).IsEmpty();
        _ = await Assert.That(result.GeneratedTrees).IsNotEmpty();
        _ = await Assert
            .That(
                result
                    .Results.SelectMany(r => r.GeneratedSources)
                    .Any(s => s.HintName.Contains('@', StringComparison.Ordinal))
            )
            .IsFalse();
        _ = await Assert
            .That(updated.GetDiagnostics(cancellationToken).Where(d => d.Severity == DiagnosticSeverity.Error))
            .IsEmpty();
    }

    [Test]
    public async Task Generator_ForeignIdWithEscapedKeywords_GeneratesCompilingCodeWithCleanHintNames(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var domain = GeneratorHarness.EmitDomain(
            "DomainAssembly",
            "using NetEvolve.Ids;\nnamespace @class { [Id<int>] public partial struct @event; }",
            cancellationToken: cancellationToken
        );
        var compilation = GeneratorHarness.CreateCompilation(
            "Infra",
            "using NetEvolve.Ids;\n[assembly: IdSupportEntityFramework<@class.@event>]",
            [.. GeneratorHarness.EfCoreReferences(), MetadataReference.CreateFromImage(domain)],
            cancellationToken
        );

        var (updated, driver) = GeneratorHarness.Run(compilation, cancellationToken);
        var result = driver.GetRunResult();

        _ = await Assert.That(result.Diagnostics).IsEmpty();
        _ = await Assert
            .That(result.Results.SelectMany(r => r.GeneratedSources).Select(s => s.HintName))
            .Contains("class.event.Foreign.g.cs");
        _ = await Assert
            .That(updated.GetDiagnostics(cancellationToken).Where(d => d.Severity == DiagnosticSeverity.Error))
            .IsEmpty();
    }

    // The file of the ID holds the core and every integration, so no message in it may name the escaped identifier.
    [Test]
    [Arguments("Core", "Object must be of type event.")]
    [Arguments("Dapper", "Cannot convert DBNull to event.")]
    [Arguments("SystemTextJson", "A JSON null cannot be converted to a non-nullable event.")]
    [Arguments("MessagePack", "A nil value cannot be converted to a non-nullable event.")]
    [Arguments("NewtonsoftJson", "A JSON null cannot be converted to a non-nullable event.")]
    public async Task Generator_EscapedKeywordInErrorMessage_UsesTheUnescapedNameInTheTextOnly(
        string integration,
        string message,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var references = integration switch
        {
            "Core" => [],
            "Dapper" => [GeneratorHarness.CreateReference(DapperReferences.Current, cancellationToken)],
            "MessagePack" => [GeneratorHarness.CreateReference(MessagePackReferences.Current, cancellationToken)],
            "NewtonsoftJson" =>
            [
                GeneratorHarness.CreateReference(NewtonsoftJsonConverterTests.Reference, cancellationToken),
            ],
            _ => JsonReferences(),
        };
        var request = integration == "NewtonsoftJson" ? ", IdSupportNewtonsoftJson" : string.Empty;
        var compilation = GeneratorHarness.CreateCompilation(
            "EscapedKeywords",
            $"using NetEvolve.Ids;\nnamespace Shop {{ [Id<string>{request}] public partial struct @event; }}",
            references,
            cancellationToken
        );

        var (_, driver) = GeneratorHarness.Run(compilation, cancellationToken);
        var text = string.Concat(
            driver
                .GetRunResult()
                .Results.SelectMany(r => r.GeneratedSources)
                .Where(s => s.HintName == "Shop.event.Id.g.cs")
                .Select(s => s.SourceText.ToString())
        );

        _ = await Assert.That(text).Contains(message);
        _ = await Assert.That(text).DoesNotContain("@event.\"");
        _ = await Assert.That(text).Contains("@event");
    }

    private static IEnumerable<MetadataReference> JsonReferences() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path =>
                Path.GetFileName(path)
                    is "System.Text.Json.dll"
                        or "System.Collections.dll"
                        or "System.Memory.dll"
                        or "System.Linq.dll"
                        or "System.Runtime.InteropServices.dll"
                        or "System.Text.Encodings.Web.dll"
            )
            .Select(path => GeneratorHarness.CreateFileReference(path));
}
