namespace NetEvolve.Ids.Tests.Integration;

using Serilog.Core;
using Serilog.Events;
using Serilog.Formatting.Json;

/// <summary>Renders the properties of every log event as JSON, without the type tag, so two events can be compared by text.</summary>
public sealed class SerilogCapturingSink : ILogEventSink
{
    private readonly JsonValueFormatter _formatter = new(typeTagName: null);

    private readonly List<string> _rendered = [];

    public IReadOnlyList<string> Rendered => _rendered;

    public void Emit(LogEvent logEvent)
    {
        ArgumentNullException.ThrowIfNull(logEvent);
        using var writer = new StringWriter();
        foreach (var property in logEvent.Properties)
        {
            writer.Write(property.Key);
            writer.Write('=');
            _formatter.Format(property.Value, writer);
        }

        _rendered.Add(writer.ToString());
    }
}
