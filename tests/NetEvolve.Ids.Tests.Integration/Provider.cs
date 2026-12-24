namespace NetEvolve.Ids.Tests.Integration;

using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Testcontainers.MsSql;
using Testcontainers.PostgreSql;

public enum Provider
{
    SqlServer,
    PostgreSql,
    MySql,
}
