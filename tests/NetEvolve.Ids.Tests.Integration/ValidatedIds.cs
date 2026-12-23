namespace NetEvolve.Ids.Tests.Integration;

using ByteAether.Ulid;

/// <summary>IDs with a <c>Validate</c> method, one per way the serializers read a value.</summary>
internal static partial class ValidatedIds
{
    internal const string Message = "The value must be at least 1.";

    [Id<int>]
    [IdSupportNewtonsoftJson]
    public readonly partial struct IntValidatedId
    {
        private static string? Validate(int value) => value >= 1 ? null : Message;
    }

    [Id<string>]
    [IdSupportNewtonsoftJson]
    public readonly partial struct StringValidatedId
    {
        private static string? Validate(string value) => value.Length == 3 ? null : Message;
    }

    [Id<Guid>]
    [IdSupportNewtonsoftJson]
    public readonly partial struct GuidValidatedId
    {
        private static string? Validate(Guid value) => value != Guid.Empty ? null : Message;
    }

    [Id<Ulid>]
    [IdSupportNewtonsoftJson]
    public readonly partial struct UlidValidatedId
    {
        private static string? Validate(Ulid value) => value != default ? null : Message;
    }
}
