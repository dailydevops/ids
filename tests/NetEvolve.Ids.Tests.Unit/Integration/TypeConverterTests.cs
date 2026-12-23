namespace NetEvolve.Ids.Tests.Unit.Integration;

using System.Reflection;
using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Generator;
using NetEvolve.Ids.Tests.Unit.Generator;

public class TypeConverterTests
{
    // The file of the ID, and a declaration that only the section of the integration in that file contains.
    private const string HintSuffix = ".Id.g.cs";
    private const string Section = "class TypeConverter ";

    [Test]
    public Task Snapshot_Int(CancellationToken cancellationToken) =>
        Snapshot("namespace Shop { [Id<int>] public partial struct OrderId; }", cancellationToken);

    [Test]
    public Task Snapshot_Guid(CancellationToken cancellationToken) =>
        Snapshot("namespace Shop { [Id<System.Guid>] internal partial struct OrderId; }", cancellationToken);

    [Test]
    public Task Snapshot_Nested(CancellationToken cancellationToken) =>
        Snapshot(
            "namespace Shop { public partial class Outer { [Id<long>] internal partial struct OrderId; } }",
            cancellationToken
        );

    [Test]
    public async Task Converter_ReferencedWithoutOptIn_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate("[Id<int>] partial struct OrderId;", withTypeConverter: true, cancellationToken);

        _ = await Assert
            .That(sources.Where(s => s.SourceText.ToString().Contains(Section, StringComparison.Ordinal)))
            .IsEmpty();
        _ = await Assert.That(sources).HasSingleItem();
    }

    [Test]
    [Arguments("[assembly: IdSupportTypeConverter]\n[Id<int>] partial struct OrderId;")]
    [Arguments("[Id<int>, IdSupportTypeConverter] partial struct OrderId;")]
    [Arguments(
        "[assembly: IdAutoGeneration(false)]\n[assembly: IdSupportTypeConverter]\n[Id<int>] partial struct OrderId;"
    )]
    public async Task Converter_OptedIn_IsGenerated(string source, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(source, withTypeConverter: true, cancellationToken);

        _ = await Assert
            .That(sources.Count(s => s.SourceText.ToString().Contains(Section, StringComparison.Ordinal)))
            .IsEqualTo(1);
    }

    [Test]
    public async Task Converter_TypeConverterNotReferenced_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate("[Id<int>] partial struct OrderId;", withTypeConverter: false, cancellationToken);

        _ = await Assert
            .That(sources.Where(s => s.SourceText.ToString().Contains(Section, StringComparison.Ordinal)))
            .IsEmpty();
        _ = await Assert.That(sources).HasSingleItem();
    }

    [Test]
    public async Task Converter_AutoGenerationDisabled_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            "[assembly: IdAutoGeneration(false)]\n[Id<int>] partial struct OrderId;",
            withTypeConverter: true,
            cancellationToken
        );

        _ = await Assert
            .That(sources.Where(s => s.SourceText.ToString().Contains(Section, StringComparison.Ordinal)))
            .IsEmpty();
        _ = await Assert.That(sources).HasSingleItem();
    }

    [Test]
    public async Task Converter_InvalidDeclaration_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate("[Id<int>] partial class OrderId;", withTypeConverter: true, cancellationToken);

        _ = await Assert
            .That(sources.Where(s => s.SourceText.ToString().Contains(Section, StringComparison.Ordinal)))
            .IsEmpty();
    }

    [Test]
    [SkipOnRoslyn44("the consumer code of the test uses C# 12 collection expressions")]
    [Arguments("int", "42", "42")]
    [Arguments("long", "42L", "42")]
    [Arguments(
        "System.Guid",
        "new System.Guid(\"7f9619ff-8b86-d011-b42d-00c04fc964ff\")",
        "7f9619ff-8b86-d011-b42d-00c04fc964ff"
    )]
    public async Task Converter_ConvertsFromAndToStringAndRawValue(
        string backing,
        string value,
        string text,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = LoadProbe(backing, value, cancellationToken);

        var results = (string[])probe.GetMethod("Run")!.Invoke(null, null)!;

        _ = await Assert
            .That(results)
            .IsEquivalentTo([
                "Shop.OrderId+TypeConverter",
                "True",
                "True",
                "True",
                "True",
                "False",
                "False",
                text,
                text,
                "True",
                text,
                "True",
                "FormatException",
                "NotSupportedException",
            ]);
    }

    [Test]
    [SkipOnRoslyn44("the consumer code of the test uses C# 12 collection expressions")]
    public async Task Converter_UsesTheGivenCulture(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assembly = Load(
            """
            using System;
            using System.ComponentModel;
            using System.Globalization;
            using NetEvolve.Ids;
            namespace Shop
            {
                [Id<int>] public partial struct OrderId;
                public static class Probe
                {
                    private static CultureInfo Tilde()
                    {
                        var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
                        culture.NumberFormat.NegativeSign = "~";
                        return culture;
                    }

                    public static string[] Run()
                    {
                        var converter = TypeDescriptor.GetConverter(typeof(OrderId));
                        var tilde = Tilde();
                        var previous = CultureInfo.CurrentCulture;
                        try
                        {
                            CultureInfo.CurrentCulture = tilde;
                            return
                            [
                                ((OrderId)converter.ConvertFrom(null, tilde, "~5")!).Value.ToString(CultureInfo.InvariantCulture),
                                (string)converter.ConvertTo(null, tilde, new OrderId(-5), typeof(string))!,
                                ((OrderId)converter.ConvertFrom(null, null, "~7")!).Value.ToString(CultureInfo.InvariantCulture),
                                (string)converter.ConvertTo(null, null, new OrderId(-7), typeof(string))!,
                                (string)converter.ConvertTo(null, CultureInfo.InvariantCulture, new OrderId(-5), typeof(string))!,
                            ];
                        }
                        finally
                        {
                            CultureInfo.CurrentCulture = previous;
                        }
                    }
                }
            }
            """,
            cancellationToken
        );

        var results = (string[])
            assembly.GetType("Shop.Probe", throwOnError: true)!.GetMethod("Run")!.Invoke(null, null)!;

        _ = await Assert.That(results).IsEquivalentTo(["-5", "~5", "-7", "~7", "-5"]);
    }

    [Test]
    public async Task Converter_UserDeclaredNestedType_Wins(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assembly = Load(
            """
            using System;
            using System.ComponentModel;
            using System.Globalization;
            using NetEvolve.Ids;
            namespace Shop
            {
                [Id<int>]
                public partial struct OrderId
                {
                    public sealed class TypeConverter : System.ComponentModel.TypeConverter
                    {
                        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);

                        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
                            new OrderId(int.Parse((string)value, CultureInfo.InvariantCulture) - 1000);
                    }
                }
                public static class Probe
                {
                    public static string Run() =>
                        TypeDescriptor.GetConverter(typeof(OrderId)).GetType().FullName + "|" +
                        ((OrderId)TypeDescriptor.GetConverter(typeof(OrderId)).ConvertFromInvariantString("1007")!).Value;
                }
            }
            """,
            cancellationToken
        );

        var result = assembly.GetType("Shop.Probe", throwOnError: true)!.GetMethod("Run")!.Invoke(null, null);

        _ = await Assert.That(result).IsEqualTo("Shop.OrderId+TypeConverter|7");
    }

    [Test]
    public async Task Converter_UserAppliedAttribute_Wins(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assembly = Load(
            """
            using System;
            using System.ComponentModel;
            using System.Globalization;
            using NetEvolve.Ids;
            namespace Shop
            {
                [Id<int>]
                public partial struct OrderId;

                [TypeConverterAttribute(typeof(CustomConverter))]
                public partial struct OrderId;

                public sealed class CustomConverter : TypeConverter
                {
                    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);

                    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
                        new OrderId(int.Parse((string)value, CultureInfo.InvariantCulture) - 1000);
                }
                public static class Probe
                {
                    public static string Run() =>
                        TypeDescriptor.GetConverter(typeof(OrderId)).GetType().FullName + "|" +
                        ((OrderId)TypeDescriptor.GetConverter(typeof(OrderId)).ConvertFromInvariantString("1007")!).Value;
                }
            }
            """,
            cancellationToken
        );

        var result = assembly.GetType("Shop.Probe", throwOnError: true)!.GetMethod("Run")!.Invoke(null, null);

        _ = await Assert.That(result).IsEqualTo("Shop.CustomConverter|7");
    }

    private static Type LoadProbe(string backing, string value, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assembly = Load(
            $$"""
            using System;
            using System.ComponentModel;
            using System.Globalization;
            using NetEvolve.Ids;
            namespace Shop
            {
                [Id<{{backing}}>] public partial struct OrderId;
                public static class Probe
                {
                    public static string[] Run()
                    {
                        var raw = {{value}};
                        var id = new OrderId(raw);
                        var converter = TypeDescriptor.GetConverter(typeof(OrderId));
                        var text = raw.ToString()!;
                        string Thrown(Action action)
                        {
                            try { action(); return "none"; }
                            catch (Exception exception) { return exception.GetType().Name; }
                        }
                        return
                        [
                            converter.GetType().FullName!,
                            converter.CanConvertFrom(typeof(string)).ToString(),
                            converter.CanConvertFrom(typeof({{backing}})).ToString(),
                            converter.CanConvertTo(typeof(string)).ToString(),
                            converter.CanConvertTo(typeof({{backing}})).ToString(),
                            converter.CanConvertFrom(typeof(DateTime)).ToString(),
                            converter.CanConvertTo(typeof(DateTime)).ToString(),
                            converter.ConvertFromInvariantString(text)!.ToString()!,
                            converter.ConvertFrom(null, CultureInfo.InvariantCulture, raw)!.ToString()!,
                            (converter.ConvertFromInvariantString(text) is OrderId parsed && parsed == id).ToString(),
                            converter.ConvertToInvariantString(id)!,
                            converter.ConvertTo(null, CultureInfo.InvariantCulture, id, typeof({{backing}}))!.Equals(raw).ToString(),
                            Thrown(() => converter.ConvertFromInvariantString("not-a-value")),
                            Thrown(() => converter.ConvertTo(id, typeof(DateTime))),
                        ];
                    }
                }
            }
            """,
            cancellationToken
        );
        return assembly.GetType("Shop.Probe", throwOnError: true)!;
    }

    private static async Task Snapshot(string declaration, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sources = Generate(
            declaration.Replace(
                "namespace Shop",
                "[assembly: IdSupportTypeConverter]\nnamespace Shop",
                StringComparison.Ordinal
            ),
            withTypeConverter: true,
            cancellationToken
        );

        // Verify does not fail on missing content when the generator emits nothing, so guard explicitly.
        var generated = sources.Single(s => s.HintName.EndsWith(HintSuffix, StringComparison.Ordinal));
        _ = await Assert.That(generated.SourceText.ToString()).IsNotEmpty();
        _ = await Verify(generated.SourceText.ToString(), "cs");
    }

    private static List<GeneratedSourceResult> Generate(
        string source,
        bool withTypeConverter,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            "using NetEvolve.Ids;\n" + source,
            withTypeConverter ? TypeConverterReferences() : [],
            cancellationToken
        );
        var (_, driver) = GeneratorHarness.Run(compilation, cancellationToken);
        return
        [
            .. driver
                .GetRunResult()
                .Results.Single()
                .GeneratedSources.Where(s => s.HintName != MarkerAttributes.HintName),
        ];
    }

    private static Assembly Load(string source, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer" + Guid.NewGuid().ToString("N"),
            source.Replace(
                "namespace Shop",
                "[assembly: NetEvolve.Ids.IdSupportTypeConverter]\nnamespace Shop",
                StringComparison.Ordinal
            ),
            TypeConverterReferences(),
            cancellationToken
        );
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);
        var assembly = GeneratorHarness.Load(updated);

        // TypeDescriptor resolves the converter from the attribute by assembly-qualified name, which an assembly loaded
        // from bytes does not answer to unless the resolve event hands it out.
        AppDomain.CurrentDomain.AssemblyResolve += (_, args) => args.Name == assembly.FullName ? assembly : null;
        return assembly;
    }

    private static IEnumerable<MetadataReference> TypeConverterReferences() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path =>
                Path.GetFileName(path)
                    is "System.ComponentModel.TypeConverter.dll"
                        or "System.ComponentModel.Primitives.dll"
                        or "System.ObjectModel.dll"
                        or "System.Collections.dll"
                        or "System.Globalization.dll"
            )
            .Select(path => GeneratorHarness.CreateFileReference(path));
}
