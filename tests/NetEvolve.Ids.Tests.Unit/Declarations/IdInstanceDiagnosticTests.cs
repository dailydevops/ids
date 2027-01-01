namespace NetEvolve.Ids.Tests.Unit.Declarations;

using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Tests.Unit.Generator;

/// <summary>NEID0015 and NEID0016: an instance that cannot be generated.</summary>
public class IdInstanceDiagnosticTests
{
    [Test]
    [Arguments("int", "\"1\"")]
    [Arguments("int", "1.5")]
    [Arguments("int", "true")]
    [Arguments("int", "'a'")]
    [Arguments("int", "null")]
    [Arguments("int", "new[] { 1 }")]
    [Arguments("int", "typeof(int)")]
    [Arguments("int", "System.DayOfWeek.Monday")]
    [Arguments("int", "2147483648")]
    [Arguments("byte", "256")]
    [Arguments("byte", "-1")]
    [Arguments("sbyte", "128")]
    [Arguments("short", "-32769")]
    [Arguments("ushort", "65536")]
    [Arguments("uint", "-1")]
    [Arguments("long", "9223372036854775808")]
    [Arguments("ulong", "-1")]
    [Arguments("string", "1")]
    [Arguments("string", "null")]
    [Arguments("System.Guid", "\"x\"")]
    [Arguments("System.Guid", "1")]
    [Arguments("ByteAether.Ulid.Ulid", "\"01ARZ3NDEKTSV4RRFFQ69G5FA\"")]
    [Arguments("ByteAether.Ulid.Ulid", "\"01ARZ3NDEKTSV4RRFFQ69G5FAVV\"")]
    [Arguments("ByteAether.Ulid.Ulid", "\"8ZZZZZZZZZZZZZZZZZZZZZZZZZ\"")]
    [Arguments("ByteAether.Ulid.Ulid", "\"01ARZ3NDEKTSV4RRFFQ69G5FAU\"")]
    [Arguments("ByteAether.Ulid.Ulid", "1")]
    public async Task Value_ThatDoesNotFit_ReportsNeid0015(
        string backing,
        string value,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source = $$"""
            using NetEvolve.Ids;
            [Id<{{backing}}>]
            [IdInstance("Broken", {{value}})]
            public partial struct OrderId { }
            """;

        var (diagnostics, errors, generated) = Run(source, cancellationToken);

        var diagnostic = diagnostics.Single();
        _ = await Assert.That(diagnostic.Id).IsEqualTo("NEID0015");
        _ = await Assert.That(diagnostic.Severity).IsEqualTo(DiagnosticSeverity.Error);
        _ = await Assert.That(Text(source, diagnostic)).IsEqualTo(value);
        _ = await Assert.That(errors).IsEmpty();
        _ = await Assert.That(generated).Contains("public static OrderId Empty");
        _ = await Assert.That(generated).DoesNotContain("Broken");
    }

    [Test]
    [Arguments("int", "")]
    [Arguments("int", "1A")]
    [Arguments("int", "A B")]
    [Arguments("int", "@class")]
    [Arguments("int", "A.B")]
    [Arguments("int", "Value")]
    [Arguments("int", "_value")]
    [Arguments("int", "Empty")]
    [Arguments("int", "IsEmpty")]
    [Arguments("int", "Equals")]
    [Arguments("int", "CompareTo")]
    [Arguments("int", "GetHashCode")]
    [Arguments("int", "ToString")]
    [Arguments("int", "TryFormat")]
    [Arguments("int", "Parse")]
    [Arguments("int", "TryParse")]
    [Arguments("int", "op_Equality")]
    [Arguments("int", "GetType")]
    [Arguments("int", "OrderId")]
    [Arguments("int", "Declared")]
    [Arguments("int", "Method")]
    [Arguments("int", "Nested")]
    [Arguments("int", "SystemTextJsonConverter")]
    [Arguments("string", "Utf8")]
    [Arguments("System.Guid", "New")]
    [Arguments("ByteAether.Ulid.Ulid", "New")]
    public async Task Name_ThatCannotBeUsed_ReportsNeid0016(
        string backing,
        string name,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var value = backing switch
        {
            "int" => "1",
            "System.Guid" => "\"01234567-89ab-cdef-8123-456789abcdef\"",
            "string" => "\"a\"",
            _ => "\"01ARZ3NDEKTSV4RRFFQ69G5FAV\"",
        };
        var source = $$"""
            using NetEvolve.Ids;
            [Id<{{backing}}>]
            [IdInstance("{{name}}", {{value}})]
            [IdInstance("Fine", {{value}})]
            public partial struct OrderId
            {
                public int Declared => 0;
                public void Method() { }
                public struct Nested { }
            }
            """;

        var (diagnostics, errors, generated) = Run(source, cancellationToken);

        var diagnostic = diagnostics.Single();
        _ = await Assert.That(diagnostic.Id).IsEqualTo("NEID0016");
        _ = await Assert.That(diagnostic.Severity).IsEqualTo(DiagnosticSeverity.Error);
        _ = await Assert.That(Text(source, diagnostic)).IsEqualTo($"\"{name}\"");
        _ = await Assert.That(errors).IsEmpty();
        _ = await Assert.That(generated).Contains("public static OrderId Fine");
    }

    // The members an ID with Validate has in addition.
    [Test]
    [Arguments("TryCreate")]
    [Arguments("__ValidationError")]
    [Arguments("__UnlessPreset")]
    [Arguments("__ThrowInvalidValue")]
    [Arguments("__FromParsed")]
    [Arguments("__ThrowInvalidText")]
    public async Task Name_OfAValidationMember_ReportsNeid0016(string name, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source = $$"""
            using NetEvolve.Ids;
            [Id<int>]
            [IdInstance("{{name}}", 1)]
            public partial struct OrderId
            {
                private static string? Validate(int value) => null;
            }
            """;

        var (diagnostics, errors, _) = Run(source, cancellationToken);

        _ = await Assert.That(diagnostics.Select(d => d.Id)).IsEquivalentTo(["NEID0016"]);
        _ = await Assert.That(errors).IsEmpty();
    }

    [Test]
    public async Task Name_DeclaredTwice_ReportsTheSecondAttribute(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        const string Source = """
            using NetEvolve.Ids;
            [Id<int>]
            [IdInstance("A", 1)]
            [IdInstance("A", 2)]
            public partial struct OrderId { }
            """;

        var (diagnostics, errors, generated) = Run(Source, cancellationToken);

        var diagnostic = diagnostics.Single();
        _ = await Assert.That(diagnostic.Id).IsEqualTo("NEID0016");
        _ = await Assert
            .That(diagnostic.Location.SourceSpan.Start)
            .IsEqualTo(Source.LastIndexOf("\"A\"", StringComparison.Ordinal));
        _ = await Assert.That(errors).IsEmpty();
        _ = await Assert.That(generated).Contains("public static OrderId A => new OrderId(1);");
    }

    // An invalid ID reports its own rule only.
    [Test]
    public async Task Name_Null_ReportsNeid0016(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (diagnostics, _, _) = Run(
            "using NetEvolve.Ids;\n[Id<int>] [IdInstance(null!, 1)] public partial struct OrderId { }",
            cancellationToken
        );

        _ = await Assert.That(diagnostics.Single().Id).IsEqualTo("NEID0016");
    }

    // The compiler reports the missing argument, the ID itself is still generated.
    [Test]
    [Arguments("[IdInstance]")]
    [Arguments("[IdInstance(\"A\")]")]
    [Arguments("[IdInstance(\"A\", Missing)]")]
    public async Task Attribute_ThatDoesNotCompile_IsLeftToTheCompiler(
        string attribute,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (diagnostics, _, generated) = Run(
            $"using NetEvolve.Ids;\n[Id<int>] {attribute} public partial struct OrderId {{ }}",
            cancellationToken
        );

        _ = await Assert.That(diagnostics).IsEmpty();
        _ = await Assert.That(generated).Contains("public static OrderId Empty");
    }

    [Test]
    public async Task InvalidId_ReportsNothingAboutInstances(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (diagnostics, _, _) = Run(
            "using NetEvolve.Ids;\n[Id<decimal>]\n[IdInstance(\"1\", 1)]\npartial struct OrderId { }",
            cancellationToken
        );

        _ = await Assert.That(diagnostics.Select(d => d.Id)).IsEquivalentTo(["NEID0010"]);
    }

    private static string Text(string source, Diagnostic diagnostic) =>
        source.Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length);

    private static (ImmutableArray<Diagnostic>, Diagnostic[], string) Run(
        string source,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation("Instances", source, UlidReference(), cancellationToken);
        var (updated, driver) = GeneratorHarness.Run(compilation, cancellationToken);
        var result = driver.GetRunResult();
        var generated = string.Join(
            "\n",
            result.GeneratedTrees.Where(t => t.FilePath.EndsWith(".Id.g.cs", StringComparison.Ordinal))
        );

        // Errors of the generated code only: the value itself may be one the compiler reports too.
        var errors = updated
            .GetDiagnostics(cancellationToken)
            .Where(d =>
                d.Severity == DiagnosticSeverity.Error
                && d.Location.SourceTree?.FilePath.EndsWith(".g.cs", StringComparison.Ordinal) == true
            )
            .ToArray();

        return (result.Diagnostics, errors, generated);
    }

    private static MetadataReference[] UlidReference() =>
        [GeneratorHarness.CreateFileReference(typeof(ByteAether.Ulid.Ulid).Assembly.Location)];
}
