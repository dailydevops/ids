namespace NetEvolve.Ids.Tests.Unit;

/// <summary>
/// Synthetic stand-in for Serilog. The generator detects <c>Serilog.LoggerConfiguration</c> in the assembly
/// <c>Serilog</c>; the emitted code calls <c>ByTransforming</c> on its <c>Destructure</c> configuration.
/// </summary>
internal static class SerilogReferences
{
    internal const string Current = """
        namespace Serilog
        {
            public class LoggerConfiguration
            {
                public Configuration.LoggerDestructuringConfiguration Destructure => null!;
            }
        }

        namespace Serilog.Configuration
        {
            public class LoggerDestructuringConfiguration
            {
                public LoggerConfiguration ByTransforming<TValue>(System.Func<TValue, object> transformation) => null!;
            }
        }
        """;
}
