namespace NetEvolve.Ids.Tests.Integration;

using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Testcontainers.MsSql;
using Testcontainers.PostgreSql;

/// <summary>One statement as it was sent to the database.</summary>
internal sealed record ExecutedCommand(string Text, IReadOnlyList<object?> ParameterValues);
