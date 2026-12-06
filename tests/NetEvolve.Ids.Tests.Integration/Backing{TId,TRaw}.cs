namespace NetEvolve.Ids.Tests.Integration;

using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

internal sealed class Backing<TId, TRaw>(string name, Func<int, TId> create) : Backing
    where TId : struct
{
    private readonly TId[] _ids = [.. Enumerable.Range(0, 5).Select(create)];

    public override string Name => name;

    public override Type RawType => typeof(TRaw);

    public override string[] Ids(params int[] indexes) => [.. indexes.Select(i => _ids[i].ToString()!)];

    public override void Seed(ProviderContext context)
    {
        for (var i = 0; i < _ids.Length; i++)
        {
            _ = context.Add(new Parent<TId> { Id = _ids[i], Name = $"n{i}" });
        }

        for (var i = 0; i < _ids.Length; i++)
        {
            _ = context.Add(new Child<TId> { Id = _ids[i], ParentId = _ids[ParentOfChild(i)] });
        }
    }

    public override async Task<string[]> RunAsync(
        ProviderContext context,
        ProviderQuery query,
        CancellationToken cancellationToken
    ) =>
        [.. (await ((IQueryable<TId>)Build(context, query)).ToListAsync(cancellationToken)).Select(i => i.ToString()!)];

    public override IQueryable Build(ProviderContext context, ProviderQuery query)
    {
        var parents = context.Set<Parent<TId>>().AsNoTracking();
        var children = context.Set<Child<TId>>().AsNoTracking();
        return query switch
        {
            ProviderQuery.WhereEqual => Compare(parents, ExpressionType.Equal, _ids[2]).Select(p => p.Id),
            ProviderQuery.WhereGreaterThan => Compare(parents, ExpressionType.GreaterThan, _ids[2]).Select(p => p.Id),
            ProviderQuery.WhereLessThanOrEqual => Compare(parents, ExpressionType.LessThanOrEqual, _ids[2])
                .Select(p => p.Id),
            ProviderQuery.ContainsOnIds => ContainsQuery(parents, [_ids[1], _ids[3]]),
            ProviderQuery.Join => parents
                .Join(children, p => p.Id, c => c.ParentId, (p, c) => new { ParentId = p.Id, ChildId = c.Id })
                .OrderBy(x => x.ChildId)
                .Select(x => x.ParentId),
            ProviderQuery.OrderByDescending => parents.OrderByDescending(p => p.Id).Select(p => p.Id),
            ProviderQuery.GroupBy => children.GroupBy(c => c.ParentId).Select(g => g.Key).OrderBy(k => k),
            ProviderQuery.NavigationFilterOnParentProperty => children
                .Where(c => c.Parent.Name == "n3")
                .OrderBy(c => c.Id)
                .Select(c => c.Id),
            ProviderQuery.NavigationFilterOnParentId => NavigationOnParentId(children, _ids[0]),
            _ => throw new ArgumentOutOfRangeException(nameof(query)),
        };
    }

    private static IQueryable<TId> ContainsQuery(IQueryable<Parent<TId>> parents, List<TId> values) =>
        parents.Where(p => values.Contains(p.Id)).Select(p => p.Id);

    private static IQueryable<TId> NavigationOnParentId(IQueryable<Child<TId>> children, TId parentId)
    {
        var c = Expression.Parameter(typeof(Child<TId>), "c");
        var left = Expression.Property(Expression.Property(c, nameof(Child<>.Parent)), nameof(Parent<>.Id));
        var predicate = Expression.Lambda<Func<Child<TId>, bool>>(Expression.Equal(left, Captured(parentId)), c);
        return children.Where(predicate).OrderBy(x => x.Id).Select(x => x.Id);
    }

    // Generic code cannot use the operators of TId in an expression tree, so the comparison is built by hand.
    // The key sits in a field of a closure like a captured local, which EF sends as a parameter.
    private static IQueryable<Parent<TId>> Compare(IQueryable<Parent<TId>> parents, ExpressionType comparison, TId key)
    {
        var p = Expression.Parameter(typeof(Parent<TId>), "p");
        return parents.Where(
            Expression.Lambda<Func<Parent<TId>, bool>>(
                Expression.MakeBinary(comparison, Expression.Property(p, nameof(Parent<>.Id)), Captured(key)),
                p
            )
        );
    }

    private static MemberExpression Captured(TId value) =>
        Expression.Field(Expression.Constant(new Closure { Value = value }), nameof(Closure.Value));

    private sealed class Closure
    {
        public TId Value;
    }
}
