namespace NetEvolve.Ids.Integration;

/// <summary>How <c>New()</c> of a <see cref="System.Guid"/> ID creates its value. Mirrors <c>IdGuidKind</c> of the marker attributes.</summary>
internal enum GuidKind
{
    /// <summary>Time-ordered <c>Guid.CreateVersion7()</c> on .NET 9 or later, <c>Guid.NewGuid()</c> before.</summary>
    Auto = 0,

    /// <summary>UUID v4 via <c>Guid.NewGuid()</c> on every target framework (the .NET 8 behavior).</summary>
    Version4 = 1,
}
