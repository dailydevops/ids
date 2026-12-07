namespace NetEvolve.Ids.Xample.Domain;

/// <summary>An ID of the sample domain, backed by a Ulid.</summary>
[Id<ByteAether.Ulid.Ulid>]
public readonly partial struct ForeignTraceId;
