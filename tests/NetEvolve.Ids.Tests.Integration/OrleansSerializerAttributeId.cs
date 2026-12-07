namespace NetEvolve.Ids.Tests.Integration;

using Orleans;

/// <summary>An ID with <c>[GenerateSerializer]</c>: the Orleans generator writes its codec, so this generator emits none.</summary>
[Id<int>, GenerateSerializer]
public readonly partial struct OrleansSerializerAttributeId;
