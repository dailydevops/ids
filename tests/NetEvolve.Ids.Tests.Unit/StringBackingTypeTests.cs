namespace NetEvolve.Ids.Tests.Unit;

using System.Globalization;
using System.Reflection;
using Microsoft.CodeAnalysis;

public class StringBackingTypeTests
{
    private const string Declaration = "[Id<string>] public partial struct OrderId;";

    [Test]
    public async Task Id_Compiles_WithoutDiagnostics(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var updated = Generate(Declaration, withIntegrations: false, cancellationToken);

        _ = await Assert.That(updated.GetDiagnostics(cancellationToken)).IsEmpty();
    }

    [Test]
    public async Task Id_String_UsesDirectComparisonAndBlockConstructor(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer",
            "using NetEvolve.Ids;\n" + Declaration,
            cancellationToken: cancellationToken
        );
        var (_, driver) = GeneratorHarness.Run(compilation, cancellationToken);
        var generated = driver
            .GetRunResult()
            .Results.Single()
            .GeneratedSources.Single(s => s.HintName != MarkerAttributes.HintName)
            .SourceText.ToString();

        _ = await Assert.That(generated).Contains("public bool Equals(OrderId other) => _value == other._value;");
        _ = await Assert
            .That(generated)
            .Contains("public override int GetHashCode() => _value is null ? 0 : _value.GetHashCode();");
        _ = await Assert.That(generated).Contains("global::System.ArgumentNullException.ThrowIfNull(value);");
        _ = await Assert.That(generated).DoesNotContain("string.Equals(_value");
    }

    [Test]
    public async Task Constructor_Null_Throws(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = Load(Declaration, withIntegrations: false, cancellationToken);

        var exception = Assert.Throws<TargetInvocationException>(() =>
            id.GetConstructor([typeof(string)])!.Invoke([null])
        );

        _ = await Assert.That(exception.InnerException).IsTypeOf<ArgumentNullException>();
    }

    [Test]
    public async Task ExplicitCast_Null_Throws(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = Load(Declaration, withIntegrations: false, cancellationToken);
        var cast = id.GetMethods().Single(m => m.Name == "op_Explicit" && m.ReturnType == id);

        var exception = Assert.Throws<TargetInvocationException>(() => cast.Invoke(null, [null]));

        _ = await Assert.That(exception.InnerException).IsTypeOf<ArgumentNullException>();
    }

    [Test]
    public async Task Equality_IsOrdinal(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = Load(Declaration, withIntegrations: false, cancellationToken);
        var lower = Create(id, "abc");

        _ = await Assert.That(lower.Equals(Create(id, "abc"))).IsTrue();
        _ = await Assert.That(lower.GetHashCode()).IsEqualTo(Create(id, "abc").GetHashCode());
        _ = await Assert.That(lower.Equals(Create(id, "ABC"))).IsFalse();
        _ = await Assert.That(lower.Equals(Create(id, "abc "))).IsFalse();
        _ = await Assert.That((bool)Invoke(id, "op_Equality", lower, Create(id, "ABC"))!).IsFalse();
        _ = await Assert.That((bool)Invoke(id, "op_Inequality", lower, Create(id, "ABC"))!).IsTrue();
    }

    [Test]
    public async Task Ordering_IsOrdinal(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = Load(Declaration, withIntegrations: false, cancellationToken);
        var upper = Create(id, "B");
        var lower = Create(id, "a");
        var compareTo = id.GetMethod("CompareTo", [id])!;

        // Ordinal: 'B' (66) sorts before 'a' (97); a culture-aware comparison would say the opposite.
        _ = await Assert.That((int)compareTo.Invoke(upper, [lower])!).IsLessThan(0);
        _ = await Assert.That((int)compareTo.Invoke(lower, [upper])!).IsGreaterThan(0);
        _ = await Assert.That((int)compareTo.Invoke(lower, [Create(id, "a")])!).IsEqualTo(0);
        _ = await Assert.That((bool)Invoke(id, "op_LessThan", upper, lower)!).IsTrue();
        _ = await Assert.That((bool)Invoke(id, "op_GreaterThan", upper, lower)!).IsFalse();
        _ = await Assert.That((bool)Invoke(id, "op_LessThanOrEqual", lower, Create(id, "a"))!).IsTrue();
        _ = await Assert.That((bool)Invoke(id, "op_GreaterThanOrEqual", upper, lower)!).IsFalse();
    }

    [Test]
    public async Task Default_HasEmptyStringValue_AndBehavesSafely(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = Load(Declaration, withIntegrations: false, cancellationToken);
        var empty = Activator.CreateInstance(id)!;
        var value = Create(id, "x");

        _ = await Assert.That(id.GetProperty("Value")!.GetValue(empty)).IsEqualTo(string.Empty);
        _ = await Assert.That((bool)id.GetProperty("IsEmpty")!.GetValue(empty)!).IsTrue();
        _ = await Assert.That((bool)id.GetProperty("IsEmpty")!.GetValue(Create(id, string.Empty))!).IsFalse();
        _ = await Assert.That(empty.ToString()).IsEqualTo(string.Empty);
        _ = await Assert.That(empty.GetHashCode()).IsEqualTo(0);
        _ = await Assert.That(empty.Equals(Activator.CreateInstance(id))).IsTrue();
        _ = await Assert.That((int)id.GetMethod("CompareTo", [id])!.Invoke(empty, [value])!).IsLessThan(0);
    }

    [Test]
    public async Task ParseAndFormat_UseTheStringAsIs(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = Load(Declaration, withIntegrations: false, cancellationToken);
        var parse = id.GetMethod("Parse", [typeof(string), typeof(IFormatProvider)])!;
        var tryParse = id.GetMethod("TryParse", [typeof(string), typeof(IFormatProvider), id.MakeByRefType()])!;
        var args = new object?[] { "Abc-1", CultureInfo.InvariantCulture, null };
        var value = Create(id, "Abc-1");

        _ = await Assert.That(parse.Invoke(null, ["Abc-1", CultureInfo.InvariantCulture])).IsEqualTo(value);
        _ = await Assert.That((bool)tryParse.Invoke(null, args)!).IsTrue();
        _ = await Assert.That(args[2]).IsEqualTo(value);
        _ = await Assert.That((bool)tryParse.Invoke(null, [null, CultureInfo.InvariantCulture, null])!).IsFalse();
        _ = await Assert.That(value.ToString()).IsEqualTo("Abc-1");
        _ = await Assert
            .That(id.GetMethod("ToString", [typeof(string), typeof(IFormatProvider)])!.Invoke(value, [null, null]))
            .IsEqualTo("Abc-1");

        var exception = Assert.Throws<TargetInvocationException>(() => parse.Invoke(null, [null, null]));
        _ = await Assert.That(exception.InnerException).IsTypeOf<ArgumentNullException>();
    }

    [Test]
    public async Task Id_DoesNotExposeGuidMembers(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = Load(Declaration, withIntegrations: false, cancellationToken);

        _ = await Assert.That(id.GetMethod("New")).IsNull();
    }

    [Test]
    public async Task Id_ImplementsSpanInterfaces(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = Load(Declaration, withIntegrations: false, cancellationToken);
        var names = id.GetInterfaces().Select(i => i.Name).ToArray();

        _ = await Assert.That(names).Contains("ISpanParsable`1");
        _ = await Assert.That(names).Contains("IUtf8SpanParsable`1");
        _ = await Assert.That(names).Contains("ISpanFormattable");
        _ = await Assert.That(names).Contains("IUtf8SpanFormattable");
    }

    [Test]
    public async Task SpanParsing_And_Formatting_Work(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = LoadAssembly(
                """
                using System;
                [Id<string>] public partial struct OrderId;
                public static class Probe
                {
                    public static string? ParseChars() => OrderId.Parse("Abc-1".AsSpan(), null).Value;
                    public static string? ParseEmptyChars() => OrderId.Parse(ReadOnlySpan<char>.Empty, null).Value;
                    public static bool TryParseChars(out string? v) { var ok = OrderId.TryParse("Abc-1".AsSpan(), null, out var r); v = r.Value; return ok; }
                    public static string? ParseUtf8() => OrderId.Parse("Ab\u00e4-1"u8, null).Value;
                    public static bool TryParseUtf8(out string? v) { var ok = OrderId.TryParse("Ab\u00e4-1"u8, null, out var r); v = r.Value; return ok; }
                    public static bool TryParseInvalidUtf8() { var ok = OrderId.TryParse(new byte[] { 0x61, 0xFF, 0xC3 }, null, out var r); return ok || !r.IsEmpty; }
                    public static bool ParseInvalidUtf8Throws()
                    {
                        try { _ = OrderId.Parse(new byte[] { 0xFF }, null); return false; }
                        catch (FormatException) { return true; }
                    }
                    public static (bool, int, string) FormatChars(int size) { Span<char> d = stackalloc char[size]; var ok = new OrderId("Abc-1").TryFormat(d, out var n, default, null); return (ok, n, ok ? new string(d[..n]) : ""); }
                    public static (bool, int, string) FormatDefaultChars() { Span<char> d = stackalloc char[0]; var ok = default(OrderId).TryFormat(d, out var n, default, null); return (ok, n, ""); }
                    public static (bool, int, string) FormatUtf8(int size) { Span<byte> d = stackalloc byte[size]; var ok = new OrderId("\u00e4b").TryFormat(d, out var n, default, null); return (ok, n, ok ? System.Text.Encoding.UTF8.GetString(d[..n]) : ""); }
                    public static (bool, int, string) FormatDefaultUtf8() { Span<byte> d = stackalloc byte[0]; var ok = default(OrderId).TryFormat(d, out var n, default, null); return (ok, n, ""); }
                }
                """,
                withIntegrations: true,
                cancellationToken
            )
            .GetType("Probe", throwOnError: true)!;

        object? Call(string name, params object?[] args) => probe.GetMethod(name)!.Invoke(null, args);

        _ = await Assert.That(Call("ParseChars")).IsEqualTo("Abc-1");
        _ = await Assert.That(Call("ParseEmptyChars")).IsEqualTo(string.Empty);
        var args = new object?[] { null };
        _ = await Assert.That((bool)Call("TryParseChars", args)!).IsTrue();
        _ = await Assert.That(args[0]).IsEqualTo("Abc-1");
        _ = await Assert.That(Call("ParseUtf8")).IsEqualTo("Ab\u00e4-1");
        args = [null];
        _ = await Assert.That((bool)Call("TryParseUtf8", args)!).IsTrue();
        _ = await Assert.That(args[0]).IsEqualTo("Ab\u00e4-1");
        _ = await Assert.That((bool)Call("TryParseInvalidUtf8")!).IsFalse();
        _ = await Assert.That((bool)Call("ParseInvalidUtf8Throws")!).IsTrue();
        _ = await Assert.That(Call("FormatChars", 5)).IsEqualTo((true, 5, "Abc-1"));
        _ = await Assert.That(Call("FormatChars", 4)).IsEqualTo((false, 0, string.Empty));
        _ = await Assert.That(Call("FormatDefaultChars")).IsEqualTo((true, 0, string.Empty));
        _ = await Assert.That(Call("FormatUtf8", 3)).IsEqualTo((true, 3, "\u00e4b"));
        _ = await Assert.That(Call("FormatUtf8", 2)).IsEqualTo((false, 0, string.Empty));
        _ = await Assert.That(Call("FormatDefaultUtf8")).IsEqualTo((true, 0, string.Empty));
    }

    [Test]
    public async Task Integrations_GenerateCompilingCode_AndKeepNullStrict(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = LoadAssembly(
                """
                using System.ComponentModel;
                using System.Text.Json;
                [assembly: IdSupportTypeConverter]
                [Id<string>] public partial struct OrderId;
                public static class Probe
                {
                    public static string Json() => JsonSerializer.Serialize(new OrderId("ab"));
                    public static bool RoundTrip() => JsonSerializer.Deserialize<OrderId>("\"ab\"") == new OrderId("ab");
                    public static bool JsonNullThrows()
                    {
                        try { _ = JsonSerializer.Deserialize<OrderId>("null"); return false; }
                        catch (System.Exception) { return true; }
                    }
                    public static string? FromString() => TypeDescriptor.GetConverter(typeof(OrderId)).ConvertFromString("x-1")?.ToString();
                    public static string? ToText() => TypeDescriptor.GetConverter(typeof(OrderId)).ConvertToString(new OrderId("x-1"));
                    public static string Ef() => (string)new OrderId.EfCoreValueConverter().ConvertToProvider(new OrderId("e"))!;
                }
                """,
                withIntegrations: true,
                cancellationToken
            )
            .GetType("Probe", throwOnError: true)!;

        _ = await Assert.That(probe.GetMethod("Json")!.Invoke(null, null)).IsEqualTo("\"ab\"");
        _ = await Assert.That((bool)probe.GetMethod("RoundTrip")!.Invoke(null, null)!).IsTrue();
        _ = await Assert.That((bool)probe.GetMethod("JsonNullThrows")!.Invoke(null, null)!).IsTrue();
        _ = await Assert.That(probe.GetMethod("FromString")!.Invoke(null, null)).IsEqualTo("x-1");
        _ = await Assert.That(probe.GetMethod("ToText")!.Invoke(null, null)).IsEqualTo("x-1");
        _ = await Assert.That(probe.GetMethod("Ef")!.Invoke(null, null)).IsEqualTo("e");
    }

    [Test]
    public async Task Default_ThroughIntegrations_IsObserved(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var probe = LoadAssembly(
                """
                using System.ComponentModel;
                using System.Text.Json;
                [assembly: IdSupportTypeConverter]
                [Id<string>] public partial struct OrderId;
                public static class Probe
                {
                    public static string Json() => JsonSerializer.Serialize(default(OrderId));
                    public static string Converter() => TypeDescriptor.GetConverter(typeof(OrderId)).ConvertTo(default(OrderId), typeof(string)) as string ?? "<null>";
                    public static string ConverterRaw() => (TypeDescriptor.GetConverter(typeof(OrderId)).ConvertTo(default(OrderId), typeof(string)) as string) ?? "<null>";
                    public static string Ef() => (string?)new OrderId.EfCoreValueConverter().ConvertToProvider(default(OrderId)) ?? "<null>";
                    public static string Cast() => (string?)(default(OrderId)) is null ? "<null>" : "text";
                }
                """,
                withIntegrations: true,
                cancellationToken
            )
            .GetType("Probe", throwOnError: true)!;

        _ = await Assert.That(probe.GetMethod("Json")!.Invoke(null, null)).IsEqualTo("\"\"");
        _ = await Assert.That(probe.GetMethod("Converter")!.Invoke(null, null)).IsEqualTo(string.Empty);
        _ = await Assert.That(probe.GetMethod("Ef")!.Invoke(null, null)).IsEqualTo("<null>");
        _ = await Assert.That(probe.GetMethod("Cast")!.Invoke(null, null)).IsEqualTo("<null>");
    }

    private static object Create(Type id, string value) => Activator.CreateInstance(id, value)!;

    private static object? Invoke(Type id, string name, object left, object right) =>
        id.GetMethod(name, [id, id])!.Invoke(null, [left, right]);

    private static Compilation Generate(string source, bool withIntegrations, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer" + Guid.NewGuid().ToString("N"),
            "using NetEvolve.Ids;\n" + source,
            withIntegrations ? References() : [],
            cancellationToken
        );
        return GeneratorHarness.Run(compilation, cancellationToken).Compilation;
    }

    private static Assembly LoadAssembly(string source, bool withIntegrations, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var assembly = GeneratorHarness.Load(Generate(source, withIntegrations, cancellationToken));
        // TypeDescriptor resolves the converter from the attribute by assembly-qualified name.
        AppDomain.CurrentDomain.AssemblyResolve += (_, args) => args.Name == assembly.FullName ? assembly : null;
        return assembly;
    }

    private static Type Load(string source, bool withIntegrations, CancellationToken cancellationToken) =>
        LoadAssembly(source, withIntegrations, cancellationToken).GetType("OrderId", throwOnError: true)!;

    private static IEnumerable<MetadataReference> References() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path =>
            {
                var name = Path.GetFileName(path);
                return name.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal)
                    || name.StartsWith("Microsoft.Extensions.", StringComparison.Ordinal)
                    || name
                        is "System.Text.Json.dll"
                            or "System.Text.Encodings.Web.dll"
                            or "System.Memory.dll"
                            or "System.Runtime.InteropServices.dll"
                            or "System.Linq.Expressions.dll"
                            or "System.Linq.dll"
                            or "System.Collections.dll"
                            or "System.ComponentModel.dll"
                            or "System.ComponentModel.Primitives.dll"
                            or "System.ComponentModel.TypeConverter.dll"
                            or "System.ObjectModel.dll"
                            or "System.Globalization.dll"
                            or "System.Data.Common.dll"
                            or "System.Console.dll"
                            or "System.Threading.Tasks.dll";
            })
            .Select(path => GeneratorHarness.CreateFileReference(path));
}
