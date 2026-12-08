namespace NetEvolve.Ids.Builders;

using System.Text;

/// <summary>Renders the generated part of an ID struct from its model.</summary>
internal static class IdSourceBuilder
{
    internal static readonly HashSet<string> IntegerTypes =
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

    internal static string Build(IdDeclaration declaration)
    {
        var members = BuildMembers(declaration, out var header);
        var length = header.Length;
        foreach (var member in members)
        {
            length += member.Length + 1;
        }

        return GeneratedSource.Wrap(declaration, length, (source, prefix) =>
        {
            GeneratedSource.AppendIndented(source, prefix, header);
            var memberPrefix = prefix + "    ";
            for (var i = 0; i < members.Count; i++)
            {
                if (i > 0)
                {
                    _ = source.Append('\n');
                }

                GeneratedSource.AppendIndented(source, memberPrefix, members[i]);
            }

            _ = source.Append(prefix).Append("}\n");
        });
    }

    private static List<string> BuildMembers(IdDeclaration declaration, out string header)
    {
        var name = declaration.Name;
        var type = declaration.BackingType;
        var comparer = $"global::System.Collections.Generic.EqualityComparer<{type}>.Default";

        // Integer backing types compare and hash directly; everything else goes through the default comparer.
        var isInteger = IntegerTypes.Contains(type);
        var isEmpty = isInteger ? "_value == default" : $"{comparer}.Equals(_value, default)";
        var equals = isInteger ? "_value == other._value" : $"{comparer}.Equals(_value, other._value)";
        // A non-nullable struct hashes directly; the comparer indirection only makes the JIT spill the value.
        var hashCode = "_value.GetHashCode()";

        // A string is a reference type: null is rejected, comparison is ordinal and
        // only default(TId) holds a null value.
        var isString = type == "string";
        var compareTo = "_value.CompareTo(other._value)";
        var toText = "_value.ToString()";
        if (isString)
        {
            isEmpty = "_value is null";
            // string == is an ordinal comparison; the plain GetHashCode() is the ordinal hash as well.
            // Direct operators and a block-bodied constructor inline without dynamic PGO (NativeAOT).
            equals = "_value == other._value";
            hashCode = "_value is null ? 0 : _value.GetHashCode()";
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
            while (true)
            {
                var plain = "M:" + helperName + "(";
                var generic = "M:" + helperName + "`";
                if (
                    !declared.Any(key =>
                        key.StartsWith(plain, StringComparison.Ordinal)
                        || key.StartsWith(generic, StringComparison.Ordinal)
                    )
                )
                {
                    break;
                }

                helperName += "_";
            }

            return helperName;
        }

        // Integers and Guid have public TryFormat overloads (Guid without a provider, which it ignores):
        // a direct call needs no generic helper. Only Ulid keeps the helper, as no minimum Ulid version is documented.
        var useHelper = declaration.BackingIsUlid;
        var helper = useHelper ? Unique("TryFormatCore") : string.Empty;
        var formatArguments = type == "global::System.Guid" ? "format" : "format, provider";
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
                ? $$"""
                public {{name}}(string value)
                {
                    global::System.ArgumentNullException.ThrowIfNull(value);
                    _value = value;
                }
                """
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
            // Guid.CreateVersion7 exists from .NET 9; .NET 8 falls back to a random Guid.
            _ = Add(
                "M:New()",
                $"#if NET9_0_OR_GREATER\npublic static {name} New() => new {name}(global::System.Guid.CreateVersion7());\n#else\npublic static {name} New() => new {name}(global::System.Guid.NewGuid());\n#endif"
            );
        }
        if (declaration.BackingIsUlid)
        {
            _ = Add("M:New()", $"public static {name} New() => new {name}(global::ByteAether.Ulid.Ulid.New());");
        }

        _ = Add("M:Equals(@self)", $"public bool Equals({name} other) => {equals};");
        _ = Add("M:CompareTo(@self)", $"public int CompareTo({name} other) => {compareTo};");
        _ = Add(
            "M:global::System.IComparable.CompareTo(object)",
            $$"""
            int global::System.IComparable.CompareTo(object? obj) =>
                obj is null ? 1
                : obj is {{name}} other ? CompareTo(other)
                : throw new global::System.ArgumentException("Object must be of type {{name}}.", nameof(obj));
            """
        );
        _ = Add(
            "M:Equals(object)",
            $"public override bool Equals(object? obj) => obj is {name} other && Equals(other);"
        );
        _ = Add("M:GetHashCode()", $"public override int GetHashCode() => {hashCode};");
        _ = Add("M:ToString()", $"public override string ToString() => {toText};");
        _ = Add(
            $"M:ToString(string,{Provider})",
            isString
                ? "public string ToString(string? format, global::System.IFormatProvider? provider) => ToString();"
                : $"""
                public string ToString(string? format, global::System.IFormatProvider? provider) =>
                    _value.ToString(format, provider);
                """
        );
        // A string has no span TryFormat of its own: the value is copied (UTF-16) or encoded (UTF-8) directly.
        var needsChars = Add(
            $"M:TryFormat({Chars},out int,{CharsIn},{Provider})",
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
                ) => {{(
                    useHelper
                        ? $"{helper}(_value, destination, out charsWritten, format, provider)"
                        : $"_value.TryFormat(destination, out charsWritten, {formatArguments})"
                )}};
                """
        );
        var needsBytes = Add(
            $"M:TryFormat({Bytes},out int,{CharsIn},{Provider})",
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
                ) => {{(
                    useHelper
                        ? $"{helper}(_value, utf8Destination, out bytesWritten, format, provider)"
                        : $"_value.TryFormat(utf8Destination, out bytesWritten, {formatArguments})"
                )}};
                """
        );
        if (needsChars && useHelper)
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

        if (needsBytes && useHelper)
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
            $"M:Parse(string,{Provider})",
            isString
                ? $"public static {name} Parse(string s, global::System.IFormatProvider? provider) => new {name}(s);"
                : $"public static {name} Parse(string s, global::System.IFormatProvider? provider) =>\n    new {name}({parse}(s, provider));"
        );
        _ = Add(
            $"M:Parse({CharsIn},{Provider})",
            isString
                ? $"public static {name} Parse(global::System.ReadOnlySpan<char> s, global::System.IFormatProvider? provider) =>\n    new {name}(s.ToString());"
                : $"public static {name} Parse(global::System.ReadOnlySpan<char> s, global::System.IFormatProvider? provider) =>\n    new {name}({parse}(s, provider));"
        );
        _ = Add(
            $"M:Parse({BytesIn},{Provider})",
            isString
                    ? $$"""
                    public static {{name}} Parse(global::System.ReadOnlySpan<byte> utf8Text, global::System.IFormatProvider? provider) =>
                        global::System.Text.Unicode.Utf8.IsValid(utf8Text)
                            ? new {{name}}(global::System.Text.Encoding.UTF8.GetString(utf8Text))
                            : throw new global::System.FormatException("The value is not valid UTF-8.");
                    """
                : type == "global::System.Guid"
                    ? $$"""
                    #if NET10_0_OR_GREATER
                    public static {{name}} Parse(global::System.ReadOnlySpan<byte> utf8Text, global::System.IFormatProvider? provider) =>
                        new {{name}}(global::System.Guid.Parse(utf8Text, provider));
                    #else
                    public static {{name}} Parse(global::System.ReadOnlySpan<byte> utf8Text, global::System.IFormatProvider? provider)
                    {
                        // Guid has the UTF-8 overloads from .NET 10: transcode into a bounded stack buffer (a Guid text is at most 68 chars).
                        global::System.Span<char> chars = stackalloc char[256];
                        if (
                            utf8Text.Length <= chars.Length
                            && global::System.Text.Unicode.Utf8.ToUtf16(utf8Text, chars, out _, out var written, false, true) == global::System.Buffers.OperationStatus.Done
                        )
                        {
                            return new {{name}}(global::System.Guid.Parse(chars.Slice(0, written), provider));
                        }

                        throw new global::System.FormatException("The value is not a valid UTF-8 encoded Guid.");
                    }
                    #endif
                    """
                : $"public static {name} Parse(global::System.ReadOnlySpan<byte> utf8Text, global::System.IFormatProvider? provider) =>\n    new {name}({parse}(utf8Text, provider));"
        );
        _ = Add(
            $"M:TryParse(string,{Provider},out @self)",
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
            $"M:TryParse({CharsIn},{Provider},out @self)",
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
            $"M:TryParse({BytesIn},{Provider},out @self)",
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
                : type == "global::System.Guid"
                    ? "#if NET10_0_OR_GREATER\n"
                        + TryParse(name, tryParse, "global::System.ReadOnlySpan<byte> utf8Text", "utf8Text")
                        + $$"""

                        #else
                        public static bool TryParse(global::System.ReadOnlySpan<byte> utf8Text, global::System.IFormatProvider? provider, out {{name}} result)
                        {
                            global::System.Span<char> chars = stackalloc char[256];
                            if (
                                utf8Text.Length <= chars.Length
                                && global::System.Text.Unicode.Utf8.ToUtf16(utf8Text, chars, out _, out var written, false, true) == global::System.Buffers.OperationStatus.Done
                                && global::System.Guid.TryParse(chars.Slice(0, written), provider, out var value)
                            )
                            {
                                result = new {{name}}(value);
                                return true;
                            }

                            result = default;
                            return false;
                        }
                        #endif
                        """
                : TryParse(name, tryParse, "global::System.ReadOnlySpan<byte> utf8Text", "utf8Text")
        );

        // Integers compare directly (branchless-capable) unless the user supplied CompareTo, which the operators must honor.
        var direct = isInteger && !declared.Contains("M:CompareTo(@self)");
        var (lhs, rhs) = direct ? ("left._value", "right._value") : ("left.CompareTo(right)", "0");
        _ = Add(
            "M:op_Equality(@self,@self)",
            $"public static bool operator ==({name} left, {name} right) => left.Equals(right);"
        );
        _ = Add(
            "M:op_Inequality(@self,@self)",
            $"public static bool operator !=({name} left, {name} right) => !left.Equals(right);"
        );
        _ = Add(
            "M:op_LessThan(@self,@self)",
            $"public static bool operator <({name} left, {name} right) => {lhs} < {rhs};"
        );
        _ = Add(
            "M:op_LessThanOrEqual(@self,@self)",
            $"public static bool operator <=({name} left, {name} right) => {lhs} <= {rhs};"
        );
        _ = Add(
            "M:op_GreaterThan(@self,@self)",
            $"public static bool operator >({name} left, {name} right) => {lhs} > {rhs};"
        );
        _ = Add(
            "M:op_GreaterThanOrEqual(@self,@self)",
            $"public static bool operator >=({name} left, {name} right) => {lhs} >= {rhs};"
        );
        _ = Add(
            Key("op_Explicit", type) + ":@self",
            $"public static explicit operator {name}({type} value) => new {name}(value);"
        );
        _ = Add($"M:op_Explicit(@self):{type}", $"public static explicit operator {type}({name} id) => id._value;");

        var formattable =
            $"global::System.IUtf8SpanParsable<{name}>, global::System.IFormattable,\n    global::System.ISpanFormattable, global::System.IUtf8SpanFormattable";
        header = $$"""
            {{GeneratedSource.GetAccessibility(
                declaration.Accessibility
            )}}readonly partial struct {{name}} : global::System.IEquatable<{{name}}>,
                global::System.IComparable<{{name}}>, global::System.IComparable,
                global::System.IParsable<{{name}}>, global::System.ISpanParsable<{{name}}>,
                {{formattable}}
            {
            """;
        return members;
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
