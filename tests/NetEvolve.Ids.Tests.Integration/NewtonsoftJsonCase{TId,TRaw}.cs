namespace NetEvolve.Ids.Tests.Integration;

using Newtonsoft.Json;

/// <summary>
/// An ID and its raw value in every shape: top level, nullable, collection element, property and dictionary key. The dictionary key is covered by its own method because Newtonsoft.Json reads it through the TypeConverter, not the converter.
/// </summary>
public sealed class NewtonsoftJsonCase<TId, TRaw>(string name, TId id, TRaw raw) : NewtonsoftJsonCase(name)
    where TId : struct
    where TRaw : notnull
{
    public override (string Id, string Raw)[] Compare() =>
        [
            (Write(id), Write(raw)),
            (Write((TId?)id), Write(raw)),
            (Write((TId?)null), "null"),
            (Write(new List<TId> { id, id }), Write(new List<TRaw> { raw, raw })),
            (
                Write(new NewtonsoftJsonHolder<TId> { Id = id, Other = id }),
                Write(new NewtonsoftJsonHolder<TRaw> { Id = raw, Other = raw })
            ),
            (Write(new NewtonsoftJsonNullableHolder<TId> { Id = id }), Write(new { Id = raw })),
            (Write(new NewtonsoftJsonNullableHolder<TId>()), "{\"Id\":null}"),
        ];

    public override bool RoundTrips()
    {
        var holder = Back(new NewtonsoftJsonHolder<TId> { Id = id, Other = id });
        var nullable = Back(new NewtonsoftJsonNullableHolder<TId> { Id = id });
        var list = Back(new List<TId?> { id, null });
        return Back(id).Equals(id)
            && Back((TId?)id).Equals(id)
            && Back((TId?)null) is null
            && holder.Id.Equals(id)
            && holder.Other.Equals(id)
            && nullable.Id.Equals(id)
            && Back(new NewtonsoftJsonNullableHolder<TId>()).Id is null
            && list is [var first, null]
            && first.Equals(id)
            && Back(new TId[] { id, id }).All(item => item.Equals(id));
    }

    public override bool HandlesNull() =>
        Refuses<TId>("null")
        && Refuses<NewtonsoftJsonHolder<TId>>("{\"Id\":null,\"Other\":null}")
        && Refuses<List<TId>>("[null]")
        && JsonConvert.DeserializeObject<TId?>("null") is null
        && JsonConvert.DeserializeObject<NewtonsoftJsonNullableHolder<TId>>("{\"Id\":null}")!.Id is null
        && JsonConvert.DeserializeObject<List<TId?>>("[null]") is [null];

    public override bool DictionaryKeyRoundTrips()
    {
        var map = new Dictionary<TId, int> { [id] = 1 };
        var json = Write(map);
        return json == Write(new Dictionary<TRaw, int> { [raw] = 1 })
            && JsonConvert.DeserializeObject<Dictionary<TId, int>>(json) is { Count: 1 } back
            && back[id] == 1;
    }

    private static string Write<T>(T value) => JsonConvert.SerializeObject(value);

    private static T Back<T>(T value) => JsonConvert.DeserializeObject<T>(JsonConvert.SerializeObject(value))!;

    private static bool Refuses<T>(string json)
    {
        try
        {
            _ = JsonConvert.DeserializeObject<T>(json);
            return false;
        }
        catch (JsonSerializationException)
        {
            return true;
        }
    }
}
