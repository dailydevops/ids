namespace NetEvolve.Ids.Tests.Unit.Analyzers;

using System.Globalization;
using Microsoft.CodeAnalysis;

public class RefitQueryIdAnalyzerTests
{
    private const string Id = "NEID0017";

    private const string Header = """
        using System;
        using System.Collections.Generic;
        using System.Threading;
        using System.Threading.Tasks;
        using NetEvolve.Ids;
        using Refit;
        [Id<int>] partial struct OrderId { }
        [Id<string>] partial struct CodeId : IFormattable { }
        [Id<int>] partial struct SpanId : System.ISpanFormattable { }
        [Id<int>] partial struct SplitId { }
        partial struct SplitId : global::System.IFormattable { }
        interface IMarker : IFormattable { }
        [Id<int>] partial struct MarkedId : IMarker { }
        [Id<int>] partial struct AliasedId : global::IMarker { }
        [Id<int>] partial struct ValidatedId { private static string? Validate(int value) => null; }
        [Id<int>, IdInstance("One", 1)] partial struct InstanceId { }

        """;

    private const string Models = """

        class Filter { public OrderId Order { get; set; } public string Name { get; set; } = ""; }
        class Nested { public Filter Inner { get; set; } = new(); }
        class NullableFilter { public OrderId? Order { get; set; } }
        class BaseFilter : Filter { }
        class Declared { public CodeId Code { get; set; } }
        class Ignored { [JsonIgnore] public OrderId Order { get; set; } }
        class JsonIgnoreAttribute : Attribute { }
        class Hidden { OrderId Order { get; set; } public OrderId Field; public static OrderId Shared { get; set; } }
        class WithCollection { public OrderId Order { get; set; } public List<OrderId> Orders { get; set; } = new(); }
        class Node { public Node? Next { get; set; } }
        class Formatted { [Query(Format = "D")] public OrderId Order { get; set; } }
        class AsString { [Query(TreatAsString = true)] public OrderId Order { get; set; } }
        class WithDictionary { public OrderId Order { get; set; } public Dictionary<string, OrderId> Map { get; set; } = new(); }
        """;

    private static async Task<Diagnostic[]> RunAsync(
        string member,
        CancellationToken cancellationToken,
        string version = "18.0.0.0",
        IReadOnlyDictionary<string, string>? options = null
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var diagnostics = await AnalyzerHarness.RunAsync(
            $"{Header}interface IApi {{ {member} }}{Models}",
            cancellationToken,
            [RefitStub.Reference(version)],
            globalOptions: options
        );
        return [.. diagnostics.Where(d => d.Id == Id)];
    }

    [Test]
    [Arguments("[Get(\"/o\")] Task M(OrderId id);")]
    [Arguments("[Get(\"/o\")] Task M(OrderId? id);")]
    [Arguments("[Get(\"/o\")] Task M(ValidatedId id);")]
    [Arguments("[Get(\"/o\")] Task M(InstanceId id);")]
    [Arguments("[Get(\"/o\")] Task M([Query] OrderId id);")]
    [Arguments("[Get(\"/o\")] Task M([AliasAs(\"k\")] OrderId id);")]
    [Arguments("[Get(\"/o/{id}\")] Task M([AliasAs(\"other\")] OrderId id);")]
    [Arguments("[Get(\"/o/{other}\")] Task M(int other, OrderId id);")]
    [Arguments("[Get(\"/o\")] Task M([Query(Format = \"N\")] OrderId id);")]
    [Arguments("[Get(\"/o\")] Task M([Property, Query] OrderId id);")]
    [Arguments("[Post(\"/o\")] Task M(OrderId id);")]
    [Arguments("[Multipart, Post(\"/o\")] Task M([Query] OrderId id);")]
    [Arguments("[Get(\"/o\")] Task M(IDictionary<string, OrderId> id);")]
    [Arguments("[Get(\"/o\")] Task M(Filter filter);")]
    [Arguments("[Get(\"/o\")] Task M([Query] Filter filter);")]
    [Arguments("[Get(\"/o\")] Task M(Nested filter);")]
    [Arguments("[Get(\"/o\")] Task M(NullableFilter filter);")]
    [Arguments("[Get(\"/o\")] Task M(AsString filter);")]
    [Arguments("[Get(\"/o\")] Task M(BaseFilter filter);")]
    [Arguments("[Post(\"/o\")] Task M([Query] Filter filter);")]
    [Arguments("[Get(\"/o/{filter.Name}\")] Task M(Filter filter);")]
    public async Task IdSentAsQuery_ReportsWarning(string member, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var diagnostics = await RunAsync(member, cancellationToken);

        _ = await Assert.That(diagnostics.Length).IsEqualTo(1);
        _ = await Assert.That(diagnostics[0].Severity).IsEqualTo(DiagnosticSeverity.Warning);
    }

    [Test]
    [Arguments("[Get(\"/o/{id}\")] Task M(OrderId id);")]
    [Arguments("[Get(\"/o/{ID}\")] Task M(OrderId id);")]
    [Arguments("[Get(\"/o/{id?}\")] Task M(OrderId? id);")]
    [Arguments("[Get(\"/o/{**id}\")] Task M(OrderId id);")]
    [Arguments("[Get(\"/o?x={k}\")] Task M([AliasAs(\"k\")] OrderId id);")]
    [Arguments("[Get(\"/o/{filter.Order}\")] Task M(Filter filter);")]
    [Arguments("[Get(\"/o\")] Task M([Header(\"X\")] OrderId id);")]
    [Arguments("[Post(\"/o\")] Task M([Body] OrderId id);")]
    [Arguments("[Get(\"/o\")] Task M([Property] OrderId id);")]
    [Arguments("[Get(\"/o\")] Task M([Authorize] OrderId id);")]
    [Arguments("[Get(\"/o\")] Task M(CancellationToken id);")]
    [Arguments("[Multipart, Post(\"/o\")] Task M(OrderId id);")]
    [Arguments("[Get(\"/o\")] Task M([QueryName] OrderId id);")]
    [Arguments("[Get(\"/o\")] Task M([QueryConverter(typeof(object))] OrderId id);")]
    [Arguments("[Get(\"/o\")] Task M([Query(TreatAsString = true)] OrderId id);")]
    [Arguments("[Get(\"/o\")] Task M([Query(Format = \"\")] OrderId id);")]
    [Arguments("[Get(\"/o\")] Task M(CodeId id);")]
    [Arguments("[Get(\"/o\")] Task M(SpanId id);")]
    [Arguments("[Get(\"/o\")] Task M(SplitId id);")]
    [Arguments("[Get(\"/o\")] Task M(MarkedId id);")]
    [Arguments("[Get(\"/o\")] Task M(AliasedId id);")]
    [Arguments("void M(OrderId id);")]
    [Arguments("[Get(\"/o\")] Task M(IEnumerable<OrderId> ids);")]
    [Arguments("[Get(\"/o\")] Task M([Query(CollectionFormat.Multi)] OrderId[] ids);")]
    [Arguments("[Get(\"/o\")] Task M([Query(CollectionFormat.Multi)] List<OrderId?> ids);")]
    [Arguments("[Get(\"/o\")] Task M(IDictionary<OrderId, string> id);")]
    [Arguments("[Get(\"/o\")] Task M(OrderId id, IEnumerable<OrderId> ids);")]
    [Arguments("[Get(\"/o\")] Task M(WithCollection filter);")]
    [Arguments("[Post(\"/o\")] Task M(Filter body);")]
    [Arguments("[Get(\"/o\")] Task M(Declared filter);")]
    [Arguments("[Get(\"/o\")] Task M(Ignored filter);")]
    [Arguments("[Get(\"/o\")] Task M(Hidden filter);")]
    [Arguments("[Get(\"/o\")] Task M(Node node);")]
    [Arguments("[Get(\"/o\")] Task M(Formatted filter);")]
    [Arguments("[Get(\"/o\")] Task M(WithDictionary filter);")]
    public async Task IdSentOtherwise_ReportsNothing(string member, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var diagnostics = await RunAsync(member, cancellationToken);

        _ = await Assert.That(diagnostics).IsEmpty();
    }

    [Test]
    public async Task Diagnostic_NamesTheIdAtTheParameter(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var diagnostic = (await RunAsync("[Get(\"/o\")] Task M(OrderId id);", cancellationToken)).Single();

        var text = await diagnostic.Location.SourceTree!.GetTextAsync(cancellationToken);
        _ = await Assert.That(text.ToString(diagnostic.Location.SourceSpan)).IsEqualTo("id");
        _ = await Assert.That(diagnostic.GetMessage(CultureInfo.InvariantCulture)).Contains("OrderId");
        _ = await Assert.That(diagnostic.AdditionalLocations.Count).IsEqualTo(1);
    }

    [Test]
    [Arguments("13.0.0.0", null, null)]
    [Arguments("18.0.0.0", "build_property.RefitGeneratedRequestBuilding", "false")]
    [Arguments("18.0.0.0", "build_property.DisableRefitSourceGenerator", "true")]
    public async Task RefitBuildsTheRequestByReflection_ReportsNothing(
        string version,
        string? option,
        string? value,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var diagnostics = await RunAsync(
            "[Get(\"/o\")] Task M(OrderId id);",
            cancellationToken,
            version,
            option is null ? null : new Dictionary<string, string> { [option] = value! }
        );

        _ = await Assert.That(diagnostics).IsEmpty();
    }

    // The metadata of a referenced assembly has the members of the ID, so the Refit generator sends it.
    [Test]
    public async Task ReferencedId_ReportsNothing(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        const string source = """
            using System.Threading.Tasks;
            using Refit;
            interface IApi { [Get("/o")] Task M(OrderId id); }
            """;

        var diagnostics = await AnalyzerHarness.RunAsync(
            source,
            cancellationToken,
            [RefitStub.Reference(), AnalyzerHarness.EmitDomainReference(cancellationToken)]
        );

        _ = await Assert.That(diagnostics.Where(d => d.Id == Id)).IsEmpty();
    }

    [Test]
    public async Task PathPrefixPlaceholder_ReportsNothing(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source = Header + "[PathPrefix(\"/t/{id}\")] interface IApi { [Get(\"/o\")] Task M(OrderId id); }" + Models;

        var diagnostics = await AnalyzerHarness.RunAsync(source, cancellationToken, [RefitStub.Reference()]);

        _ = await Assert.That(diagnostics.Where(d => d.Id == Id)).IsEmpty();
    }

    [Test]
    public async Task RefitNotReferenced_ReportsNothing(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        const string source = """
            using System;
            using System.Threading.Tasks;
            using NetEvolve.Ids;
            [Id<int>] partial struct OrderId { }
            class GetAttribute : Attribute { public GetAttribute(string path) { } }
            interface IApi { [Get("/o")] Task M(OrderId id); }
            """;

        var diagnostics = await AnalyzerHarness.RunAsync(source, cancellationToken);

        _ = await Assert.That(diagnostics.Where(d => d.Id == Id)).IsEmpty();
    }
}
