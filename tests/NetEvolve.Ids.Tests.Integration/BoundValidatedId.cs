namespace NetEvolve.Ids.Tests.Integration;

[Id<int>]
[IdSupportTypeConverter]
[IdInstance("Unknown", -1)]
public readonly partial struct BoundValidatedId
{
    private static string? Validate(int value) => value >= 1 ? null : ValidatedIds.Message;
}
