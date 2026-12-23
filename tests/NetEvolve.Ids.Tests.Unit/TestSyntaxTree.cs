namespace NetEvolve.Ids.Tests.Unit;

using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

/// <summary>Parses the sources of the tests in a form the Roslyn version of the run understands.</summary>
internal static partial class TestSyntaxTree
{
    /// <summary>C# 12, or C# 11 where Roslyn 4.4 is the compiler. By value: the older versions have no such members.</summary>
#if ROSLYN4_4
    public const LanguageVersion CSharp12 = LanguageVersion.CSharp11;
#else
    public const LanguageVersion CSharp12 = (LanguageVersion)1200;
#endif

    public static SyntaxTree ParseText(
        string source,
        CSharpParseOptions? options = null,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
#if ROSLYN4_4
        // Roslyn 4.4 ends at C# 11, so `partial struct X;` (C# 12) is written with an empty body instead.
        source = SemicolonBody().Replace(source, "$1 { }");
#endif
        return CSharpSyntaxTree.ParseText(source, options, cancellationToken: cancellationToken);
    }

#if ROSLYN4_4
    [GeneratedRegex(@"\b((?:struct|class)\s+@?\w+(?:<[\w, ]+>)?(?:\s*:\s*[\w.<>]+)?)\s*;")]
    private static partial Regex SemicolonBody();
#endif
}
