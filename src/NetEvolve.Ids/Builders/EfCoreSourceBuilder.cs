namespace NetEvolve.Ids.Builders;

using NetEvolve.CodeBuilder;
using NetEvolve.Ids.Declarations;

/// <summary>Renders the nested Entity Framework Core <c>ValueConverter</c> of an ID from its model.</summary>
internal static class EfCoreSourceBuilder
{
    private static readonly GeneratedSource.Using[] _usings =
    [
        "Microsoft.EntityFrameworkCore.Storage.ValueConversion=ValueConverter",
    ];

    internal static (GeneratedSource.Using[] Usings, Action<CSharpCodeBuilder> Write) Build(
        IdDeclaration declaration
    ) => (_usings, source => Write(source, declaration));

    private static void Write(CSharpCodeBuilder source, IdDeclaration declaration)
    {
        var name = GeneratedSource.GetReference(declaration);
        var type = declaration.BackingType;
        var accessibility = GeneratedSource.GetAccessibility(declaration.Accessibility);
        var header = GeneratedSource.GetTypeHeader(declaration);
        // With a hook, stored values are read as they are: the cast would run the hook.
        var read = declaration.HasHook ? "FromProvider(value)" : $"({name})value";
        var fromProvider = declaration.HasHook
            ? $"\n\n        {UncheckedConstruction.Accessor(declaration, name, "        ")}private static {name} FromProvider({type} value) => {UncheckedConstruction.Create(declaration, name, "value")};"
            : string.Empty;

        if (declaration.BackingIsUlid)
        {
            WriteUlid(source, declaration, name, accessibility, header);
            return;
        }

        _ = source.AppendLines(
            $$"""
            {{header}}
            {
                /// <summary>Maps <see cref="{{name}}"/> to its raw value with plain casts, so queries translate like the raw value.</summary>
                {{GeneratedSource.Marks}}{{accessibility}}sealed class EfCoreValueConverter
                    : ValueConverter<{{name}}, {{type}}>
                {
                    public EfCoreValueConverter()
                        : base(id => ({{type}})id, value => {{read}}) { }

                    // EF Core caches type mappings and comparers by converter equality, so one instance per type shares them across properties.
                    public override bool Equals(object? obj) => obj is EfCoreValueConverter;

                    public override int GetHashCode() => typeof(EfCoreValueConverter).GetHashCode();{{fromProvider}}
                }
            }
            """
        );
    }

    // Ulid has no provider mapping. Its bytes are big-endian and start with the timestamp, so binary ordering is chronological.
    // The span overload of Ulid.New cannot appear in an expression tree, hence the static helper.
    private static void WriteUlid(
        CSharpCodeBuilder source,
        IdDeclaration declaration,
        string name,
        string accessibility,
        string header
    )
    {
        var accessor = UncheckedConstruction.Accessor(declaration, name, "        ");
        var create = UncheckedConstruction.Create(declaration, name, "global::ByteAether.Ulid.Ulid.New(value)");
        _ = source.AppendLines(
            $$"""
            {{header}}
            {
                /// <summary>Maps <see cref="{{name}}"/> to the 16 bytes of its ULID, which sort chronologically in the database.</summary>
                {{GeneratedSource.Marks}}{{accessibility}}sealed class EfCoreValueConverter
                    : ValueConverter<{{name}}, byte[]>
                {
                    public EfCoreValueConverter()
                        : base(id => ((global::ByteAether.Ulid.Ulid)id).ToByteArray(), value => FromBytes(value)) { }

                    // EF Core caches type mappings and comparers by converter equality, so one instance per type shares them across properties.
                    public override bool Equals(object? obj) => obj is EfCoreValueConverter;

                    public override int GetHashCode() => typeof(EfCoreValueConverter).GetHashCode();

                    {{accessor}}private static {{name}} FromBytes(byte[] value) => {{create}};
                }
            }
            """
        );
    }
}
