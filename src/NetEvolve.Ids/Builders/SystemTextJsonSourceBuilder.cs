namespace NetEvolve.Ids.Builders;

/// <summary>Renders the nested System.Text.Json converter of an ID from its model.</summary>
internal static class SystemTextJsonSourceBuilder
{
    internal static string Build(IdDeclaration declaration) =>
        GeneratedSource.Wrap(declaration, BuildStruct(declaration));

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

    private static string BuildStruct(IdDeclaration declaration)
    {
        var name = GeneratedSource.GetReference(declaration);
        var label = declaration.Name.TrimStart('@'); // message text only: no keyword escape
        var type = declaration.BackingType;
        var accessibility = GeneratedSource.GetAccessibility(declaration.Accessibility);
        const string json = "global::System.Text.Json";
        var writeValue = GeneratedSource.GetWriteValue(declaration, "value");
        // A property name takes a non-nullable string; the default instance still fails there, as a null string does.
        var propertyName = GeneratedSource.GetWriteValue(declaration, "value", "null!");
        // The raw type's converter does the work, so output, options (for example number handling) and dictionary
        // key format match the raw value by construction. The ID's value is passed on without boxing or conversion.
        var rawType = $"{json}.Serialization.JsonConverter<{type}{(type == "string" ? "?" : "")}>";
        // Without a built-in converter the lookup is cached per converter instance as one immutable (options, converter)
        // pair, so a converter the user registered in the options is still the one used, and one instance serves several
        // options. The pair is replaced with a single reference write, so racing threads never see a torn pair.
        var rawMember = BuiltInConverters.TryGetValue(type, out var builtIn)
            ? $"private static {rawType} Raw({json}.JsonSerializerOptions options) =>\n"
                + $"            {json}.Serialization.Metadata.JsonMetadataServices.{builtIn};"
            : $"private global::System.Tuple<{json}.JsonSerializerOptions, {rawType}>? _raw;\n\n"
                + $"        private {rawType} Raw({json}.JsonSerializerOptions options)\n"
                + "        {\n"
                + "            var raw = _raw;\n"
                + "            if (raw is null || !ReferenceEquals(raw.Item1, options))\n"
                + "            {\n"
                + $"                raw = global::System.Tuple.Create(options, ({rawType})options.GetConverter(typeof({type})));\n"
                + "                _raw = raw;\n"
                + "            }\n\n"
                + "            return raw.Item2;\n"
                + "        }";
        // A converter attribute the user applied wins; a second one would be CS0579.
        var attribute =
            declaration.HasJsonConverterAttribute || declaration.IsForeign
                ? string.Empty
                : $"[{json}.Serialization.JsonConverter(typeof({name}.SystemTextJsonConverter))]\n";
        // The UTF-8 bytes are parsed in place, which allocates nothing. A value that is escaped or split over several
        // segments has no contiguous raw text, so it is unescaped through GetString as before.
        // The converter of the framework reads a number from a string only on the serializer's own path, which a call to
        // its Read bypasses. Without this branch a string such as "7" fails for an ID while the raw value reads it, under
        // JsonNumberHandling.AllowReadingFromString, which is how FastEndpoints binds a query collection. Anything the
        // branch does not take, for example malformed text, falls through to the raw converter and fails like the raw value.
        var styles = type.StartsWith("u", StringComparison.Ordinal) || type == "byte" ? "None" : "AllowLeadingSign";
        const string pad = "                ";
        var numberInString = IdSourceBuilder.IntegerTypes.Contains(type)
            ? $": reader.TokenType == {json}.JsonTokenType.String\n"
                + $"{pad}    && (options.NumberHandling & {json}.Serialization.JsonNumberHandling.AllowReadingFromString) != 0\n"
                + $"{pad}    && (!reader.HasValueSequence && !reader.ValueIsEscaped\n"
                + $"{pad}        ? {type}.TryParse(reader.ValueSpan, global::System.Globalization.NumberStyles.{styles}, global::System.Globalization.CultureInfo.InvariantCulture, out var number)\n"
                + $"{pad}        : {type}.TryParse(reader.GetString(), global::System.Globalization.NumberStyles.{styles}, global::System.Globalization.CultureInfo.InvariantCulture, out number))\n"
                + $"{pad}    ? new {name}(number)\n{pad}"
            : string.Empty;
        var header = $$"""
            {{attribute}}{{GeneratedSource.GetTypeHeader(declaration)}}
            {
            """;

        // A nested type of the same name declared by the user wins; the attribute above then refers to it.
        var converter = declaration.DeclaredMembers.AsImmutableArray().Contains("N:SystemTextJsonConverter")
            ? string.Empty
            : $$"""
                    /// <summary>Reads and writes <see cref="{{name}}"/> as its raw value, exactly like the backing type.</summary>
                    {{accessibility}}sealed class SystemTextJsonConverter : {{json}}.Serialization.JsonConverter<{{name}}>
                    {
                        public override {{name}} Read(
                            ref {{json}}.Utf8JsonReader reader,
                            global::System.Type typeToConvert,
                            {{json}}.JsonSerializerOptions options
                        ) =>
                            reader.TokenType == {{json}}.JsonTokenType.Null
                                ? throw new {{json}}.JsonException("A JSON null cannot be converted to a non-nullable {{label}}.")
                                {{numberInString}}: new {{name}}(Raw(options).Read(ref reader, typeof({{type}}), options)!);

                        public override void Write(
                            {{json}}.Utf8JsonWriter writer,
                            {{name}} value,
                            {{json}}.JsonSerializerOptions options
                        ) => Raw(options).Write(writer, {{writeValue}}, options);

                        public override {{name}} ReadAsPropertyName(
                            ref {{json}}.Utf8JsonReader reader,
                            global::System.Type typeToConvert,
                            {{json}}.JsonSerializerOptions options
                        ) => new {{name}}(Raw(options).ReadAsPropertyName(ref reader, typeof({{type}}), options)!);

                        public override void WriteAsPropertyName(
                            {{json}}.Utf8JsonWriter writer,
                            {{name}} value,
                            {{json}}.JsonSerializerOptions options
                        ) => Raw(options).WriteAsPropertyName(writer, {{propertyName}}, options);

                        {{rawMember}}
                    }
                """;

        var members = converter.Length == 0 ? header + "\n}" : header + "\n" + converter + "\n}";

        return members;
    }
}
