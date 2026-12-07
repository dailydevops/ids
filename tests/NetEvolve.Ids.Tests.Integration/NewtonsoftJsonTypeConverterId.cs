namespace NetEvolve.Ids.Tests.Integration;

/// <summary>An ID with the converter and the TypeConverter, the one way a dictionary keyed by an ID can be read.</summary>
[Id<int>]
[IdSupportNewtonsoftJson]
[IdSupportTypeConverter]
public readonly partial struct NewtonsoftJsonTypeConverterId;
