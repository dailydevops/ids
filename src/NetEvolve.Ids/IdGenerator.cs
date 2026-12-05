namespace NetEvolve.Ids;

using Microsoft.CodeAnalysis;

/// <summary>
/// Entry point of the source generator for strongly typed IDs.
/// </summary>
[Generator(LanguageNames.CSharp)]
internal sealed class IdGenerator : IIncrementalGenerator
{
    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context) =>
        context.RegisterPostInitializationOutput(static output =>
            output.AddSource(MarkerAttributes.HintName, MarkerAttributes.Source)
        );
}
