namespace NetEvolve.Ids.Builders;

using NetEvolve.CodeBuilder;
using NetEvolve.Ids.Declarations;

/// <summary>Renders the nested <c>TypeConverter</c> of an ID from its model.</summary>
internal static class TypeConverterSourceBuilder
{
    private static readonly GeneratedSource.Using[] _usings =
    [
        "System.ComponentModel=TypeConverterAttribute,ITypeDescriptorContext",
        "System.Globalization=CultureInfo",
    ];

    internal static (GeneratedSource.Using[] Usings, Action<CSharpCodeBuilder> Write) Build(
        IdDeclaration declaration
    ) => (_usings, source => Write(source, declaration));

    private static void Write(CSharpCodeBuilder source, IdDeclaration declaration)
    {
        var name = declaration.Name;
        var type = declaration.BackingType;
        var accessibility = GeneratedSource.GetAccessibility(declaration.Accessibility);
        // A converter attribute the user applied wins; a second one would be CS0579.
        var attribute = declaration.HasTypeConverterAttribute
            ? string.Empty
            : $"[TypeConverterAttribute(typeof({name}.TypeConverter))]\n";
        _ = source.AppendLines(
            $$"""
            {{attribute}}{{accessibility}}readonly partial struct {{name}}
            {
            """
        );

        var create = declaration.HasValidate ? "__FromRaw" : $"new {name}";
        var validated = declaration.HasValidate
            ? $"\n\n            {GeneratedSource.ValidatedCreation(declaration, name, "global::System.FormatException", "            ")}"
            : string.Empty;
        // A string needs no parsing, and a second string pattern would be unreachable (CS8510).
        var conversions =
            type == "string"
                ? $"string text => {create}(text),"
                : $"string text => {create}({type}.Parse(text, culture ?? CultureInfo.CurrentCulture)),\n                {type} raw => {create}(raw),";

        // A nested type of the same name declared by the user wins; the attribute above then refers to it.
        if (!declaration.DeclaredMembers.AsImmutableArray().Contains("N:TypeConverter"))
        {
            _ = source.AppendLines(
                $$"""
                    /// <summary>Converts <see cref="{{name}}"/> from and to <see cref="string"/> and its raw value.</summary>
                    {{GeneratedSource.Marks}}{{accessibility}}sealed class TypeConverter : global::System.ComponentModel.TypeConverter
                    {
                        public override bool CanConvertFrom(ITypeDescriptorContext? context, global::System.Type sourceType) =>
                            sourceType == typeof(string) || sourceType == typeof({{type}}) || base.CanConvertFrom(context, sourceType);

                        public override bool CanConvertTo(ITypeDescriptorContext? context, global::System.Type? destinationType) =>
                            destinationType == typeof(string) || destinationType == typeof({{type}}) || base.CanConvertTo(context, destinationType);

                        public override object? ConvertFrom(
                            ITypeDescriptorContext? context,
                            CultureInfo? culture,
                            object value
                        ) =>
                            value switch
                            {
                                {{conversions}}
                                _ => base.ConvertFrom(context, culture, value),
                            };

                        public override object? ConvertTo(
                            ITypeDescriptorContext? context,
                            CultureInfo? culture,
                            object? value,
                            global::System.Type destinationType
                        )
                        {
                            if (value is {{name}} id)
                            {
                                if (destinationType == typeof(string))
                                {
                                    return id.ToString(null, culture ?? CultureInfo.CurrentCulture);
                                }

                                if (destinationType == typeof({{type}}))
                                {
                                    return id.Value;
                                }
                            }

                            return base.ConvertTo(context, culture, value, destinationType);
                        }{{validated}}
                    }
                """
            );
        }

        _ = source.AppendLines("}");
    }
}
