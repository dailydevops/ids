namespace NetEvolve.Ids.Builders;

/// <summary>Renders the nested Newtonsoft.Json converter of an ID from its model.</summary>
internal static class NewtonsoftJsonSourceBuilder
{
    internal static string Build(IdDeclaration declaration) =>
        GeneratedSource.Wrap(declaration, BuildStruct(declaration));

    private static string BuildStruct(IdDeclaration declaration)
    {
        var name = declaration.Name;
        var type = declaration.BackingType;
        var accessibility = GeneratedSource.GetAccessibility(declaration.Accessibility);
        const string json = "global::Newtonsoft.Json";
        // A Ulid has no writer overload and is no JSON primitive; it is written as its text, like the other integrations do.
        var write = declaration.BackingIsUlid
            ? "id.Value.ToString()"
            : GeneratedSource.GetWriteValue(declaration, "id");
        var read = declaration.BackingIsUlid
            ? $"{type}.Parse(serializer.Deserialize<string>(reader)!, global::System.Globalization.CultureInfo.InvariantCulture)"
            : $"serializer.Deserialize<{type}>(reader)!";
        // A converter attribute the user applied wins; a second one would be CS0579.
        var attribute = declaration.HasNewtonsoftJsonConverterAttribute
            ? string.Empty
            : $"[{json}.JsonConverter(typeof({name}.NewtonsoftJsonConverter))]\n";
        var header = $$"""
            {{attribute}}{{accessibility}}readonly partial struct {{name}}
            {
            """;

        // A nested type of the same name declared by the user wins; the attribute above then refers to it.
        var converter = declaration.DeclaredMembers.AsImmutableArray().Contains("N:NewtonsoftJsonConverter")
            ? string.Empty
            : $$"""
                    /// <summary>
                    /// Reads and writes <see cref="{{name}}"/> as its raw value for Newtonsoft.Json. The API of the library is based on
                    /// <see cref="object"/>, so the ID is boxed on this path.
                    /// </summary>
                    {{accessibility}}sealed class NewtonsoftJsonConverter : {{json}}.JsonConverter
                    {
                        public override bool CanConvert(global::System.Type objectType) =>
                            objectType == typeof({{name}}) || objectType == typeof({{name}}?);

                        public override void WriteJson({{json}}.JsonWriter writer, object? value, {{json}}.JsonSerializer serializer)
                        {
                            if (value is {{name}} id)
                            {
                                writer.WriteValue({{write}});
                            }
                            else
                            {
                                writer.WriteNull();
                            }
                        }

                        public override object? ReadJson(
                            {{json}}.JsonReader reader,
                            global::System.Type objectType,
                            object? existingValue,
                            {{json}}.JsonSerializer serializer
                        )
                        {
                            if (reader.TokenType == {{json}}.JsonToken.Null)
                            {
                                return objectType == typeof({{name}})
                                    ? throw new {{json}}.JsonSerializationException("A JSON null cannot be converted to a non-nullable {{name}}.")
                                    : null;
                            }

                            return new {{name}}({{read}});
                        }
                    }
                """;

        var members = converter.Length == 0 ? header + "\n}" : header + "\n" + converter + "\n}";

        return members;
    }
}
