namespace NetEvolve.Ids;

using System.Text;

/// <summary>Renders the nested <c>TypeConverter</c> of an ID from its model.</summary>
internal static class TypeConverterSourceBuilder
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

        return builder.Append(declaration.Name).Append(".TypeConverter.g.cs").ToString();
    }

    internal static string Build(IdDeclaration declaration) =>
        GeneratedSource.Wrap(declaration, BuildStruct(declaration));

    private static string BuildStruct(IdDeclaration declaration)
    {
        var name = declaration.Name;
        var type = declaration.BackingType;
        var accessibility = GeneratedSource.GetAccessibility(declaration.Accessibility);
        const string model = "global::System.ComponentModel";
        const string culture = "global::System.Globalization.CultureInfo";
        // A converter attribute the user applied wins; a second one would be CS0579.
        var attribute = declaration.HasTypeConverterAttribute
            ? string.Empty
            : $"[{model}.TypeConverterAttribute(typeof({name}.TypeConverter))]\n";
        var header = $$"""
            {{attribute}}{{accessibility}}readonly partial struct {{name}}
            {
            """;

        // A string needs no parsing, and a second string pattern would be unreachable (CS8510).
        var conversions =
            type == "string"
                ? $"string text => new {name}(text),"
                : $"string text => new {name}({type}.Parse(text, culture ?? {culture}.CurrentCulture)),\n                {type} raw => new {name}(raw),";

        // A nested type of the same name declared by the user wins; the attribute above then refers to it.
        var converter = declaration.DeclaredMembers.AsImmutableArray().Contains("N:TypeConverter")
            ? string.Empty
            : $$"""
                    /// <summary>Converts <see cref="{{name}}"/> from and to <see cref="string"/> and its raw value.</summary>
                    {{accessibility}}sealed class TypeConverter : {{model}}.TypeConverter
                    {
                        public override bool CanConvertFrom({{model}}.ITypeDescriptorContext? context, global::System.Type sourceType) =>
                            sourceType == typeof(string) || sourceType == typeof({{type}}) || base.CanConvertFrom(context, sourceType);

                        public override bool CanConvertTo({{model}}.ITypeDescriptorContext? context, global::System.Type? destinationType) =>
                            destinationType == typeof(string) || destinationType == typeof({{type}}) || base.CanConvertTo(context, destinationType);

                        public override object? ConvertFrom(
                            {{model}}.ITypeDescriptorContext? context,
                            {{culture}}? culture,
                            object value
                        ) =>
                            value switch
                            {
                                {{conversions}}
                                _ => base.ConvertFrom(context, culture, value),
                            };

                        public override object? ConvertTo(
                            {{model}}.ITypeDescriptorContext? context,
                            {{culture}}? culture,
                            object? value,
                            global::System.Type destinationType
                        )
                        {
                            if (value is {{name}} id)
                            {
                                if (destinationType == typeof(string))
                                {
                                    return id.ToString(null, culture ?? {{culture}}.CurrentCulture);
                                }

                                if (destinationType == typeof({{type}}))
                                {
                                    return id.Value;
                                }
                            }

                            return base.ConvertTo(context, culture, value, destinationType);
                        }
                    }
                """;

        var members = converter.Length == 0 ? header + "\n}" : header + "\n" + converter + "\n}";

        return members;
    }
}
