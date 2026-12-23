namespace NetEvolve.Ids.Tests.Integration;

using System.ComponentModel;
using MessagePack;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Newtonsoft.Json;
using Orleans.Serialization;

/// <summary>The case of one backing type.</summary>
/// <param name="name">Name of the case.</param>
/// <param name="converter">The generated EF Core converter of the ID.</param>
/// <param name="stored">The value in the database, which the hook would change.</param>
/// <param name="provider">The same value in the type the database returns.</param>
/// <param name="normalized">What the hook makes of <paramref name="stored"/>.</param>
public sealed class HookCase<TId, TRaw>(
    string name,
    ValueConverter converter,
    TRaw stored,
    object provider,
    TRaw normalized
) : HookCase(name)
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

    public override string Expected => normalized.ToString()!;

    public override (string Stored, string Raw) DatabaseRead() =>
        (converter.ConvertFromProvider(provider)!.ToString()!, stored.ToString()!);

    public override (string Reader, string Value)[] CheckedReads()
    {
        var id = (TId)converter.ConvertFromProvider(provider)!;
        var map = new Dictionary<TId, int> { [id] = 1 };
        using var services = OrleansSerializers.Create(builder =>
            builder.Configure(options => options.Serializers.Add(typeof(OrleansUlidCodec)))
        );
        return
        [
            (
                "System.Text.Json",
                Text(System.Text.Json.JsonSerializer.Deserialize<TId>(System.Text.Json.JsonSerializer.Serialize(id)))
            ),
            (
                "System.Text.Json key",
                Text(
                    System
                        .Text.Json.JsonSerializer.Deserialize<Dictionary<TId, int>>(
                            System.Text.Json.JsonSerializer.Serialize(map)
                        )!
                        .Keys.Single()
                )
            ),
            ("Newtonsoft.Json", Text(JsonConvert.DeserializeObject<TId>(JsonConvert.SerializeObject(id)))),
            (
                "Newtonsoft.Json key",
                Text(
                    JsonConvert.DeserializeObject<Dictionary<TId, int>>(JsonConvert.SerializeObject(map))!.Keys.Single()
                )
            ),
            (
                "MessagePack",
                Text(MessagePackSerializer.Deserialize<TId>(MessagePackSerializer.Serialize(id, Options), Options))
            ),
            ("Orleans", Text(OrleansSerializers.Back(services, id))),
            (
                "TypeConverter",
                Text(TypeDescriptor.GetConverter(typeof(TId)).ConvertFromInvariantString(stored.ToString()!))
            ),
        ];
    }

    private static string Text<T>(T value) => value!.ToString()!;
}
