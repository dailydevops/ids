namespace NetEvolve.Ids.Tests.Unit.Integration;

/// <summary>
/// Synthetic stand-in for Serilog. The generator detects <c>Serilog.LoggerConfiguration</c> in the assembly
/// <c>Serilog</c>; the emitted code registers an <c>IDestructuringPolicy</c> with <c>With</c> on its <c>Destructure</c> configuration.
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
                public LoggerConfiguration With(params Core.IDestructuringPolicy[] policies) => null!;
            }
        }

        namespace Serilog.Core
        {
            public interface IDestructuringPolicy
            {
                bool TryDestructure(
                    object value,
                    ILogEventPropertyValueFactory propertyValueFactory,
                    out Events.LogEventPropertyValue? result
                );
            }

            public interface ILogEventPropertyValueFactory
            {
                Events.LogEventPropertyValue CreatePropertyValue(object? value, bool destructureObjects = false);
            }
        }

        namespace Serilog.Events
        {
            public abstract class LogEventPropertyValue { }
        }
        """;
}
