namespace NetEvolve.Ids;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

/// <summary>
/// Compares two reference sets element by element by identity. The host reuses the reference instances while the
/// references stay the same, so an edit that touches no reference compares equal; a miss only costs a new probe.
/// </summary>
internal sealed class ReferenceSetComparer : IEqualityComparer<ImmutableArray<MetadataReference>>
{
    internal static ReferenceSetComparer Instance { get; } = new();

    public bool Equals(ImmutableArray<MetadataReference> x, ImmutableArray<MetadataReference> y)
    {
        if (x.Length != y.Length)
        {
            return false;
        }

        for (var i = 0; i < x.Length; i++)
        {
            if (!ReferenceEquals(x[i], y[i]))
            {
                return false;
            }
        }

        return true;
    }

    public int GetHashCode(ImmutableArray<MetadataReference> obj) => obj.Length;
}
