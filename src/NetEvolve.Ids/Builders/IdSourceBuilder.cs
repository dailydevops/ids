namespace NetEvolve.Ids.Builders;

using System.Text;
using NetEvolve.CodeBuilder;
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
        List<(GeneratedSource.Using[] Usings, Action<CSharpCodeBuilder> Write)>? sections = null
    ) =>
        GeneratedSource.Wrap(
            declaration,
            [(_usings, source => Write(source, declaration, guidKind)), .. sections ?? []]
        );

    private static void Write(CSharpCodeBuilder source, IdDeclaration declaration, GuidKind guidKind)
    {
        // The attributes go once on this declaration, the first of the ID in the file, as neither allows multiple uses.
        // The other partial declarations and every member are covered by them; so are the members of the user, but
        // an attribute that the user wrote on the ID is not repeated (CS0579).
        if (!declaration.HasGeneratedCodeAttribute)
        {
            _ = source.AppendLine(GeneratedSource.GeneratedCode);
        }

        if (!declaration.HasExcludeFromCodeCoverageAttribute)
        {
            _ = source.AppendLine(GeneratedSource.ExcludeFromCodeCoverage);
        }

        WriteMembers(source, declaration, guidKind);
        _ = source.Append('}');
    }

    private static void WriteMembers(CSharpCodeBuilder source, IdDeclaration declaration, GuidKind guidKind)
    {
        var name = declaration.Name;
        var type = declaration.BackingType;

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
        _ = source.AppendLines(
            $$"""
            {{debugger}}{{GeneratedSource.GetAccessibility(
                declaration.Accessibility
            )}}readonly partial struct {{name}} : IEquatable<{{name}}>,
                IComparable<{{name}}>, IComparable,
                IParsable<{{name}}>, ISpanParsable<{{name}}>,
                IUtf8SpanParsable<{{name}}>, IFormattable,
                ISpanFormattable, IUtf8SpanFormattable
            """
        );
        _ = source.Append('{');

        // Integer backing types compare and hash directly; everything else goes through the default comparer.
        var isInteger = IntegerTypes.Contains(type);
        var isEmpty = isInteger ? "_value == default" : $"EqualityComparer<{type}>.Default.Equals(_value, default)";
        var equals = isInteger
            ? "_value == other._value"
            : $"EqualityComparer<{type}>.Default.Equals(_value, other._value)";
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
        var first = true;

        // Only members the user did not declare are generated; the user's version is the one that runs. True if the
        // caller is to write the member.
        bool Open(string key)
        {
            if (declared.Contains(key))
            {
                return false;
            }

            if (!first)
            {
                _ = source.AppendLine();
            }

            first = false;
            return true;
        }

        bool Add(string key, string text)
        {
            if (!Open(key))
            {
                return false;
            }

            _ = source.AppendLines(text);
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
        var parsed = validates ? "__FromParsed" : "new ";
        var parsedName = validates ? string.Empty : name;
        // What TryParse does with the parsed value, in pieces that need no string of their own for an ID without Validate.
        var accept = validates
            ? (Before: "return TryCreate(", Name: string.Empty, After: "value, out result, out _);")
            : (Before: "result = new ", Name: name, After: "(value);\n        return true;");

        if (Open("N:_value"))
        {
            _ = source.AppendLines($"private readonly {type} _value;");
        }
        if (Open(Key(".ctor", type)))
        {
            if (validates)
            {
                _ = source.AppendLines(
                    $$"""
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
                );
            }
            else if (isString)
            {
                _ = source.AppendLines(
                    $$"""
                    public {{name}}(string value)
                    {
                        ArgumentNullException.ThrowIfNull(value);
                        _value = {{stored}};
                    }
                    """
                );
            }
            else
            {
                _ = source.AppendLines($"public {name}({type} value) => _value = {stored};");
            }
        }
        if (declaration.HasHook)
        {
            AddHookMembers(declaration, validates, Add);
        }

        if (Open("N:Value"))
        {
            if (isString)
            {
                _ = source.AppendLines(
                    "/// <summary>The raw value; <see langword=\"null\"/> only for <c>default</c> (see <c>Empty</c>).</summary>\npublic string Value => _value;"
                );
            }
            else
            {
                _ = source.AppendLines($"public {type} Value => _value;");
            }
        }
        if (Open("N:Empty"))
        {
            _ = source.AppendLines($"public static {name} Empty => default;");
        }
        if (Open("N:IsEmpty"))
        {
            _ = source.AppendLines($"public bool IsEmpty => {isEmpty};");
        }
        AddInstances(declaration, Add);
        if (type == "global::System.Guid")
        {
            // Guid.CreateVersion7 exists from .NET 9; .NET 8 falls back to a random Guid.
            // [assembly: IdGuidGeneration(IdGuidKind.Version4)] keeps the .NET 8 behavior on every target framework.
            if (Open("M:New()"))
            {
                if (guidKind == GuidKind.Version4)
                {
                    _ = source.AppendLines($"public static {name} New() => new {name}(global::System.Guid.NewGuid());");
                }
                else
                {
                    _ = source.AppendLines(
                        $"#if NET9_0_OR_GREATER\npublic static {name} New() => new {name}(global::System.Guid.CreateVersion7());\n#else\npublic static {name} New() => new {name}(global::System.Guid.NewGuid());\n#endif"
                    );
                }
            }
        }
        if (declaration.BackingIsUlid)
        {
            if (Open("M:New()"))
            {
                _ = source.AppendLines(
                    $"public static {name} New() => new {name}(global::ByteAether.Ulid.Ulid.New());"
                );
            }
        }

        if (Open("M:Equals(@self)"))
        {
            _ = source.AppendLines($"public bool Equals({name} other) => {equals};");
        }
        if (Open("M:CompareTo(@self)"))
        {
            _ = source.AppendLines($"public int CompareTo({name} other) => {compareTo};");
        }
        if (Open("M:global::System.IComparable.CompareTo(object)"))
        {
            _ = source.AppendLines(
                $$"""
                int IComparable.CompareTo(object? obj) =>
                    obj is null ? 1
                    : obj is {{name}} other ? CompareTo(other)
                    : throw new ArgumentException("Object must be of type {{name.TrimStart('@')}}.", nameof(obj));
                """
            );
        }
        if (Open("M:Equals(object)"))
        {
            _ = source.AppendLines(
                $"public override bool Equals(object? obj) => obj is {name} other && Equals(other);"
            );
        }
        if (Open("M:GetHashCode()"))
        {
            _ = source.AppendLines($"public override int GetHashCode() => {hashCode};");
        }
        if (Open("M:ToString()"))
        {
            _ = source.AppendLines($"public override string ToString() => {toText};");
        }
        if (Open($"M:ToString(string,{Provider})"))
        {
            if (isString)
            {
                _ = source.AppendLines(
                    "public string ToString(string? format, IFormatProvider? provider) => ToString();"
                );
            }
            else
            {
                _ = source.AppendLines(
                    $"""
                    public string ToString(string? format, IFormatProvider? provider) =>
                        _value.ToString(format, provider);
                    """
                );
            }
        }
        // A string has no span TryFormat of its own: the value is copied (UTF-16) or encoded (UTF-8) directly.
        if (Open($"M:TryFormat({Chars},out int,{CharsIn},{Provider})"))
        {
            if (isString)
            {
                _ = source.AppendLines(
                    """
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
                );
            }
            else
            {
                _ = source.AppendLines(
                    $$"""
                    public bool TryFormat(
                        Span<char> destination,
                        out int charsWritten,
                        ReadOnlySpan<char> format,
                        IFormatProvider? provider
                    ) => _value.TryFormat(destination, out charsWritten, {{formatArguments}});
                    """
                );
            }
        }
        if (Open($"M:TryFormat({Bytes},out int,{CharsIn},{Provider})"))
        {
            if (isString)
            {
                _ = source.AppendLines(
                    """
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
                );
            }
            else
            {
                _ = source.AppendLines(
                    $$"""
                    public bool TryFormat(
                        Span<byte> utf8Destination,
                        out int bytesWritten,
                        ReadOnlySpan<char> format,
                        IFormatProvider? provider
                    ) => _value.TryFormat(utf8Destination, out bytesWritten, {{formatArguments}});
                    """
                );
            }
        }
        if (Open($"M:Parse(string,{Provider})"))
        {
            if (isString)
            {
                _ = source.AppendLines(
                    $"public static {name} Parse(string s, IFormatProvider? provider) => {parsed}{parsedName}(s);"
                );
            }
            else
            {
                _ = source.AppendLines(
                    $"public static {name} Parse(string s, IFormatProvider? provider) =>\n    {parsed}{parsedName}({parse}(s, provider));"
                );
            }
        }
        if (Open($"M:Parse({CharsIn},{Provider})"))
        {
            if (isString)
            {
                _ = source.AppendLines(
                    $"public static {name} Parse(ReadOnlySpan<char> s, IFormatProvider? provider) =>\n    {parsed}{parsedName}(s.ToString());"
                );
            }
            else
            {
                _ = source.AppendLines(
                    $"public static {name} Parse(ReadOnlySpan<char> s, IFormatProvider? provider) =>\n    {parsed}{parsedName}({parse}(s, provider));"
                );
            }
        }
        if (Open($"M:Parse({BytesIn},{Provider})"))
        {
            if (isString)
            {
                _ = source.AppendLines(
                    $$"""
                    public static {{name}} Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider) =>
                        Utf8.IsValid(utf8Text)
                            ? {{parsed}}{{parsedName}}(Encoding.UTF8.GetString(utf8Text))
                            : throw new FormatException("The value is not valid UTF-8.");
                    """
                );
            }
            else if (type == "global::System.Guid")
            {
                _ = source.AppendLines(
                    $$"""
                    #if NET10_0_OR_GREATER
                    public static {{name}} Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider) =>
                        {{parsed}}{{parsedName}}(global::System.Guid.Parse(utf8Text, provider));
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
                            return {{parsed}}{{parsedName}}(global::System.Guid.Parse(chars.Slice(0, written), provider));
                        }

                        throw new FormatException("The value is not a valid UTF-8 encoded Guid.");
                    }
                    #endif
                    """
                );
            }
            else
            {
                _ = source.AppendLines(
                    $"public static {name} Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider) =>\n    {parsed}{parsedName}({parse}(utf8Text, provider));"
                );
            }
        }
        if (Open($"M:TryParse(string,{Provider},out @self)"))
        {
            if (isString && validates)
            {
                _ = source.AppendLines(
                    $"public static bool TryParse(\n    [NotNullWhen(true)] string? s,\n    IFormatProvider? provider,\n    out {name} result\n) => TryCreate(s, out result, out _);"
                );
            }
            else if (isString)
            {
                _ = source.AppendLines(
                    $$"""
                    public static bool TryParse(
                        [NotNullWhen(true)] string? s,
                        IFormatProvider? provider,
                        out {{name}} result
                    )
                    {
                        result = s is null ? default : new {{name}}(s);
                        return s is not null;
                    }
                    """
                );
            }
            else
            {
                WriteTryParse(source, name, tryParse, "[NotNullWhen(true)] string? s", "s", accept);
            }
        }
        if (Open($"M:TryParse({CharsIn},{Provider},out @self)"))
        {
            if (isString && validates)
            {
                _ = source.AppendLines(
                    $"public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out {name} result) =>\n    TryCreate(s.ToString(), out result, out _);"
                );
            }
            else if (isString)
            {
                _ = source.AppendLines(
                    $$"""
                    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out {{name}} result)
                    {
                        result = new {{name}}(s.ToString());
                        return true;
                    }
                    """
                );
            }
            else
            {
                WriteTryParse(source, name, tryParse, "ReadOnlySpan<char> s", "s", accept);
            }
        }
        if (Open($"M:TryParse({BytesIn},{Provider},out @self)"))
        {
            if (isString)
            {
                _ = source.AppendLines(
                    $$"""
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
                );
            }
            else if (type == "global::System.Guid")
            {
                _ = source.AppendLines(
                    $$"""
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
                );
            }
            else
            {
                WriteTryParse(source, name, tryParse, "ReadOnlySpan<byte> utf8Text", "utf8Text", accept);
            }
        }

        // Integers compare directly (branchless-capable) unless the user supplied CompareTo, which the operators must honor.
        var direct = isInteger && !declared.Contains("M:CompareTo(@self)");
        var (lhs, rhs) = direct ? ("left._value", "right._value") : ("left.CompareTo(right)", "0");
        if (Open("M:op_Equality(@self,@self)"))
        {
            _ = source.AppendLines($"public static bool operator ==({name} left, {name} right) => left.Equals(right);");
        }
        if (Open("M:op_Inequality(@self,@self)"))
        {
            _ = source.AppendLines(
                $"public static bool operator !=({name} left, {name} right) => !left.Equals(right);"
            );
        }
        if (Open("M:op_LessThan(@self,@self)"))
        {
            _ = source.AppendLines($"public static bool operator <({name} left, {name} right) => {lhs} < {rhs};");
        }
        if (Open("M:op_LessThanOrEqual(@self,@self)"))
        {
            _ = source.AppendLines($"public static bool operator <=({name} left, {name} right) => {lhs} <= {rhs};");
        }
        if (Open("M:op_GreaterThan(@self,@self)"))
        {
            _ = source.AppendLines($"public static bool operator >({name} left, {name} right) => {lhs} > {rhs};");
        }
        if (Open("M:op_GreaterThanOrEqual(@self,@self)"))
        {
            _ = source.AppendLines($"public static bool operator >=({name} left, {name} right) => {lhs} >= {rhs};");
        }
        if (Open($"{Key("op_Explicit", type)}:@self"))
        {
            _ = source.AppendLines($"public static explicit operator {name}({type} value) => new {name}(value);");
        }
        if (Open($"M:op_Explicit(@self):{type}"))
        {
            _ = source.AppendLines($"public static explicit operator {type}({name} id) => id._value;");
        }
    }

    // A property per valid [IdInstance]; it skips the hooks, so it uses the unchecked constructor where there is one.
    private static void AddInstances(IdDeclaration declaration, Func<string, string, bool> add)
    {
        var name = declaration.Name;
        foreach (var instance in declaration.Instances.AsImmutableArray())
        {
            if (instance.IsValid)
            {
                _ = add(
                    string.Empty,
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

    private static void WriteTryParse(
        CSharpCodeBuilder source,
        string name,
        string callee,
        string input,
        string argument,
        (string Before, string Name, string After) accept
    ) =>
        source.AppendLines(
            $$"""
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
            """
        );
}
