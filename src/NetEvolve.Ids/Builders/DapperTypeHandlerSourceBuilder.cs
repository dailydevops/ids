namespace NetEvolve.Ids.Builders;

using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using NetEvolve.CodeBuilder;
using NetEvolve.Ids.Declarations;
using NetEvolve.Ids.Generator;
using NetEvolve.Ids.Integration;

/// <summary>
/// Renders the nested Dapper <c>SqlMapper.TypeHandler</c> of an ID from its model, and the one
/// <c>Add{Assembly}IdTypeHandlers</c> method per compilation that registers the handlers of all IDs.
/// </summary>
internal static class DapperTypeHandlerSourceBuilder
{
    internal const string HintName = "IdDapperTypeHandlerRegistration.g.cs";

    private const string Culture = "CultureInfo.InvariantCulture";

    // The conversion of the widened values a database returns (identity columns come back as long or decimal, for example).
    private static readonly Dictionary<string, (string DbType, string Convert)> IntegerTypes = new(
        StringComparer.Ordinal
    )
    {
        ["byte"] = ("Byte", "ToByte"),
        ["sbyte"] = ("SByte", "ToSByte"),
        ["short"] = ("Int16", "ToInt16"),
        ["ushort"] = ("UInt16", "ToUInt16"),
        ["int"] = ("Int32", "ToInt32"),
        ["uint"] = ("UInt32", "ToUInt32"),
        ["long"] = ("Int64", "ToInt64"),
        ["ulong"] = ("UInt64", "ToUInt64"),
    };

    private static readonly GeneratedSource.Using[] _usings =
    [
        "System=InvalidCastException,Convert.,DBNull",
        "System.Data=IDbDataParameter,DbType",
        "System.Globalization=CultureInfo",
        "Dapper",
    ];

    private static readonly string _registrationHeader = GeneratedSource.CreateFixedHeader(
        "System",
        "System.Data",
        "Dapper"
    );

    internal static (GeneratedSource.Using[] Usings, Action<CSharpCodeBuilder> Write) Build(
        IdDeclaration declaration
    ) => (_usings, source => Write(source, declaration));

    private static void Write(CSharpCodeBuilder source, IdDeclaration declaration)
    {
        var name = GeneratedSource.GetReference(declaration);
        var label = declaration.Name.TrimStart('@'); // message text only: no keyword escape
        var type = declaration.BackingType;
        var accessibility = GeneratedSource.GetAccessibility(declaration.Accessibility);
        var (dbType, assign, parse) = Describe(declaration, name, type);
        // With a hook, stored values are read as they are.
        string Create(string value) => UncheckedConstruction.Create(declaration, name, value);
        var fail =
            $"_ => throw new InvalidCastException($\"Cannot convert a value of type {{value?.GetType()}} to {label}.\"),";

        var cases = parse.Length == 0 ? string.Empty : $"{parse}\n                ";
        var body = type switch
        {
            _ when IntegerTypes.TryGetValue(type, out var integer) => Create(
                $"Convert.{integer.Convert}(value, {Culture})"
            ),
            // Convert.ToString turns DBNull into an empty string, which would become a valid ID.
            "string" =>
                $"value is DBNull ? throw new InvalidCastException(\"Cannot convert DBNull to {label}.\") : {Create($"Convert.ToString(value, {Culture})!")}",
            _ => $"value switch\n            {{\n                {cases}{fail}\n            }}",
        };

        _ = source.AppendLines(
            $$"""
            {{GeneratedSource.GetTypeHeader(declaration)}}
            {
                /// <summary>
                /// Reads and writes <see cref="{{name}}"/> as its raw value for Dapper. Dapper passes the value as <see cref="object"/>,
                /// so the raw value is boxed on this path.
                /// </summary>
                {{GeneratedSource.Marks}}{{accessibility}}sealed class DapperTypeHandler : SqlMapper.TypeHandler<{{name}}>
                {
                    public override void SetValue(IDbDataParameter parameter, {{name}} value)
                    {
                        parameter.DbType = DbType.{{dbType}};
                        parameter.Value = {{assign}};
                    }

                    {{UncheckedConstruction.Accessor(
                declaration,
                name,
                "        "
            )}}public override {{name}} Parse(object value) =>
                        {{body}};
                }
            }
            """
        );
    }

    private static (string DbType, string Assign, string Parse) Describe(
        IdDeclaration declaration,
        string name,
        string type
    )
    {
        string Create(string value) => UncheckedConstruction.Create(declaration, name, value);

        if (IntegerTypes.TryGetValue(type, out var integer))
        {
            return (integer.DbType, "value.Value", string.Empty);
        }

        return type switch
        {
            "string" => ("String", "(object?)value.Value ?? DBNull.Value", string.Empty),
            "global::System.Guid" => (
                "Guid",
                "value.Value",
                $"""
                {type} guid => {Create("guid")},
                                string text => {Create($"{type}.Parse(text)")},
                                byte[] bytes => {Create($"new {type}(bytes)")},
                """
            ),
            // The 16 bytes are big-endian and start with the timestamp, as in the Entity Framework Core converter.
            _ => (
                "Binary",
                "value.Value.ToByteArray()",
                $"""
                {type} ulid => {Create("ulid")},
                                byte[] bytes => {Create($"{type}.New(bytes)")},
                                string text => {Create($"{type}.Parse(text, {Culture})")},
                """
            ),
        };
    }

    internal static void Register(
        IncrementalGeneratorInitializationContext context,
        IncrementalValuesProvider<ResolvedDeclaration> resolvedModels,
        IncrementalValueProvider<string> assemblyName
    )
    {
        var typeNames = resolvedModels
            .Where(static resolved => resolved.IsValid && resolved.Integrations.HasFlag(Integrations.Dapper))
            .Select(static (resolved, _) => GeneratedSource.GetOwnerName(resolved.Declaration, Integrations.Dapper))
            .Collect();

        var registrations = typeNames.Combine(assemblyName).WithTrackingName(TrackingNames.DapperTypeHandlers);

        context.RegisterSourceOutput(registrations, static (output, pair) =>
        {
            var (names, identifier) = pair;
            // An empty identifier yields AddIdTypeHandlers. Only IDs with Dapper resolved are in names.
            if (names.IsDefaultOrEmpty)
            {
                return;
            }

            output.AddSource(HintName, BuildRegistration(names, identifier));
        });
    }

    internal static string BuildRegistration(ImmutableArray<string> typeNames, string assemblyIdentifier)
    {
        var source = GeneratedSource.NewBuilder(_registrationHeader);
        _ = source
            .Append(
                """
                namespace NetEvolve.Ids
                {
                    /// <summary>Registers the generated Dapper type handlers of all IDs of this assembly.</summary>
                    internal static class IdDapperTypeHandlerRegistration
                    {
                        /// <summary>Registers the type handler of every ID with Dapper. Call it once at startup; Dapper keeps the handlers process-wide.</summary>
                        internal static void Add
                """
            )
            .Append(assemblyIdentifier)
            .Append("IdTypeHandlers()\n        {\n");

        foreach (var typeName in typeNames.OrderBy(static n => n, StringComparer.Ordinal))
        {
            _ = source.Append("            Add(new ").Append(typeName).Append(".DapperTypeHandler());\n");
        }

        return source
            .Append(
                """
                        }

                        // The nullable handler is registered after the ID handler: Dapper registers the ID handler for
                        // Nullable<ID> too, and that one receives DBNull for a NULL column read on its own but cannot return null.
                        private static void Add<T>(SqlMapper.TypeHandler<T> handler)
                            where T : struct
                        {
                            SqlMapper.AddTypeHandler(handler);
                            SqlMapper.AddTypeHandler(new NullableHandler<T>(handler));
                        }

                        // Maps NULL to null for Nullable<TId> and delegates every other value to the handler of the ID.
                        private sealed class NullableHandler<T> : SqlMapper.TypeHandler<T?>
                            where T : struct
                        {
                            private readonly SqlMapper.TypeHandler<T> _inner;

                            public NullableHandler(SqlMapper.TypeHandler<T> inner) => _inner = inner;

                            public override void SetValue(IDbDataParameter parameter, T? value)
                            {
                                if (value is { } id)
                                {
                                    _inner.SetValue(parameter, id);
                                }
                                else
                                {
                                    parameter.Value = DBNull.Value;
                                }
                            }

                            public override T? Parse(object value) =>
                                value is null or DBNull ? null : _inner.Parse(value);
                        }
                    }
                }

                """
            )
            .ToGeneratedString();
    }
}
