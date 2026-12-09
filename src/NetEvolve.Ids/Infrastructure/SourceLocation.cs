namespace NetEvolve.Ids.Infrastructure;

using Microsoft.CodeAnalysis.Text;

/// <summary>Value-equatable stand-in for <see cref="Microsoft.CodeAnalysis.Location"/>.</summary>
internal sealed record SourceLocation(string FilePath, TextSpan Span, LinePositionSpan LineSpan)
{
    /// <summary>Position-free placeholder.</summary>
    internal static SourceLocation None { get; } = new(string.Empty, default, default);
}
