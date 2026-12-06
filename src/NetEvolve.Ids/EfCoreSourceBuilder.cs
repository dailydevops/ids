namespace NetEvolve.Ids;

using System.Text;

/// <summary>Renders the nested Entity Framework Core <c>ValueConverter</c> of an ID from its model.</summary>
internal static class EfCoreSourceBuilder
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

        return builder.Append(declaration.Name).Append(".EfCore.g.cs").ToString();
    }

    internal static string Build(IdDeclaration declaration) =>
        GeneratedSource.Wrap(declaration, BuildStruct(declaration));

    private static string BuildStruct(IdDeclaration declaration)
    {
        var name = declaration.Name;
        var type = declaration.BackingType;
        var accessibility = GeneratedSource.GetAccessibility(declaration.Accessibility);
        var members = declaration.BackingIsUlid
            ? BuildUlid(name, accessibility)
            : $$"""
                {{accessibility}}readonly partial struct {{name}}
                {
                    /// <summary>Maps <see cref="{{name}}"/> to its raw value with plain casts, so queries translate like the raw value.</summary>
                    {{accessibility}}sealed class EfCoreValueConverter
                        : global::Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<{{name}}, {{type}}>
                    {
                        public EfCoreValueConverter()
                            : base(id => ({{type}})id, value => ({{name}})value) { }
                    }
                }
                """;

        return members;
    }

    // Ulid has no provider mapping. Its bytes are big-endian and start with the timestamp, so binary ordering is chronological.
    // The span overload of Ulid.New cannot appear in an expression tree, hence the static helper.
    private static string BuildUlid(string name, string accessibility) => $$"""
        {{accessibility}}readonly partial struct {{name}}
        {
            /// <summary>Maps <see cref="{{name}}"/> to the 16 bytes of its ULID, which sort chronologically in the database.</summary>
            {{accessibility}}sealed class EfCoreValueConverter
                : global::Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<{{name}}, byte[]>
            {
                public EfCoreValueConverter()
                    : base(id => ((global::ByteAether.Ulid.Ulid)id).ToByteArray(), value => FromBytes(value)) { }

                private static {{name}} FromBytes(byte[] value) => new {{name}}(global::ByteAether.Ulid.Ulid.New(value));
            }
        }
        """;
}
