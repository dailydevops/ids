namespace NetEvolve.Ids.Builders;

using System.Text;
using NetEvolve.Ids.Declarations;
using NetEvolve.Ids.Integration;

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

    private static readonly GeneratedSource.Using[] _usings =
    [
        "System",
        "System.Buffers=OperationStatus",
        "System.Collections.Generic=EqualityComparer",
        "System.Diagnostics=DebuggerDisplay,DebuggerStepThrough,DebuggerNonUserCode",
        "System.Diagnostics.CodeAnalysis=NotNullWhen",
        "System.Text=Encoding.",
        "System.Text.Unicode=Utf8.",
    ];

    /// <summary>
    /// The file of the ID: its generated part, followed by <paramref name="sections"/>, the partial declarations of its
    /// integrations. One file per ID instead of one per integration saves the compiler the fixed cost of a syntax tree.
    /// </summary>
    internal static string Build(
        IdDeclaration declaration,
        GuidKind guidKind = GuidKind.Auto,
        List<(GeneratedSource.Using[] Usings, string Text)>? sections = null
    )
    {
        sections ??= [];
        var members = BuildMembers(declaration, guidKind, out var header);
        var length = header.Length + GeneratedSource.Length(sections) + 128;
        foreach (var text in members)
        {
            length += text.Length + 1;
        }

        bool Mentions(string token)
        {
            if (header.IndexOf(token, StringComparison.Ordinal) >= 0 || GeneratedSource.Mentions(sections, token))
            {
                return true;
            }

            foreach (var member in members)
            {
                if (member.IndexOf(token, StringComparison.Ordinal) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        return GeneratedSource.Wrap(
            declaration,
            GeneratedSource.Usings(_usings, sections),
            length,
            (source, prefix) =>
            {
                var generatedCode = !declaration.HasGeneratedCodeAttribute;
                var coverage = !declaration.HasExcludeFromCodeCoverageAttribute;
                // The attributes go once on this declaration, the first of the ID in the file, as neither allows multiple uses.
                // The other partial declarations and every member are covered by them; so are the members of the user, but
                // an attribute that the user wrote on the ID is not repeated (CS0579).
                if (generatedCode)
                {
                    _ = source.Append(prefix).Append(GeneratedSource.GeneratedCode).Append('\n');
                }

                if (coverage)
                {
                    _ = source.Append(prefix).Append(GeneratedSource.ExcludeFromCodeCoverage).Append('\n');
                }

                var marked = GeneratedSource.AppendIndented(source, prefix, header, GeneratedSource.Marking.Types);
                var memberPrefix = $"{prefix}    ";
                for (var i = 0; i < members.Count; i++)
                {
                    if (i > 0)
                    {
                        _ = source.Append('\n');
                    }

                    _ = GeneratedSource.AppendIndented(source, memberPrefix, members[i]);
                }

                _ = source.Append(prefix).Append("}\n");
                if (sections.Count > 0)
                {
                    _ = source.Append('\n');
                    marked |= GeneratedSource.AppendSections(source, prefix, sections);
                }

                return (generatedCode || marked, coverage || marked);
            },
            Mentions
        );
    }

    private static List<string> BuildMembers(IdDeclaration declaration, GuidKind guidKind, out string header)
    {
        var name = declaration.Name;
        var type = declaration.BackingType;
        var comparer = $"EqualityComparer<{type}>.Default";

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

        // Integers, Guid (without a provider, which it ignores) and Ulid (every published version) have public
        // TryFormat overloads: a direct call needs no generic helper.
        var formatArguments = type == "global::System.Guid" ? "format" : "format, provider";
        var parse = $"{type}.Parse";
        var tryParse = $"{type}.TryParse";

        const string Provider = "global::System.IFormatProvider";
        const string Chars = "global::System.Span<char>";
        const string Bytes = "global::System.Span<byte>";
        const string CharsIn = "global::System.ReadOnlySpan<char>";
        const string BytesIn = "global::System.ReadOnlySpan<byte>";

        // The hook is a direct call of the method of the user.
        var stored = declaration.HasNormalizeInput ? "NormalizeInput(value)" : "value";
        // A constructor of the user replaces the generated one, so no hook runs anywhere (NEID0014).
        var validates = declaration.HasValidate && !declared.Contains(Key(".ctor", type));
        // Every value that is parsed goes through this; with Validate it has to fail with a FormatException.
        var parsed = validates ? "__FromParsed" : $"new {name}";
        // What TryParse does with the parsed value, in pieces that need no string of their own for an ID without Validate.
        var accept = validates
            ? (Before: "return TryCreate(", Name: string.Empty, After: "value, out result, out _);")
            : (Before: "result = new ", Name: name, After: "(value);\n        return true;");

        _ = Add("N:_value", $"private readonly {type} _value;");
        _ = Add(
            Key(".ctor", type),
            validates
                    ? $$"""
                    public {{name}}({{type}} value)
                    {
                        {{(
                        isString ? "ArgumentNullException.ThrowIfNull(value);\n    " : string.Empty
                    )}}_value = {{stored}};
                        if (__ValidationError(_value) is { } error)
                        {
                            __ThrowInvalidValue(error);
                        }
                    }
                    """
                : isString
                    ? $$"""
                    public {{name}}(string value)
                    {
                        ArgumentNullException.ThrowIfNull(value);
                        _value = {{stored}};
                    }
                    """
                : $"public {name}({type} value) => _value = {stored};"
        );
        if (declaration.HasHook)
        {
            AddHookMembers(declaration, validates, Add);
        }

        _ = Add(
            "N:Value",
            isString
                ? "/// <summary>The raw value; <see langword=\"null\"/> only for <c>default</c> (see <c>Empty</c>).</summary>\npublic string Value => _value;"
                : $"public {type} Value => _value;"
        );
        _ = Add("N:Empty", $"public static {name} Empty => default;");
        _ = Add("N:IsEmpty", $"public bool IsEmpty => {isEmpty};");
        AddInstances(declaration, members);
        if (type == "global::System.Guid")
        {
            // Guid.CreateVersion7 exists from .NET 9; .NET 8 falls back to a random Guid.
            // [assembly: IdGuidGeneration(IdGuidKind.Version4)] keeps the .NET 8 behavior on every target framework.
            _ = Add(
                "M:New()",
                guidKind == GuidKind.Version4
                    ? $"public static {name} New() => new {name}(global::System.Guid.NewGuid());"
                    : $"#if NET9_0_OR_GREATER\npublic static {name} New() => new {name}(global::System.Guid.CreateVersion7());\n#else\npublic static {name} New() => new {name}(global::System.Guid.NewGuid());\n#endif"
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
            int IComparable.CompareTo(object? obj) =>
                obj is null ? 1
                : obj is {{name}} other ? CompareTo(other)
                : throw new ArgumentException("Object must be of type {{name.TrimStart('@')}}.", nameof(obj));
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
                ? "public string ToString(string? format, IFormatProvider? provider) => ToString();"
                : $"""
                public string ToString(string? format, IFormatProvider? provider) =>
                    _value.ToString(format, provider);
                """
        );
        // A string has no span TryFormat of its own: the value is copied (UTF-16) or encoded (UTF-8) directly.
        _ = Add(
            $"M:TryFormat({Chars},out int,{CharsIn},{Provider})",
            isString
                ? """
                public bool TryFormat(
                    Span<char> destination,
                    out int charsWritten,
                    ReadOnlySpan<char> format,
                    IFormatProvider? provider
                )
                {
                    var text = _value ?? string.Empty;
                    if (MemoryExtensions.AsSpan(text).TryCopyTo(destination))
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
                    Span<char> destination,
                    out int charsWritten,
                    ReadOnlySpan<char> format,
                    IFormatProvider? provider
                ) => _value.TryFormat(destination, out charsWritten, {{formatArguments}});
                """
        );
        _ = Add(
            $"M:TryFormat({Bytes},out int,{CharsIn},{Provider})",
            isString
                ? """
                public bool TryFormat(
                    Span<byte> utf8Destination,
                    out int bytesWritten,
                    ReadOnlySpan<char> format,
                    IFormatProvider? provider
                )
                {
                    var status = Utf8.FromUtf16(
                        _value ?? string.Empty,
                        utf8Destination,
                        out _,
                        out bytesWritten
                    );
                    if (status == OperationStatus.Done)
                    {
                        return true;
                    }

                    bytesWritten = 0;
                    return false;
                }
                """
                : $$"""
                public bool TryFormat(
                    Span<byte> utf8Destination,
                    out int bytesWritten,
                    ReadOnlySpan<char> format,
                    IFormatProvider? provider
                ) => _value.TryFormat(utf8Destination, out bytesWritten, {{formatArguments}});
                """
        );
        _ = Add(
            $"M:Parse(string,{Provider})",
            isString
                ? $"public static {name} Parse(string s, IFormatProvider? provider) => {parsed}(s);"
                : $"public static {name} Parse(string s, IFormatProvider? provider) =>\n    {parsed}({parse}(s, provider));"
        );
        _ = Add(
            $"M:Parse({CharsIn},{Provider})",
            isString
                ? $"public static {name} Parse(ReadOnlySpan<char> s, IFormatProvider? provider) =>\n    {parsed}(s.ToString());"
                : $"public static {name} Parse(ReadOnlySpan<char> s, IFormatProvider? provider) =>\n    {parsed}({parse}(s, provider));"
        );
        _ = Add(
            $"M:Parse({BytesIn},{Provider})",
            isString
                    ? $$"""
                    public static {{name}} Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider) =>
                        Utf8.IsValid(utf8Text)
                            ? {{parsed}}(Encoding.UTF8.GetString(utf8Text))
                            : throw new FormatException("The value is not valid UTF-8.");
                    """
                : type == "global::System.Guid"
                    ? $$"""
                    #if NET10_0_OR_GREATER
                    public static {{name}} Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider) =>
                        {{parsed}}(global::System.Guid.Parse(utf8Text, provider));
                    #else
                    public static {{name}} Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider)
                    {
                        // Guid has the UTF-8 overloads from .NET 10: transcode into a bounded stack buffer (a Guid text is at most 68 chars).
                        Span<char> chars = stackalloc char[256];
                        if (
                            utf8Text.Length <= chars.Length
                            && Utf8.ToUtf16(utf8Text, chars, out _, out var written, false, true) == OperationStatus.Done
                        )
                        {
                            return {{parsed}}(global::System.Guid.Parse(chars.Slice(0, written), provider));
                        }

                        throw new FormatException("The value is not a valid UTF-8 encoded Guid.");
                    }
                    #endif
                    """
                : $"public static {name} Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider) =>\n    {parsed}({parse}(utf8Text, provider));"
        );
        _ = Add(
            $"M:TryParse(string,{Provider},out @self)",
            isString && validates
                    ? $"public static bool TryParse(\n    [NotNullWhen(true)] string? s,\n    IFormatProvider? provider,\n    out {name} result\n) => TryCreate(s, out result, out _);"
                : isString
                    ? """
                    public static bool TryParse(
                        [NotNullWhen(true)] string? s,
                        IFormatProvider? provider,
                        out %s result
                    )
                    {
                        result = s is null ? default : new %s(s);
                        return s is not null;
                    }
                    """.Replace("%s", name)
                : TryParse(name, tryParse, "[NotNullWhen(true)] string? s", "s", accept)
        );
        _ = Add(
            $"M:TryParse({CharsIn},{Provider},out @self)",
            isString && validates
                    ? $"public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out {name} result) =>\n    TryCreate(s.ToString(), out result, out _);"
                : isString
                    ? $$"""
                    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out {{name}} result)
                    {
                        result = new {{name}}(s.ToString());
                        return true;
                    }
                    """
                : TryParse(name, tryParse, "ReadOnlySpan<char> s", "s", accept)
        );
        _ = Add(
            $"M:TryParse({BytesIn},{Provider},out @self)",
            isString
                    ? $$"""
                    public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out {{name}} result)
                    {
                        if (Utf8.IsValid(utf8Text))
                        {
                            {{(
                        validates
                            ? "return TryCreate(Encoding.UTF8.GetString(utf8Text), out result, out _);"
                            : "result = new " + name + "(Encoding.UTF8.GetString(utf8Text));\n        return true;"
                    )}}
                        }

                        result = default;
                        return false;
                    }
                    """
                : type == "global::System.Guid"
                    ? $$"""
                    #if NET10_0_OR_GREATER
                    {{TryParse(name, tryParse, "ReadOnlySpan<byte> utf8Text", "utf8Text", accept)}}
                    #else
                    public static bool TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, out {{name}} result)
                    {
                        Span<char> chars = stackalloc char[256];
                        if (
                            utf8Text.Length <= chars.Length
                            && Utf8.ToUtf16(utf8Text, chars, out _, out var written, false, true) == OperationStatus.Done
                            && global::System.Guid.TryParse(chars.Slice(0, written), provider, out var value)
                        )
                        {
                            {{accept.Before}}{{accept.Name}}{{accept.After}}
                        }

                        result = default;
                        return false;
                    }
                    #endif
                    """
                : TryParse(name, tryParse, "ReadOnlySpan<byte> utf8Text", "utf8Text", accept)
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
            $"{Key("op_Explicit", type)}:@self",
            $"public static explicit operator {name}({type} value) => new {name}(value);"
        );
        _ = Add($"M:op_Explicit(@self):{type}", $"public static explicit operator {type}({name} id) => id._value;");

        var formattable = $"IUtf8SpanParsable<{name}>, IFormattable,\n    ISpanFormattable, IUtf8SpanFormattable";
        // An attribute of the user wins; a second one would be CS0579. DebuggerDisplay reads a field, which needs no function
        // evaluation, so the value shows in a dump as well. The other two make the debugger step over the ID; on the type
        // they cost one attribute each instead of one per member, and cover the members of the user as well.
        const string Display = "[DebuggerDisplay(\"{_value}\")]\n";
        const string StepThrough = "[DebuggerStepThrough]\n";
        const string NonUserCode = "[DebuggerNonUserCode]\n";
        var debugger = declaration
            is {
                HasDebuggerDisplayAttribute: false,
                HasDebuggerStepThroughAttribute: false,
                HasDebuggerNonUserCodeAttribute: false
            }
            ? Display + StepThrough + NonUserCode
            : (declaration.HasDebuggerDisplayAttribute ? string.Empty : Display)
                + (declaration.HasDebuggerStepThroughAttribute ? string.Empty : StepThrough)
                + (declaration.HasDebuggerNonUserCodeAttribute ? string.Empty : NonUserCode);
        header = $$"""
            {{debugger}}{{GeneratedSource.GetAccessibility(
                declaration.Accessibility
            )}}readonly partial struct {{name}} : IEquatable<{{name}}>,
                IComparable<{{name}}>, IComparable,
                IParsable<{{name}}>, ISpanParsable<{{name}}>,
                {{formattable}}
            {
            """;
        return members;
    }

    // A property per valid [IdInstance]; it skips the hooks, so it uses the unchecked constructor where there is one.
    private static void AddInstances(IdDeclaration declaration, List<string> members)
    {
        var name = declaration.Name;
        foreach (var instance in declaration.Instances.AsImmutableArray())
        {
            if (instance.IsValid)
            {
                members.Add(
                    $"{Summary(instance.Description)}public static {name} {IdDeclarationFactory.Escape(instance.Name)} => {UncheckedConstruction.Create(declaration, name, instance.Value!)};"
                );
            }
        }
    }

    // The description as XML documentation: every kind of line break starts a new comment line, characters that XML
    // cannot hold are dropped.
    private static string Summary(string? description)
    {
        if (string.IsNullOrEmpty(description))
        {
            return string.Empty;
        }

        var text = new StringBuilder("/// <summary>\n/// ");
        for (var i = 0; i < description!.Length; i++)
        {
            var c = description[i];
            _ = c switch
            {
                '\r' when i + 1 < description.Length && description[i + 1] == '\n' => text,
                '\r' or '\n' or '\u0085' or '\u2028' or '\u2029' => text.Append("\n/// "),
                '&' => text.Append("&amp;"),
                '<' => text.Append("&lt;"),
                '>' => text.Append("&gt;"),
                _ when char.IsSurrogatePair(description, i) => text.Append(c).Append(description[++i]),
                _ when char.IsSurrogate(c) || (c < ' ' && c != '\t') || c >= '\uFFFE' => text,
                _ => text.Append(c),
            };
        }

        return text.Append("\n/// </summary>\n").ToString();
    }

    // Only for an ID with a hook: the constructor that skips it, TryCreate, and what Validate needs.
    private static void AddHookMembers(IdDeclaration declaration, bool validates, Func<string, string, bool> add)
    {
        var name = declaration.Name;
        var type = declaration.BackingType;
        var isString = type == "string";

        // The key is free by construction, see UncheckedConstruction.
        _ = add(
            string.Empty,
            $"private {name}({type} value{UncheckedConstruction.Parameters(declaration)}) => _value = value;"
        );

        _ = add(string.Empty, UncheckedConstruction.MarkerDeclaration(declaration));

        // The attribute on the member tells a referencing assembly that TryCreate is the generated one.
        var parameter = isString ? "[NotNullWhen(true)] string? value" : $"{type} value";
        var guard = isString
            ? """
                    if (value is null)
                    {
                        id = default;
                        error = "The value must not be null.";
                        return false;
                    }


                """
            : string.Empty;
        var normalize = declaration.HasNormalizeInput ? "    value = NormalizeInput(value);\n" : string.Empty;
        var create = validates
            ? $$"""
                {{normalize}}    error = __ValidationError(value);
                    if (error is null)
                    {
                        id = {{UncheckedConstruction.Create(declaration, name, "value")}};
                        return true;
                    }

                    id = default;
                    return false;
                """
            : $$"""
                    id = new {{name}}(value);
                    error = null;
                    return true;
                """;
        _ = add(
            Key("TryCreate", type, "out @self", "out string"),
            $$"""
            {{GeneratedSource.GeneratedCode}}
            public static bool TryCreate({{parameter}}, out {{name}} id, [NotNullWhen(false)] out string? error)
            {
            {{guard}}{{create}}
            }
            """
        );

        if (!validates)
        {
            return;
        }

        const string NoInlining =
            "[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]";
        AddValidationError(declaration, NoInlining, add);
        _ = add(
            string.Empty,
            $"""
            {NoInlining}
            private static void __ThrowInvalidValue(string error) =>
                throw new ArgumentException(error, "value");
            """
        );
        var nullCheck = isString ? "    ArgumentNullException.ThrowIfNull(value);\n" : string.Empty;
        _ = add(
            string.Empty,
            $$"""
            private static {{name}} __FromParsed({{type}} value)
            {
            {{nullCheck}}    return TryCreate(value, out var id, out var error) ? id : __ThrowInvalidText(error);
            }
            """
        );
        _ = add(
            string.Empty,
            $"""
            {NoInlining}
            private static {name} __ThrowInvalidText(string? error) => throw new FormatException(error);
            """
        );
    }

    // The one place that judges a value: every checked entry point comes here. A pre-set value is valid too, but it is only
    // compared once Validate has rejected, so a valid value costs no comparison.
    private static void AddValidationError(IdDeclaration declaration, string noInlining, Func<string, string, bool> add)
    {
        var type = declaration.BackingType;
        var presets = string.Join(
            " || ",
            declaration
                .Instances.AsImmutableArray()
                .Where(static instance => instance.IsValid)
                .Select(static instance => $"value.Equals({instance.Value})")
                .Distinct()
        );
        var judge =
            presets.Length == 0
                ? "Validate(value)"
                : "Validate(value) is { } error ? __UnlessPreset(value, error) : null";
        _ = add(
            string.Empty,
            $"""
            // The one place that judges a value: every checked entry point comes here.
            private static string? __ValidationError({type} value) => {judge};
            """
        );
        if (presets.Length > 0)
        {
            _ = add(
                string.Empty,
                $"""
                {noInlining}
                private static string? __UnlessPreset({type} value, string error) => {presets} ? null : error;
                """
            );
        }
    }

    // Matches the signature keys of IdDeclarationFactory: "@self" stands for the declaring type.
    private static string Key(string name, params string[] parameters) => $"M:{name}({string.Join(",", parameters)})";

    private static string TryParse(
        string name,
        string callee,
        string input,
        string argument,
        (string Before, string Name, string After) accept
    ) => $$"""
        public static bool TryParse(
            {{input}},
            IFormatProvider? provider,
            out {{name}} result
        )
        {
            if ({{callee}}({{argument}}, provider, out var value))
            {
                {{accept.Before}}{{accept.Name}}{{accept.After}}
            }

            result = default;
            return false;
        }
        """;
}
