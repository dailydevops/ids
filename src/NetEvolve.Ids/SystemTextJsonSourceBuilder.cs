namespace NetEvolve.Ids;

using System.Text;

/// <summary>Renders the nested System.Text.Json converter of an ID from its model.</summary>
internal static class SystemTextJsonSourceBuilder
{
    internal static string GetHintName(IdDeclaration declaration)
    {
        var builder = new StringBuilder();
        if (declaration.Namespace is not null)
        {
            _ = builder.Append(declaration.Namespace).Append('.');
        }

        foreach (var containingType in declaration.ContainingTypes.AsImmutableArray())
        {
            _ = builder.Append(containingType.Name).Append('.');
        }

        return builder.Append(declaration.Name).Append(".SystemTextJson.g.cs").ToString();
    }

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
        var name = declaration.Name;
        var type = declaration.BackingType;
        var accessibility = GeneratedSource.GetAccessibility(declaration.Accessibility);
        const string json = "global::System.Text.Json";
        // The raw type's converter does the work, so output, options (for example number handling) and dictionary
        // key format match the raw value by construction. The ID's value is passed on without boxing or conversion.
        var rawConverter = BuiltInConverters.TryGetValue(type, out var builtIn)
            ? $"{json}.Serialization.Metadata.JsonMetadataServices.{builtIn}"
            : $"({json}.Serialization.JsonConverter<{type}>)options.GetConverter(typeof({type}))";
        // A converter attribute the user applied wins; a second one would be CS0579.
        var attribute = declaration.HasJsonConverterAttribute
            ? string.Empty
            : $"[{json}.Serialization.JsonConverter(typeof({name}.SystemTextJsonConverter))]\n";
        var header = $$"""
            {{attribute}}{{accessibility}}readonly partial struct {{name}}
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
                                ? throw new {{json}}.JsonException("A JSON null cannot be converted to a non-nullable {{name}}.")
                                : new {{name}}(Raw(options).Read(ref reader, typeof({{type}}), options)!);

                        public override void Write(
                            {{json}}.Utf8JsonWriter writer,
                            {{name}} value,
                            {{json}}.JsonSerializerOptions options
                        ) => Raw(options).Write(writer, value.Value, options);

                        public override {{name}} ReadAsPropertyName(
                            ref {{json}}.Utf8JsonReader reader,
                            global::System.Type typeToConvert,
                            {{json}}.JsonSerializerOptions options
                        ) => new {{name}}(Raw(options).ReadAsPropertyName(ref reader, typeof({{type}}), options)!);

                        public override void WriteAsPropertyName(
                            {{json}}.Utf8JsonWriter writer,
                            {{name}} value,
                            {{json}}.JsonSerializerOptions options
                        ) => Raw(options).WriteAsPropertyName(writer, value.Value, options);

                        private static {{json}}.Serialization.JsonConverter<{{type}}{{(
                    type == "string" ? "?" : ""
                )}}> Raw({{json}}.JsonSerializerOptions options) =>
                            {{rawConverter}};
                    }
                """;

        var members = converter.Length == 0 ? header + "\n}" : header + "\n" + converter + "\n}";

        return members;
    }
}
