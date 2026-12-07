namespace NetEvolve.Ids.Tests.Integration;

[Id<int>]
public readonly partial struct FastEndpointsIntId;

[Id<long>]
public readonly partial struct FastEndpointsLongId;

[Id<Guid>]
public readonly partial struct FastEndpointsGuidId;

[Id<ByteAether.Ulid.Ulid>]
public readonly partial struct FastEndpointsUlidId;

[Id<string>]
public readonly partial struct FastEndpointsStringId;
