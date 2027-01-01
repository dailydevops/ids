namespace NetEvolve.Ids.Tests.Unit;

using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

internal static class ModuleInitializer
{
    [ModuleInitializer]
    public static void Initialize()
    {
        VerifySourceGenerators.Initialize();
        // The Roslyn variant projects share the snapshots of this project.
        Verifier.UseProjectRelativeDirectory("../NetEvolve.Ids.Tests.Unit/_snapshots");
        // The version of the generator changes with every build; the snapshots must not.
        VerifierSettings.ScrubLinesWithReplace(line =>
            Regex.Replace(line, "(GeneratedCode\\(\"NetEvolve\\.Ids\", \")[^\"]*", "$1{version}")
        );
    }
}
