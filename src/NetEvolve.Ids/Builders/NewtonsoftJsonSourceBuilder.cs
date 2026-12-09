namespace NetEvolve.Ids.Builders;

using NetEvolve.Ids.Declarations;
using NetEvolve.Ids.Integration;

/// <summary>Renders the nested Newtonsoft.Json converter of an ID from its model.</summary>
internal static class NewtonsoftJsonSourceBuilder
{
    private static readonly string[] _usings = ["System.Globalization=CultureInfo", "Newtonsoft.Json=JsonConverter"];

    internal static string Build(IdDeclaration declaration) =>
        GeneratedSource.Wrap(declaration, _usings, BuildStruct(declaration));

    private static string BuildStruct(IdDeclaration declaration)
    {
        var name = declaration.Name;
        var type = declaration.BackingType;
        var accessibility = GeneratedSource.GetAccessibility(declaration.Accessibility);
        // A Ulid has no writer overload and is no JSON primitive; it is written as its text, like the other integrations do.
        var write = declaration.BackingIsUlid ? "id.Value.ToString()" : "id.Value";
        var read = declaration.BackingIsUlid
            ? $"{type}.Parse(serializer.Deserialize<string>(reader)!, CultureInfo.InvariantCulture)"
            : $"serializer.Deserialize<{type}>(reader)!";
        // A converter attribute the user applied wins; a second one would be CS0579.
        var attribute = declaration.HasNewtonsoftJsonConverterAttribute
            ? string.Empty
            : $"[JsonConverter(typeof({name}.NewtonsoftJsonConverter))]\n";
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
                    {{accessibility}}sealed class NewtonsoftJsonConverter : JsonConverter
                    {
                        public override bool CanConvert(global::System.Type objectType) =>
                            objectType == typeof({{name}}) || objectType == typeof({{name}}?);

                        public override void WriteJson(JsonWriter writer, object? value, JsonSerializer serializer)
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
                            JsonReader reader,
                            global::System.Type objectType,
                            object? existingValue,
                            JsonSerializer serializer
                        )
                        {
                            if (reader.TokenType == JsonToken.Null)
                            {
                                return objectType == typeof({{name}})
                                    ? throw new JsonSerializationException("A JSON null cannot be converted to a non-nullable {{name}}.")
                                    : null;
                            }

                            return new {{name}}({{read}});
                        }
                    }
                """;

        var members = converter.Length == 0 ? $"{header}\n}}" : $"{header}\n{converter}\n}}";

        return members;
    }
}
