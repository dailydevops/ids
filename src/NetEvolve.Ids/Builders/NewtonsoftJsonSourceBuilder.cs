namespace NetEvolve.Ids.Builders;

using NetEvolve.CodeBuilder;
using NetEvolve.Ids.Declarations;
using NetEvolve.Ids.Integration;

/// <summary>Renders the nested Newtonsoft.Json converter of an ID from its model.</summary>
internal static class NewtonsoftJsonSourceBuilder
{
    private static readonly GeneratedSource.Using[] _usings =
    [
        "System.Globalization=CultureInfo",
        "Newtonsoft.Json=JsonConverter",
    ];

    // With System.Text.Json in the same file the types of the library are written fully qualified: both declare JsonConverter.
    private static readonly GeneratedSource.Using[] _qualifiedUsings = ["System.Globalization=CultureInfo"];

    /// <summary>The section of the converter in the file of the ID.</summary>
    /// <param name="declaration">The ID.</param>
    /// <param name="qualified">Writes the types of Newtonsoft.Json fully qualified instead of importing its namespace.</param>
    internal static (GeneratedSource.Using[] Usings, Action<CSharpCodeBuilder> Write) Build(
        IdDeclaration declaration,
        bool qualified = false
    ) =>
        (qualified ? _qualifiedUsings : _usings, source =>
            Write(source, declaration, qualified ? "global::Newtonsoft.Json." : string.Empty)
        );

    // json: the namespace of the types of the library, empty where the file imports it.
    private static void Write(CSharpCodeBuilder source, IdDeclaration declaration, string json)
    {
        var name = declaration.Name;
        var label = name.TrimStart('@'); // message text only: no keyword escape
        var type = declaration.BackingType;
        var accessibility = GeneratedSource.GetAccessibility(declaration.Accessibility);
        // A Ulid has no writer overload and is no JSON primitive; it is written as its text, like the other integrations do.
        var write = declaration.BackingIsUlid ? "id.Value.ToString()" : "id.Value";
        var read = declaration.BackingIsUlid
            ? $"{type}.Parse(serializer.Deserialize<string>(reader)!, CultureInfo.InvariantCulture)"
            : $"serializer.Deserialize<{type}>(reader)!";
        var create = declaration.HasValidate ? "__FromRaw" : $"new {name}";
        var validated = declaration.HasValidate
            ? $"\n\n            {GeneratedSource.ValidatedCreation(declaration, name, $"{json}JsonSerializationException", "            ")}"
            : string.Empty;
        // A converter attribute the user applied wins; a second one would be CS0579.
        var attribute = declaration.HasNewtonsoftJsonConverterAttribute
            ? string.Empty
            : $"[{json}JsonConverter(typeof({name}.NewtonsoftJsonConverter))]\n";
        _ = source.AppendLines(
            $$"""
            {{attribute}}{{accessibility}}readonly partial struct {{name}}
            {
            """
        );

        // A nested type of the same name declared by the user wins; the attribute above then refers to it.
        if (!declaration.DeclaredMembers.AsImmutableArray().Contains("N:NewtonsoftJsonConverter"))
        {
            _ = source.AppendLines(
                $$"""
                    /// <summary>
                    /// Reads and writes <see cref="{{name}}"/> as its raw value for Newtonsoft.Json. The API of the library is based on
                    /// <see cref="object"/>, so the ID is boxed on this path.
                    /// </summary>
                    {{GeneratedSource.Marks}}{{accessibility}}sealed class NewtonsoftJsonConverter : {{json}}JsonConverter
                    {
                        public override bool CanConvert(global::System.Type objectType) =>
                            objectType == typeof({{name}}) || objectType == typeof({{name}}?);

                        public override void WriteJson({{json}}JsonWriter writer, object? value, {{json}}JsonSerializer serializer)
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
                            {{json}}JsonReader reader,
                            global::System.Type objectType,
                            object? existingValue,
                            {{json}}JsonSerializer serializer
                        )
                        {
                            if (reader.TokenType == {{json}}JsonToken.Null)
                            {
                                return objectType == typeof({{name}})
                                    ? throw new {{json}}JsonSerializationException("A JSON null cannot be converted to a non-nullable {{label}}.")
                                    : null;
                            }

                            return {{create}}({{read}});
                        }{{validated}}
                    }
                """
            );
        }

        _ = source.AppendLines("}");
    }
}
