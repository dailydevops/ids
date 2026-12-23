namespace NetEvolve.Ids.Tests.Integration;

using ByteAether.Ulid;

/// <summary>
/// IDs with a <c>Validate</c> method, one per way the serializers read a value, each with a pre-set instance that the
/// method rejects.
/// </summary>
internal static partial class ValidatedIds
{
    internal const string Message = "The value must be at least 1.";

    [Id<int>]
    [IdSupportNewtonsoftJson]
    [IdInstance("Unknown", -1)]
    public readonly partial struct IntValidatedId
    {
        private static string? Validate(int value) => value >= 1 ? null : Message;
    }

    [Id<string>]
    [IdSupportNewtonsoftJson]
    [IdInstance("Unknown", "-")]
    public readonly partial struct StringValidatedId
    {
        private static string? Validate(string value) => value.Length == 3 ? null : Message;
    }

    [Id<Guid>]
    [IdSupportNewtonsoftJson]
    [IdInstance("Unknown", "ffffffff-ffff-ffff-ffff-ffffffffffff")]
    public readonly partial struct GuidValidatedId
    {
        private static string? Validate(Guid value) => value != Guid.Empty && value != Guid.AllBitsSet ? null : Message;
    }

    [Id<Ulid>]
    [IdSupportNewtonsoftJson]
    [IdInstance("Unknown", "7ZZZZZZZZZZZZZZZZZZZZZZZZZ")]
    public readonly partial struct UlidValidatedId
    {
        private static string? Validate(Ulid value) =>
            value != default && value.ToString() != "7ZZZZZZZZZZZZZZZZZZZZZZZZZ" ? null : Message;
    }
}
