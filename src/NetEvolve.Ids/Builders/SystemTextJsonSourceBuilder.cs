namespace NetEvolve.Ids.Builders;

using NetEvolve.CodeBuilder;
using NetEvolve.Ids.Declarations;

/// <summary>Renders the nested System.Text.Json converter of an ID from its model.</summary>
internal static class SystemTextJsonSourceBuilder
{
    private static readonly GeneratedSource.Using[] _usings =
    [
        "System=Tuple",
        "System.Globalization=CultureInfo,NumberStyles",
        "System.Text.Json=JsonSerializerOptions,JsonException,Utf8Json,JsonTokenType",
        "System.Text.Json.Serialization=JsonConverter,JsonNumberHandling",
        "System.Text.Json.Serialization.Metadata=JsonMetadataServices",
    ];

    // With Newtonsoft.Json in the same file the types of the library are written fully qualified: both declare JsonConverter.
    private static readonly GeneratedSource.Using[] _qualifiedUsings =
    [
        "System=Tuple",
        "System.Globalization=CultureInfo,NumberStyles",
    ];

    /// <summary>The section of the converter in the file of the ID.</summary>
    /// <param name="declaration">The ID.</param>
    /// <param name="qualified">Writes the types of System.Text.Json fully qualified instead of importing its namespaces.</param>
    internal static (GeneratedSource.Using[] Usings, Action<CSharpCodeBuilder> Write) Build(
        IdDeclaration declaration,
        bool qualified = false
    ) => (qualified ? _qualifiedUsings : _usings, source => Write(source, declaration, qualified));

    // The built-in converters of the framework are reachable without reflection, which keeps the generated code free of
    // trim and AOT warnings. Ulid has none and falls back to the options lookup, which the framework annotates.
    private static readonly Dictionary<string, string> BuiltInConverters = new(StringComparer.Ordinal)
    {
        ["byte"] = "ByteConverter",
        ["sbyte"] = "SByteConverter",
        ["string"] = "StringConverter",
        ["short"] = "Int16Converter",
        ["ushort"] = "UInt16Converter",
        ["int"] = "Int32Converter",
        ["uint"] = "UInt32Converter",
        ["long"] = "Int64Converter",
        ["ulong"] = "UInt64Converter",
        ["global::System.Guid"] = "GuidConverter",
    };

    private static void Write(CSharpCodeBuilder source, IdDeclaration declaration, bool qualified)
    {
        var name = GeneratedSource.GetReference(declaration);
        var label = declaration.Name.TrimStart('@'); // message text only: no keyword escape
        var type = declaration.BackingType;
        var accessibility = GeneratedSource.GetAccessibility(declaration.Accessibility);
        // The namespaces of the types of the library, empty where the file imports them.
        var json = qualified ? "global::System.Text.Json." : string.Empty;
        var serialization = qualified ? "global::System.Text.Json.Serialization." : string.Empty;
        var metadata = qualified ? "global::System.Text.Json.Serialization.Metadata." : string.Empty;
        // The raw type's converter does the work, so output, options (for example number handling) and dictionary
        // key format match the raw value by construction. The ID's value is passed on without boxing or conversion.
        var rawType = $"{serialization}JsonConverter<{type}{(type == "string" ? "?" : "")}>";
        // Without a built-in converter the lookup is cached per converter instance as one immutable (options, converter)
        // pair, so a converter the user registered in the options is still the one used, and one instance serves several
        // options. The pair is replaced with a single reference write, so racing threads never see a torn pair.
        var rawMember = BuiltInConverters.TryGetValue(type, out var builtIn)
            ? $"""
                private static {rawType} Raw({json}JsonSerializerOptions options) =>
                            {metadata}JsonMetadataServices.{builtIn};
                """
            : $$"""
                private Tuple<{{json}}JsonSerializerOptions, {{rawType}}>? _raw;

                        private {{rawType}} Raw({{json}}JsonSerializerOptions options)
                        {
                            var raw = _raw;
                            if (raw is null || !ReferenceEquals(raw.Item1, options))
                            {
                                raw = Tuple.Create(options, ({{rawType}})options.GetConverter(typeof({{type}})));
                                _raw = raw;
                            }

                            return raw.Item2;
                        }
                """;
        var create = declaration.HasValidate ? "__FromRaw" : $"new {name}";
        var validated = declaration.HasValidate
            ? $"\n\n            {GeneratedSource.ValidatedCreation(declaration, name, $"{json}JsonException", "            ")}"
            : string.Empty;
        // A converter attribute the user applied wins; a second one would be CS0579.
        var attribute =
            declaration.HasJsonConverterAttribute || declaration.IsForeign
                ? string.Empty
                : $"[{serialization}JsonConverter(typeof({name}.SystemTextJsonConverter))]\n";
        // The UTF-8 bytes are parsed in place, which allocates nothing. A value that is escaped or split over several
        // segments has no contiguous raw text, so it is unescaped through GetString as before.
        // The converter of the framework reads a number from a string only on the serializer's own path, which a call to
        // its Read bypasses. Without this branch a string such as "7" fails for an ID while the raw value reads it, under
        // JsonNumberHandling.AllowReadingFromString, which is how FastEndpoints binds a query collection. Anything the
        // branch does not take, for example malformed text, falls through to the raw converter and fails like the raw value.
        var styles = type.StartsWith("u", StringComparison.Ordinal) || type == "byte" ? "None" : "AllowLeadingSign";
        const string pad = "                ";
        var numberInString = IdSourceBuilder.IntegerTypes.Contains(type)
            ? $"""
                : reader.TokenType == {json}JsonTokenType.String
                {pad}    && (options.NumberHandling & {serialization}JsonNumberHandling.AllowReadingFromString) != 0
                {pad}    && (!reader.HasValueSequence && !reader.ValueIsEscaped
                {pad}        ? {type}.TryParse(reader.ValueSpan, NumberStyles.{styles}, CultureInfo.InvariantCulture, out var number)
                {pad}        : {type}.TryParse(reader.GetString(), NumberStyles.{styles}, CultureInfo.InvariantCulture, out number))
                {pad}    ? {create}(number)
                {pad}
                """
            : string.Empty;
        // The framework converter of the backing type writes a number as a string only on the serializer's own path,
        // or, before .NET 11, never from its Write, so the option is honored here. Dictionary keys are not affected.
        // The value is formatted as UTF-8 into a stack buffer and allocates nothing, like the raw value; ToString would
        // allocate a string for every value outside the 0..299 that .NET caches. 20 bytes hold the longest integer
        // (ulong.MaxValue, long.MinValue).
        const string call = "Raw(options).Write(writer, value.Value, options)";
        var write = IdSourceBuilder.IntegerTypes.Contains(type)
            ? "\n        {\n"
                + $"            if ((options.NumberHandling & {serialization}JsonNumberHandling.WriteAsString) != 0)\n"
                + "            {\n"
                + "                global::System.Span<byte> buffer = stackalloc byte[20];\n"
                + "                _ = value.Value.TryFormat(buffer, out var written, default, CultureInfo.InvariantCulture);\n"
                + "                writer.WriteStringValue(buffer.Slice(0, written));\n"
                + "                return;\n"
                + "            }\n\n"
                + $"            {call};\n"
                + "        }"
            : $" => {call};";
        _ = source.AppendLines(
            $$"""
            {{attribute}}{{GeneratedSource.GetTypeHeader(declaration)}}
            {
            """
        );

        // A nested type of the same name declared by the user wins; the attribute above then refers to it.
        if (!declaration.DeclaredMembers.AsImmutableArray().Contains("N:SystemTextJsonConverter"))
        {
            _ = source.AppendLines(
                $$"""
                    /// <summary>Reads and writes <see cref="{{name}}"/> as its raw value, exactly like the backing type.</summary>
                    {{GeneratedSource.Marks}}{{accessibility}}sealed class SystemTextJsonConverter : {{serialization}}JsonConverter<{{name}}>
                    {
                        public override {{name}} Read(
                            ref {{json}}Utf8JsonReader reader,
                            global::System.Type typeToConvert,
                            {{json}}JsonSerializerOptions options
                        ) =>
                            reader.TokenType == {{json}}JsonTokenType.Null
                                ? throw new {{json}}JsonException("A JSON null cannot be converted to a non-nullable {{label}}.")
                                {{numberInString}}: {{create}}(Raw(options).Read(ref reader, typeof({{type}}), options)!);

                        public override void Write(
                            {{json}}Utf8JsonWriter writer,
                            {{name}} value,
                            {{json}}JsonSerializerOptions options
                        ){{write}}

                        public override {{name}} ReadAsPropertyName(
                            ref {{json}}Utf8JsonReader reader,
                            global::System.Type typeToConvert,
                            {{json}}JsonSerializerOptions options
                        ) => {{create}}(Raw(options).ReadAsPropertyName(ref reader, typeof({{type}}), options)!);

                        public override void WriteAsPropertyName(
                            {{json}}Utf8JsonWriter writer,
                            {{name}} value,
                            {{json}}JsonSerializerOptions options
                        ) => Raw(options).WriteAsPropertyName(writer, value.Value, options);

                        {{rawMember}}{{validated}}
                    }
                """
            );
        }

        _ = source.AppendLines("}");
    }
}
