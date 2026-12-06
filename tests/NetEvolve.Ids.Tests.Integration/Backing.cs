namespace NetEvolve.Ids.Tests.Integration;

using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

/// <summary>The data and queries of one ID type. Parents 0..4, children 0..4 pointing at parents 0, 0, 1, 3, 3.</summary>
public abstract class Backing
{
    private static readonly int[] ChildParents = [0, 0, 1, 3, 3];

    public static IReadOnlyList<Backing> All { get; } =
    [
        new Backing<ProviderStringId, string>("string", i => new ProviderStringId($"k{i}")),
        new Backing<ProviderIntId, int>("int", i => new ProviderIntId(i + 1)),
        new Backing<ProviderLongId, long>("long", i => new ProviderLongId(10_000_000_000L + i)),
        // Only the last bytes differ: SQL Server sorts uniqueidentifier by its last bytes first, .NET and PostgreSQL by its first.
        new Backing<ProviderGuidId, Guid>("Guid", i => new ProviderGuidId(
            new Guid(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, (byte)(i + 1))
        )),
        new Backing<ProviderUlidId, byte[]>("Ulid", i => new ProviderUlidId(
            ByteAether.Ulid.Ulid.New(1_700_000_000_000L + (i * 1000L), new byte[10])
        )),
    ];

    public static IEnumerable<Func<(Provider, Backing, ProviderQuery)>> Cases()
    {
        foreach (var provider in Enum.GetValues<Provider>())
        {
            foreach (var backing in All)
            {
                foreach (var query in Enum.GetValues<ProviderQuery>())
                {
                    yield return () => (provider, backing, query);
                }
            }
        }
    }

    public abstract string Name { get; }

    /// <summary>The type the database stores, which the parameters must carry.</summary>
    public abstract Type RawType { get; }

    public abstract void Seed(ProviderContext context);

    public abstract IQueryable Build(ProviderContext context, ProviderQuery query);

    public abstract Task<string[]> RunAsync(
        ProviderContext context,
        ProviderQuery query,
        CancellationToken cancellationToken
    );

    public abstract string[] Ids(params int[] indexes);

    protected static int ParentOfChild(int child) => ChildParents[child];

    public static (int[] Expected, bool Ordered) Expectation(ProviderQuery query) =>
        query switch
        {
            ProviderQuery.WhereEqual => ([2], false),
            ProviderQuery.WhereGreaterThan => ([3, 4], false),
            ProviderQuery.WhereLessThanOrEqual => ([0, 1, 2], false),
            ProviderQuery.ContainsOnIds => ([1, 3], false),
            ProviderQuery.Join => ([0, 0, 1, 3, 3], true),
            ProviderQuery.OrderByDescending => ([4, 3, 2, 1, 0], true),
            ProviderQuery.GroupBy => ([0, 1, 3], true),
            ProviderQuery.NavigationFilterOnParentProperty => ([3, 4], true),
            ProviderQuery.NavigationFilterOnParentId => ([0, 1], true),
            _ => throw new ArgumentOutOfRangeException(nameof(query)),
        };
}
