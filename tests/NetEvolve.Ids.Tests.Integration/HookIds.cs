namespace NetEvolve.Ids.Tests.Integration;

using ByteAether.Ulid;

/// <summary>
/// One ID per backing type with a <c>NormalizeInput</c> method that changes one value, so a test can tell whether it ran.
/// </summary>
internal static partial class HookIds
{
    [Id<byte>]
    [IdSupportNewtonsoftJson]
    public readonly partial struct ByteHookId
    {
        private static byte NormalizeInput(byte value) => value == 1 ? (byte)2 : value;
    }

    [Id<sbyte>]
    [IdSupportNewtonsoftJson]
    public readonly partial struct SByteHookId
    {
        private static sbyte NormalizeInput(sbyte value) => value == 1 ? (sbyte)2 : value;
    }

    [Id<short>]
    [IdSupportNewtonsoftJson]
    public readonly partial struct ShortHookId
    {
        private static short NormalizeInput(short value) => value == 1 ? (short)2 : value;
    }

    [Id<ushort>]
    [IdSupportNewtonsoftJson]
    public readonly partial struct UShortHookId
    {
        private static ushort NormalizeInput(ushort value) => value == 1 ? (ushort)2 : value;
    }

    [Id<int>]
    [IdSupportNewtonsoftJson]
    public readonly partial struct IntHookId
    {
        private static int NormalizeInput(int value) => value == 1 ? 2 : value;
    }

    [Id<uint>]
    [IdSupportNewtonsoftJson]
    public readonly partial struct UIntHookId
    {
        private static uint NormalizeInput(uint value) => value == 1 ? 2U : value;
    }

    [Id<long>]
    [IdSupportNewtonsoftJson]
    public readonly partial struct LongHookId
    {
        private static long NormalizeInput(long value) => value == 1 ? 2L : value;
    }

    [Id<ulong>]
    [IdSupportNewtonsoftJson]
    public readonly partial struct ULongHookId
    {
        private static ulong NormalizeInput(ulong value) => value == 1 ? 2UL : value;
    }

    [Id<Guid>]
    [IdSupportNewtonsoftJson]
    public readonly partial struct GuidHookId
    {
        private static Guid NormalizeInput(Guid value) => value == Guid.Empty ? Guid.AllBitsSet : value;
    }

    [Id<string>]
    [IdSupportNewtonsoftJson]
    public readonly partial struct StringHookId
    {
        private static string NormalizeInput(string value) => value.ToUpperInvariant();
    }

    [Id<Ulid>]
    [IdSupportNewtonsoftJson]
    public readonly partial struct UlidHookId
    {
        private static Ulid NormalizeInput(Ulid value) =>
            value == default ? Ulid.New(1_700_000_000_000L, new byte[10]) : value;
    }
}
