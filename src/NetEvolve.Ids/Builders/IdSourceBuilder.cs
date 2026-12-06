namespace NetEvolve.Ids.Builders;

using System.Text;

/// <summary>Renders the generated part of an ID struct from its model.</summary>
internal static class IdSourceBuilder
{
    private static readonly HashSet<string> IntegerTypes =
    [
        "byte",
        "sbyte",
        "short",
        "ushort",
        "int",
        "uint",
        "long",
        "ulong",
    ];

    // IConvertible conversions that take only a format provider, with their return type.
    private static readonly (string Method, string Result)[] ConvertibleMethods =
    [
        ("ToBoolean", "bool"),
        ("ToByte", "byte"),
        ("ToChar", "char"),
        ("ToDateTime", "global::System.DateTime"),
        ("ToDecimal", "decimal"),
        ("ToDouble", "double"),
        ("ToInt16", "short"),
        ("ToInt32", "int"),
        ("ToInt64", "long"),
        ("ToSByte", "sbyte"),
        ("ToSingle", "float"),
        ("ToUInt16", "ushort"),
        ("ToUInt32", "uint"),
        ("ToUInt64", "ulong"),
    ];

    internal static string Build(IdDeclaration declaration) =>
        GeneratedSource.Wrap(declaration, BuildStruct(declaration));

    private static string BuildStruct(IdDeclaration declaration)
    {
        var name = declaration.Name;
        var type = declaration.BackingType;
        var comparer = $"global::System.Collections.Generic.EqualityComparer<{type}>.Default";

        // Integer backing types compare and hash directly; everything else goes through the default comparer.
        var isInteger = IntegerTypes.Contains(type);
        var isEmpty = isInteger ? "_value == default" : $"{comparer}.Equals(_value, default)";
        var equals = isInteger ? "_value == other._value" : $"{comparer}.Equals(_value, other._value)";
        var hashCode = isInteger ? "_value.GetHashCode()" : $"{comparer}.GetHashCode(_value)";

        // A string is a reference type: null is rejected, comparison is ordinal and
        // only default(TId) holds a null value.
        var isString = type == "string";
        var compareTo = "_value.CompareTo(other._value)";
        var toText = "_value.ToString()";
        if (isString)
        {
            const string Ordinal = "global::System.StringComparison.Ordinal";
            isEmpty = "_value is null";
            equals = $"string.Equals(_value, other._value, {Ordinal})";
            hashCode = $"_value?.GetHashCode({Ordinal}) ?? 0";
            compareTo = "string.CompareOrdinal(_value, other._value)";
            toText = "_value ?? string.Empty";
        }

        var declared = new HashSet<string>(declaration.DeclaredMembers.AsImmutableArray());
        var members = new List<string>();

        // Only members the user did not declare are generated; the user's version is the one that runs.
        bool Add(string key, string text)
        {
            if (declared.Contains(key))
            {
                return false;
            }

            members.Add(text);
            return true;
        }

        // A private helper must not collide with, or silently reuse, a user member of the same name.
        string Unique(string helperName)
        {
            while (
                declared.Any(key =>
                    key.StartsWith($"M:{helperName}(", StringComparison.Ordinal)
                    || key.StartsWith($"M:{helperName}`", StringComparison.Ordinal)
                )
            )
            {
                helperName += "_";
            }

            return helperName;
        }

        var helper = Unique("TryFormatCore");
        var parse = $"{type}.Parse";
        var tryParse = $"{type}.TryParse";

        const string Provider = "global::System.IFormatProvider";
        const string Chars = "global::System.Span<char>";
        const string Bytes = "global::System.Span<byte>";
        const string CharsIn = "global::System.ReadOnlySpan<char>";
        const string BytesIn = "global::System.ReadOnlySpan<byte>";

        _ = Add("N:_value", $"private readonly {type} _value;");
        _ = Add(
            Key(".ctor", type),
            isString
                ? $"public {name}(string value) => _value = value ?? throw new global::System.ArgumentNullException(nameof(value));"
                : $"public {name}({type} value) => _value = value;"
        );
        _ = Add(
            "N:Value",
            isString
                ? "/// <summary>The raw value; <see langword=\"null\"/> only for <c>default</c> (see <c>Empty</c>).</summary>\npublic string Value => _value;"
                : $"public {type} Value => _value;"
        );
        _ = Add("N:Empty", $"public static {name} Empty => default;");
        _ = Add("N:IsEmpty", $"public bool IsEmpty => {isEmpty};");
        if (type == "global::System.Guid")
        {
            _ = Add(Key("New"), $"public static {name} New() => new {name}(global::System.Guid.CreateVersion7());");
        }
        if (declaration.BackingIsUlid)
        {
            _ = Add(Key("New"), $"public static {name} New() => new {name}(global::ByteAether.Ulid.Ulid.New());");
        }

        _ = Add(Key("Equals", "@self"), $"public bool Equals({name} other) => {equals};");
        _ = Add(Key("CompareTo", "@self"), $"public int CompareTo({name} other) => {compareTo};");
        _ = Add(
            Key("global::System.IComparable.CompareTo", "object"),
            $$"""
            int global::System.IComparable.CompareTo(object? obj) =>
                obj is null ? 1
                : obj is {{name}} other ? CompareTo(other)
                : throw new global::System.ArgumentException("Object must be of type {{name}}.", nameof(obj));
            """
        );
        _ = Add(
            Key("Equals", "object"),
            $"public override bool Equals(object? obj) => obj is {name} other && Equals(other);"
        );
        _ = Add(Key("GetHashCode"), $"public override int GetHashCode() => {hashCode};");
        _ = Add(Key("ToString"), $"public override string ToString() => {toText};");
        _ = Add(
            Key("ToString", "string", Provider),
            isString
                ? "public string ToString(string? format, global::System.IFormatProvider? provider) => ToString();"
                : $"""
                public string ToString(string? format, global::System.IFormatProvider? provider) =>
                    _value.ToString(format, provider);
                """
        );
        // A string has no span TryFormat of its own: the value is copied (UTF-16) or encoded (UTF-8) directly.
        var needsChars = Add(
            Key("TryFormat", Chars, "out int", CharsIn, Provider),
            isString
                ? """
                public bool TryFormat(
                    global::System.Span<char> destination,
                    out int charsWritten,
                    global::System.ReadOnlySpan<char> format,
                    global::System.IFormatProvider? provider
                )
                {
                    var text = _value ?? string.Empty;
                    if (global::System.MemoryExtensions.AsSpan(text).TryCopyTo(destination))
                    {
                        charsWritten = text.Length;
                        return true;
                    }

                    charsWritten = 0;
                    return false;
                }
                """
                : $$"""
                public bool TryFormat(
                    global::System.Span<char> destination,
                    out int charsWritten,
                    global::System.ReadOnlySpan<char> format,
                    global::System.IFormatProvider? provider
                ) => {{helper}}(_value, destination, out charsWritten, format, provider);
                """
        );
        var needsBytes = Add(
            Key("TryFormat", Bytes, "out int", CharsIn, Provider),
            isString
                ? """
                public bool TryFormat(
                    global::System.Span<byte> utf8Destination,
                    out int bytesWritten,
                    global::System.ReadOnlySpan<char> format,
                    global::System.IFormatProvider? provider
                )
                {
                    var status = global::System.Text.Unicode.Utf8.FromUtf16(
                        _value ?? string.Empty,
                        utf8Destination,
                        out _,
                        out bytesWritten
                    );
                    if (status == global::System.Buffers.OperationStatus.Done)
                    {
                        return true;
                    }

                    bytesWritten = 0;
                    return false;
                }
                """
                : $$"""
                public bool TryFormat(
                    global::System.Span<byte> utf8Destination,
                    out int bytesWritten,
                    global::System.ReadOnlySpan<char> format,
                    global::System.IFormatProvider? provider
                ) => {{helper}}(_value, utf8Destination, out bytesWritten, format, provider);
                """
        );
        if (needsChars && !isString)
        {
            members.Add(
                $$"""
                // Constrained calls reach interface-only TryFormat overloads (e.g. Guid) without boxing.
                private static bool {{helper}}<T>(
                    T value,
                    global::System.Span<char> destination,
                    out int charsWritten,
                    global::System.ReadOnlySpan<char> format,
                    global::System.IFormatProvider? provider
                ) where T : global::System.ISpanFormattable => value.TryFormat(destination, out charsWritten, format, provider);
                """
            );
        }

        if (needsBytes && !isString)
        {
            members.Add(
                $$"""
                private static bool {{helper}}<T>(
                    T value,
                    global::System.Span<byte> utf8Destination,
                    out int bytesWritten,
                    global::System.ReadOnlySpan<char> format,
                    global::System.IFormatProvider? provider
                ) where T : global::System.IUtf8SpanFormattable => value.TryFormat(utf8Destination, out bytesWritten, format, provider);
                """
            );
        }

        _ = Add(
            Key("Parse", "string", Provider),
            isString
                ? $"public static {name} Parse(string s, global::System.IFormatProvider? provider) => new {name}(s);"
                : $"public static {name} Parse(string s, global::System.IFormatProvider? provider) =>\n    new {name}({parse}(s, provider));"
        );
        _ = Add(
            Key("Parse", CharsIn, Provider),
            isString
                ? $"public static {name} Parse(global::System.ReadOnlySpan<char> s, global::System.IFormatProvider? provider) =>\n    new {name}(s.ToString());"
                : $"public static {name} Parse(global::System.ReadOnlySpan<char> s, global::System.IFormatProvider? provider) =>\n    new {name}({parse}(s, provider));"
        );
        _ = Add(
            Key("Parse", BytesIn, Provider),
            isString
                ? $$"""
                public static {{name}} Parse(global::System.ReadOnlySpan<byte> utf8Text, global::System.IFormatProvider? provider) =>
                    global::System.Text.Unicode.Utf8.IsValid(utf8Text)
                        ? new {{name}}(global::System.Text.Encoding.UTF8.GetString(utf8Text))
                        : throw new global::System.FormatException("The value is not valid UTF-8.");
                """
                : $"public static {name} Parse(global::System.ReadOnlySpan<byte> utf8Text, global::System.IFormatProvider? provider) =>\n    new {name}({parse}(utf8Text, provider));"
        );
        _ = Add(
            Key("TryParse", "string", Provider, "out @self"),
            isString
                ? """
                public static bool TryParse(
                    [global::System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? s,
                    global::System.IFormatProvider? provider,
                    out %s result
                )
                {
                    result = s is null ? default : new %s(s);
                    return s is not null;
                }
                """.Replace("%s", name)
                : TryParse(name, tryParse, "[global::System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? s", "s")
        );
        _ = Add(
            Key("TryParse", CharsIn, Provider, "out @self"),
            isString
                ? $$"""
                public static bool TryParse(global::System.ReadOnlySpan<char> s, global::System.IFormatProvider? provider, out {{name}} result)
                {
                    result = new {{name}}(s.ToString());
                    return true;
                }
                """
                : TryParse(name, tryParse, "global::System.ReadOnlySpan<char> s", "s")
        );
        _ = Add(
            Key("TryParse", BytesIn, Provider, "out @self"),
            isString
                ? $$"""
                public static bool TryParse(global::System.ReadOnlySpan<byte> utf8Text, global::System.IFormatProvider? provider, out {{name}} result)
                {
                    if (global::System.Text.Unicode.Utf8.IsValid(utf8Text))
                    {
                        result = new {{name}}(global::System.Text.Encoding.UTF8.GetString(utf8Text));
                        return true;
                    }

                    result = default;
                    return false;
                }
                """
                : TryParse(name, tryParse, "global::System.ReadOnlySpan<byte> utf8Text", "utf8Text")
        );

        _ = Add(
            Key("op_Equality", "@self", "@self"),
            $"public static bool operator ==({name} left, {name} right) => left.Equals(right);"
        );
        _ = Add(
            Key("op_Inequality", "@self", "@self"),
            $"public static bool operator !=({name} left, {name} right) => !left.Equals(right);"
        );
        _ = Add(
            Key("op_LessThan", "@self", "@self"),
            $"public static bool operator <({name} left, {name} right) => left.CompareTo(right) < 0;"
        );
        _ = Add(
            Key("op_LessThanOrEqual", "@self", "@self"),
            $"public static bool operator <=({name} left, {name} right) => left.CompareTo(right) <= 0;"
        );
        _ = Add(
            Key("op_GreaterThan", "@self", "@self"),
            $"public static bool operator >({name} left, {name} right) => left.CompareTo(right) > 0;"
        );
        _ = Add(
            Key("op_GreaterThanOrEqual", "@self", "@self"),
            $"public static bool operator >=({name} left, {name} right) => left.CompareTo(right) >= 0;"
        );
        _ = Add(
            Key("op_Explicit", type) + ":@self",
            $"public static explicit operator {name}({type} value) => new {name}(value);"
        );
        _ = Add(
            Key("op_Explicit", "@self") + ":" + type,
            $"public static explicit operator {type}({name} id) => id._value;"
        );

        // Guid and Ulid do not implement IConvertible, so their IDs do not either: an ID converts like its raw value.
        var isConvertible = isInteger || isString;
        if (isConvertible)
        {
            const string Convertible = "global::System.IConvertible";
            _ = Add(
                Key(Convertible + ".GetTypeCode"),
                isString
                    ? $"global::System.TypeCode {Convertible}.GetTypeCode() => global::System.TypeCode.String;"
                    : $"global::System.TypeCode {Convertible}.GetTypeCode() => _value.GetTypeCode();"
            );
            foreach (var (method, result) in ConvertibleMethods)
            {
                // The typed overloads of Convert are what the raw type itself calls, and they do not box.
                _ = Add(
                    Key($"{Convertible}.{method}", Provider),
                    isString
                        ? $"{result} {Convertible}.{method}({Provider}? provider) =>\n    global::System.Convert.{method}(_value, provider);"
                        : $"{result} {Convertible}.{method}({Provider}? provider) => global::System.Convert.{method}(_value);"
                );
            }

            _ = Add(
                Key(Convertible + ".ToString", Provider),
                isString
                    ? $"string {Convertible}.ToString({Provider}? provider) => ToString();"
                    : $"string {Convertible}.ToString({Provider}? provider) => _value.ToString(provider);"
            );
            _ = Add(
                Key(Convertible + ".ToType", "global::System.Type", Provider),
                $$"""
                object {{Convertible}}.ToType(global::System.Type conversionType, {{Provider}}? provider) =>
                    conversionType == typeof({{name}})
                        ? this
                        : global::System.Convert.ChangeType(_value, conversionType, provider)!;
                """
            );
        }

        var formattable =
            $"global::System.IUtf8SpanParsable<{name}>, global::System.IFormattable,\n    global::System.ISpanFormattable, global::System.IUtf8SpanFormattable"
            + (isConvertible ? ", global::System.IConvertible" : string.Empty);
        var text = new StringBuilder();
        _ = text.Append(
                $$"""
                {{GeneratedSource.GetAccessibility(
                    declaration.Accessibility
                )}}readonly partial struct {{name}} : global::System.IEquatable<{{name}}>,
                    global::System.IComparable<{{name}}>, global::System.IComparable,
                    global::System.IParsable<{{name}}>, global::System.ISpanParsable<{{name}}>,
                    {{formattable}}
                {
                """
            )
            .Append('\n');
        for (var i = 0; i < members.Count; i++)
        {
            if (i > 0)
            {
                _ = text.Append('\n');
            }

            foreach (var line in members[i].Split('\n'))
            {
                _ = text.Append(line.Length == 0 ? line : "    " + line).Append('\n');
            }
        }

        _ = text.Append('}');

        return text.ToString();
    }

    // Matches the signature keys of IdDeclarationFactory: "@self" stands for the declaring type.
    private static string Key(string name, params string[] parameters) => $"M:{name}({string.Join(",", parameters)})";

    private static string TryParse(string name, string callee, string input, string argument) => $$"""
        public static bool TryParse(
            {{input}},
            global::System.IFormatProvider? provider,
            out {{name}} result
        )
        {
            if ({{callee}}({{argument}}, provider, out var value))
            {
                result = new {{name}}(value);
                return true;
            }

            result = default;
            return false;
        }
        """;
}
