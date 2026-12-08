namespace NetEvolve.Ids.Tests.Integration;

using MessagePack;

/// <summary>An ID with the formatter attribute of the user, which wins over the generated one and is not registered.</summary>
[Id<int>]
[MessagePackFormatter(typeof(MessagePackAttributeFormatter<,>))]
public readonly partial struct MessagePackAttributeId;
