namespace NetEvolve.Ids.Declarations;

/// <summary>The API of MessagePack that the referenced version offers to a formatter.</summary>
internal enum MessagePackShape
{
    /// <summary>MessagePack is not referenced.</summary>
    None = 0,

    /// <summary>Version 2 and 3: <c>MessagePack.Formatters.IMessagePackFormatter&lt;T&gt;</c> with the writer and reader.</summary>
    V3,

    /// <summary>
    /// Version 4: <c>MessagePack.IMessagePackFormatter&lt;TWriteBuffer, TReadBuffer, T&gt;</c>, for a language and a runtime
    /// that cannot express <c>allows ref struct</c> on the buffers.
    /// </summary>
    V4,

    /// <summary>Version 4 for a language and a runtime where the buffers <c>allow ref struct</c>.</summary>
    V4AllowsRefStruct,
}
