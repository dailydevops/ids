namespace NetEvolve.Ids.Builders;

using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Declarations;
using NetEvolve.Ids.Generator;
using NetEvolve.Ids.Integration;

/// <summary>
/// Renders the one <c>Destructure{Assembly}Ids</c> extension method per compilation that registers one Serilog
/// destructuring policy that projects every ID to its raw value, so a value that is no ID costs one table lookup.
/// </summary>
internal static class SerilogDestructuringSourceBuilder
{
    internal const string HintName = "IdSerilogDestructuringRegistration.g.cs";

    private static readonly string _header = GeneratedSource.CreateFixedHeader(
        "Serilog",
        "Serilog.Configuration",
        "Serilog.Core",
        "Serilog.Events",
        "System",
        "System.Collections.Generic"
    );

    internal static void Register(
        IncrementalGeneratorInitializationContext context,
        IncrementalValuesProvider<ResolvedDeclaration> resolvedModels
    )
    {
        var typeNames = resolvedModels
            .Where(static resolved => resolved.IsValid && resolved.Integrations.HasFlag(Integrations.Serilog))
            .Select(static (resolved, _) => GeneratedSource.GetTypeName(resolved.Declaration))
            .Collect();

        var assemblyName = context.CompilationProvider.Select(
            static (compilation, _) => EfCoreConventionSourceBuilder.ToIdentifier(compilation.AssemblyName)
        );

        var registrations = typeNames.Combine(assemblyName).WithTrackingName(TrackingNames.SerilogDestructuring);

        context.RegisterSourceOutput(registrations, static (output, pair) =>
        {
            var (names, identifier) = pair;
            // An empty identifier yields DestructureIds. Only IDs with Serilog resolved are in names.
            if (names.IsDefaultOrEmpty)
            {
                return;
            }

            output.AddSource(HintName, BuildRegistration(names, identifier));
        });
    }

    internal static string BuildRegistration(ImmutableArray<string> typeNames, string assemblyIdentifier)
    {
        var source = new StringBuilder(_header);
        _ = source
            .Append(
                """
                namespace NetEvolve.Ids
                {
                    /// <summary>Registers the destructuring of all IDs of this assembly with Serilog.</summary>
                    internal static class IdSerilogDestructuringRegistration
                    {
                        /// <summary>
                        /// Destructures every ID as its raw value, so <c>{@Order}</c> logs an ID like the raw value it wraps.
                        /// An ID in a message template without <c>@</c> is not affected: Serilog writes it as its text.
                        /// </summary>
                        internal static LoggerConfiguration Destructure
                """
            )
            .Append(assemblyIdentifier)
            .Append(
                """
                Ids(this LoggerDestructuringConfiguration configuration)
                        {
                            if (configuration is null)
                            {
                                throw new ArgumentNullException(nameof(configuration));
                            }

                            return configuration.With(new IdDestructuringPolicy());
                        }

                        // One policy for all IDs: a value is looked up by its type,, and projected to its raw value.
                        private sealed class IdDestructuringPolicy : IDestructuringPolicy
                        {
                            // Serilog marks result with NotNullWhen(true); the attribute does not exist on every target framework.
                #pragma warning disable CS8767
                            public bool TryDestructure(
                                object value,
                                ILogEventPropertyValueFactory propertyValueFactory,
                                out LogEventPropertyValue? result
                            )
                            {
                                if (_projections.TryGetValue(value.GetType(), out var projection))
                                {
                                    result = propertyValueFactory.CreatePropertyValue(projection(value), destructureObjects: true);
                                    return true;
                                }

                                result = null;
                                return false;
                            }
                #pragma warning restore CS8767
                        }
                """
            );

        GeneratedSource.AppendTypeTable(
            source,
            "_projections",
            "Func<object, object?>",
            typeNames
                .OrderBy(static n => n, StringComparer.Ordinal)
                .Select(static n => (n, $"static id => (({n})id).Value"))
        );

        return source.Append("    }\n}\n").ToGeneratedString();
    }
}
