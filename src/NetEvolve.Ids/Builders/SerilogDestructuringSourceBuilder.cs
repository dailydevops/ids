namespace NetEvolve.Ids.Builders;

using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;

/// <summary>
/// Renders the one <c>Destructure{Assembly}Ids</c> extension method per compilation that registers one Serilog
/// destructuring policy that projects every ID to its raw value, so a value that is no ID costs one table lookup.
/// </summary>
internal static class SerilogDestructuringSourceBuilder
{
    internal const string HintName = "IdSerilogDestructuringRegistration.g.cs";

    internal static void Register(
        IncrementalGeneratorInitializationContext context,
        IncrementalValuesProvider<ResolvedDeclaration> resolvedModels
    )
    {
        var types = resolvedModels
            .Where(static resolved => resolved.IsValid && resolved.Integrations.HasFlag(Integrations.Serilog))
            .Select(
                static (resolved, _) =>
                    (
                        GeneratedSource.GetTypeName(resolved.Declaration),
                        GeneratedSource.WritesNullWhenDefault(resolved.Declaration)
                    )
            )
            .Collect();

        var assemblyName = context.CompilationProvider.Select(
            static (compilation, _) => EfCoreConventionSourceBuilder.ToIdentifier(compilation.AssemblyName)
        );

        var registrations = types.Combine(assemblyName).WithTrackingName(TrackingNames.SerilogDestructuring);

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

    internal static string BuildRegistration(
        ImmutableArray<(string Name, bool NullWhenDefault)> types,
        string assemblyIdentifier
    )
    {
        var source = new StringBuilder(GeneratedSource.Header);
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
                        internal static global::Serilog.LoggerConfiguration Destructure
                """
            )
            .Append(assemblyIdentifier)
            .Append(
                """
                Ids(this global::Serilog.Configuration.LoggerDestructuringConfiguration configuration)
                        {
                            if (configuration is null)
                            {
                                throw new global::System.ArgumentNullException(nameof(configuration));
                            }

                            return configuration.With(new IdDestructuringPolicy());
                        }

                        // One policy for all IDs: a value is looked up by its type,, and projected to its raw value.
                        private sealed class IdDestructuringPolicy : global::Serilog.Core.IDestructuringPolicy
                        {
                            // Serilog marks result with NotNullWhen(true); the attribute does not exist on every target framework.
                #pragma warning disable CS8767
                            public bool TryDestructure(
                                object value,
                                global::Serilog.Core.ILogEventPropertyValueFactory propertyValueFactory,
                                out global::Serilog.Events.LogEventPropertyValue? result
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
            "global::System.Func<object, object?>",
            types
                .OrderBy(static t => t.Name, StringComparer.Ordinal)
                .Select(static t =>
                    (
                        t.Name,
                        t.NullWhenDefault
                            ? "static id => ((" + t.Name + ")id).IsEmpty ? null : ((" + t.Name + ")id).Value"
                            : "static id => ((" + t.Name + ")id).Value"
                    )
                )
        );

        return source.Append("    }\n}\n").ToString();
    }
}
