namespace NetEvolve.Ids.Tests.Integration;

using System.ComponentModel;
using MessagePack;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;
using Orleans.Serialization;

/// <summary>The case of one ID.</summary>
/// <param name="name">Name of the case.</param>
/// <param name="converter">The generated EF Core converter of the ID.</param>
/// <param name="invalid">A value the ID rejects.</param>
/// <param name="provider">The same value in the type the database returns.</param>
/// <param name="local">Whether the ID is declared in this assembly, which has Newtonsoft.Json and a TypeConverter.</param>
public sealed class ValidationCase<TId, TRaw>(
    string name,
    ValueConverter converter,
    TRaw invalid,
    object provider,
    bool local = true
) : ValidationCase(name)
    where TId : struct
    where TRaw : notnull
{
    private static readonly MessagePackSerializerOptions Options = new(
        MessagePackFormatterFactory.Combine(
            IdMessagePackFormatterFactories.CreateNetEvolveIdsTestsIntegrationIdFormatterFactory(),
            new MessagePackUlidFormatterFactory(),
            MessagePackFormatterFactory.Default
        )
    );

    public override (string Read, string Stored) DatabaseRead() =>
        (converter.ConvertFromProvider(provider)!.ToString()!, invalid.ToString()!);

    public override (string Reader, Type Expected, Exception? Thrown)[] CheckedReads()
    {
        using var services = OrleansSerializers.Create(builder =>
            builder.Configure(options => options.Serializers.Add(typeof(OrleansUlidCodec)))
        );
        var json = System.Text.Json.JsonSerializer.Serialize(invalid);
        var reads = new List<(string, Type, Exception?)>
        {
            Read<System.Text.Json.JsonException>("System.Text.Json", () =>
                System.Text.Json.JsonSerializer.Deserialize<TId>(json)
            ),
            Read<System.Text.Json.JsonException>("System.Text.Json key", () =>
                System.Text.Json.JsonSerializer.Deserialize<Dictionary<TId, int>>($$"""{"{{invalid}}":1}""")
            ),
            Read<MessagePackSerializationException>("MessagePack", () =>
                MessagePackSerializer.Deserialize<TId>(MessagePackSerializer.Serialize(invalid, Options), Options)
            ),
            Read<ArgumentException>("Orleans", () =>
                services.GetRequiredService<Serializer<TId>>().Deserialize(OrleansSerializers.Bytes(services, invalid))
            ),
        };
        if (local)
        {
            reads.Add(
                Read<JsonSerializationException>("Newtonsoft.Json", () =>
                    JsonConvert.DeserializeObject<TId>(JsonConvert.SerializeObject(invalid))
                )
            );
            reads.Add(
                Read<FormatException>("TypeConverter", () =>
                    TypeDescriptor.GetConverter(typeof(TId)).ConvertFromInvariantString(invalid.ToString()!)
                )
            );
        }

        return [.. reads];
    }

    private static (string, Type, Exception?) Read<TException>(string reader, Func<object?> read)
    {
        try
        {
            _ = read();
            return (reader, typeof(TException), null);
        }
#pragma warning disable CA1031 // The test asserts on the type of whatever was thrown.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            return (reader, typeof(TException), exception);
        }
    }
}
