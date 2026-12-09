namespace NetEvolve.Ids.Builders;

using NetEvolve.Ids.Declarations;

/// <summary>Renders the nested Entity Framework Core <c>ValueConverter</c> of an ID from its model.</summary>
internal static class EfCoreSourceBuilder
{
    private static readonly string[] _usings = ["Microsoft.EntityFrameworkCore.Storage.ValueConversion=ValueConverter"];

    internal static string Build(IdDeclaration declaration) =>
        GeneratedSource.Wrap(declaration, _usings, BuildStruct(declaration));

    private static string BuildStruct(IdDeclaration declaration)
    {
        var name = GeneratedSource.GetReference(declaration);
        var type = declaration.BackingType;
        var accessibility = GeneratedSource.GetAccessibility(declaration.Accessibility);
        var header = GeneratedSource.GetTypeHeader(declaration);
        var members = declaration.BackingIsUlid
            ? BuildUlid(name, accessibility, header)
            : $$"""
                {{header}}
                {
                    /// <summary>Maps <see cref="{{name}}"/> to its raw value with plain casts, so queries translate like the raw value.</summary>
                    {{accessibility}}sealed class EfCoreValueConverter
                        : ValueConverter<{{name}}, {{type}}>
                    {
                        public EfCoreValueConverter()
                            : base(id => ({{type}})id, value => ({{name}})value) { }

                        // EF Core caches type mappings and comparers by converter equality, so one instance per type shares them across properties.
                        public override bool Equals(object? obj) => obj is EfCoreValueConverter;

                        public override int GetHashCode() => typeof(EfCoreValueConverter).GetHashCode();
                    }
                }
                """;

        return members;
    }

    // Ulid has no provider mapping. Its bytes are big-endian and start with the timestamp, so binary ordering is chronological.
    // The span overload of Ulid.New cannot appear in an expression tree, hence the static helper.
    private static string BuildUlid(string name, string accessibility, string header) => $$"""
        {{header}}
        {
            /// <summary>Maps <see cref="{{name}}"/> to the 16 bytes of its ULID, which sort chronologically in the database.</summary>
            {{accessibility}}sealed class EfCoreValueConverter
                : ValueConverter<{{name}}, byte[]>
            {
                public EfCoreValueConverter()
                    : base(id => ((global::ByteAether.Ulid.Ulid)id).ToByteArray(), value => FromBytes(value)) { }

                // EF Core caches type mappings and comparers by converter equality, so one instance per type shares them across properties.
                public override bool Equals(object? obj) => obj is EfCoreValueConverter;

                public override int GetHashCode() => typeof(EfCoreValueConverter).GetHashCode();

                private static {{name}} FromBytes(byte[] value) => new {{name}}(global::ByteAether.Ulid.Ulid.New(value));
            }
        }
        """;
}
