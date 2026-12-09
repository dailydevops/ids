namespace NetEvolve.Ids.Integration;

/// <summary>Integrations the generator can emit code for.</summary>
[Flags]
internal enum Integrations
{
    None = 0,
    EntityFramework = 1,
    SystemTextJson = 2,
    TypeConverter = 4,
    OpenApi = 8,
    NSwag = 16,
    Swashbuckle = 32,
    Dapper = 64,
    MessagePack = 128,
    Orleans = 256,
    NewtonsoftJson = 512,
    Serilog = 1024,
    All =
        EntityFramework
        | SystemTextJson
        | TypeConverter
        | OpenApi
        | NSwag
        | Swashbuckle
        | Dapper
        | MessagePack
        | Orleans
        | NewtonsoftJson
        | Serilog,
}
