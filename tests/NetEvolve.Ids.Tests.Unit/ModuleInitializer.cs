namespace NetEvolve.Ids.Tests.Unit;

using System.Runtime.CompilerServices;

internal static class ModuleInitializer
{
    [ModuleInitializer]
    public static void Initialize()
    {
        VerifySourceGenerators.Initialize();
        Verifier.UseProjectRelativeDirectory("_snapshots");
    }
}
