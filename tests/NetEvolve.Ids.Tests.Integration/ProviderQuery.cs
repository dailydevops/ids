namespace NetEvolve.Ids.Tests.Integration;

using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

public enum ProviderQuery
{
    WhereEqual,
    WhereGreaterThan,
    WhereLessThanOrEqual,
    ContainsOnIds,
    Join,
    OrderByDescending,
    GroupBy,
    NavigationFilterOnParentProperty,
    NavigationFilterOnParentId,
}
