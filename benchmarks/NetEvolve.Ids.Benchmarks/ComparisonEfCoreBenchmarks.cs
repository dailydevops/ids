namespace NetEvolve.Ids.Benchmarks;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

#pragma warning disable CA1515 // BenchmarkDotNet requires public benchmark classes
/// <summary>
/// Queries one row by key on an in-memory SQLite database for the raw type and for the IDs of NetEvolve.Ids, StronglyTypedId and Vogen.
/// The key is built once and passed as a variable, so every query sends it as a parameter.
/// </summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class ComparisonEfCoreBenchmarks : IDisposable
#pragma warning restore CA1515
{
    private const int Rows = 100;
    private const int Probe = 50;

    private SqliteConnection? _connection;
    private ComparisonContext? _context;
    private readonly int _intRawKey = ComparisonValues.IntValue(Probe);
    private readonly IntId _intIdsKey = new IntId(ComparisonValues.IntValue(Probe));
    private readonly StronglyTypedIntId _intStronglyTypedKey = new StronglyTypedIntId(ComparisonValues.IntValue(Probe));
    private readonly VogenIntId _intVogenKey = VogenIntId.From(ComparisonValues.IntValue(Probe));
    private readonly VogenNoValidationIntId _intVogenNoValidationKey = VogenNoValidationIntId.From(
        ComparisonValues.IntValue(Probe)
    );
    private readonly Guid _guidRawKey = ComparisonValues.GuidValue(Probe);
    private readonly GuidId _guidIdsKey = new GuidId(ComparisonValues.GuidValue(Probe));
    private readonly StronglyTypedGuidId _guidStronglyTypedKey = new StronglyTypedGuidId(
        ComparisonValues.GuidValue(Probe)
    );
    private readonly VogenGuidId _guidVogenKey = VogenGuidId.From(ComparisonValues.GuidValue(Probe));
    private readonly VogenNoValidationGuidId _guidVogenNoValidationKey = VogenNoValidationGuidId.From(
        ComparisonValues.GuidValue(Probe)
    );
    private readonly string _stringRawKey = ComparisonValues.StringValue(Probe);
    private readonly StringId _stringIdsKey = new StringId(ComparisonValues.StringValue(Probe));
    private readonly StronglyTypedStringId _stringStronglyTypedKey = new StronglyTypedStringId(
        ComparisonValues.StringValue(Probe)
    );
    private readonly VogenStringId _stringVogenKey = VogenStringId.From(ComparisonValues.StringValue(Probe));
    private readonly VogenNoValidationStringId _stringVogenNoValidationKey = VogenNoValidationStringId.From(
        ComparisonValues.StringValue(Probe)
    );

    /// <summary>Creates the database and seeds it.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        _context = new ComparisonContext(_connection);
        _ = _context.Database.EnsureCreated();
        // From 1: a default key counts as unset and would be generated.
        for (var i = 1; i <= Rows; i++)
        {
            _ = _context.Set<Entity<int>>().Add(new Entity<int> { Id = ComparisonValues.IntValue(i) });
            _ = _context.Set<Entity<IntId>>().Add(new Entity<IntId> { Id = new IntId(ComparisonValues.IntValue(i)) });
            _ = _context
                .Set<Entity<StronglyTypedIntId>>()
                .Add(new Entity<StronglyTypedIntId> { Id = new StronglyTypedIntId(ComparisonValues.IntValue(i)) });
            _ = _context
                .Set<Entity<VogenIntId>>()
                .Add(new Entity<VogenIntId> { Id = VogenIntId.From(ComparisonValues.IntValue(i)) });
            _ = _context
                .Set<Entity<VogenNoValidationIntId>>()
                .Add(
                    new Entity<VogenNoValidationIntId>
                    {
                        Id = VogenNoValidationIntId.From(ComparisonValues.IntValue(i)),
                    }
                );
            _ = _context.Set<Entity<Guid>>().Add(new Entity<Guid> { Id = ComparisonValues.GuidValue(i) });
            _ = _context
                .Set<Entity<GuidId>>()
                .Add(new Entity<GuidId> { Id = new GuidId(ComparisonValues.GuidValue(i)) });
            _ = _context
                .Set<Entity<StronglyTypedGuidId>>()
                .Add(new Entity<StronglyTypedGuidId> { Id = new StronglyTypedGuidId(ComparisonValues.GuidValue(i)) });
            _ = _context
                .Set<Entity<VogenGuidId>>()
                .Add(new Entity<VogenGuidId> { Id = VogenGuidId.From(ComparisonValues.GuidValue(i)) });
            _ = _context
                .Set<Entity<VogenNoValidationGuidId>>()
                .Add(
                    new Entity<VogenNoValidationGuidId>
                    {
                        Id = VogenNoValidationGuidId.From(ComparisonValues.GuidValue(i)),
                    }
                );
            _ = _context.Set<Entity<string>>().Add(new Entity<string> { Id = ComparisonValues.StringValue(i) });
            _ = _context
                .Set<Entity<StringId>>()
                .Add(new Entity<StringId> { Id = new StringId(ComparisonValues.StringValue(i)) });
            _ = _context
                .Set<Entity<StronglyTypedStringId>>()
                .Add(
                    new Entity<StronglyTypedStringId>
                    {
                        Id = new StronglyTypedStringId(ComparisonValues.StringValue(i)),
                    }
                );
            _ = _context
                .Set<Entity<VogenStringId>>()
                .Add(new Entity<VogenStringId> { Id = VogenStringId.From(ComparisonValues.StringValue(i)) });
            _ = _context
                .Set<Entity<VogenNoValidationStringId>>()
                .Add(
                    new Entity<VogenNoValidationStringId>
                    {
                        Id = VogenNoValidationStringId.From(ComparisonValues.StringValue(i)),
                    }
                );
        }

        _ = _context.SaveChanges();
        _context.ChangeTracker.Clear();
    }

    /// <summary>Releases the database after the last iteration.</summary>
    [GlobalCleanup]
    public void Cleanup() => Dispose();

    /// <summary>Releases the database.</summary>
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Releases the database.</summary>
    /// <param name="disposing">Whether managed resources are released.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            _context?.Dispose();
            _connection?.Dispose();
        }
    }

    /// <summary>Measures an EF Core query by key with the raw int.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Int")]
    public bool IntRaw() => _context!.Set<Entity<int>>().AsNoTracking().Single(e => e.Id == _intRawKey) is not null;

    /// <summary>Measures an EF Core query by key with NetEvolve.Ids IntId.</summary>
    [Benchmark, BenchmarkCategory("Int")]
    public bool IntIds() => _context!.Set<Entity<IntId>>().AsNoTracking().Single(e => e.Id == _intIdsKey) is not null;

    /// <summary>Measures an EF Core query by key with StronglyTypedId StronglyTypedIntId.</summary>
    [Benchmark, BenchmarkCategory("Int")]
    public bool IntStronglyTyped() =>
        _context!.Set<Entity<StronglyTypedIntId>>().AsNoTracking().Single(e => e.Id == _intStronglyTypedKey)
            is not null;

    /// <summary>Measures an EF Core query by key with Vogen VogenIntId with its default configuration.</summary>
    [Benchmark, BenchmarkCategory("Int")]
    public bool IntVogen() =>
        _context!.Set<Entity<VogenIntId>>().AsNoTracking().Single(e => e.Id == _intVogenKey) is not null;

    /// <summary>Measures an EF Core query by key with Vogen VogenNoValidationIntId compiled with VOGEN_NO_VALIDATION.</summary>
    [Benchmark, BenchmarkCategory("Int")]
    public bool IntVogenNoValidation() =>
        _context!.Set<Entity<VogenNoValidationIntId>>().AsNoTracking().Single(e => e.Id == _intVogenNoValidationKey)
            is not null;

    /// <summary>Measures an EF Core query by key with the raw Guid.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("Guid")]
    public bool GuidRaw() => _context!.Set<Entity<Guid>>().AsNoTracking().Single(e => e.Id == _guidRawKey) is not null;

    /// <summary>Measures an EF Core query by key with NetEvolve.Ids GuidId.</summary>
    [Benchmark, BenchmarkCategory("Guid")]
    public bool GuidIds() =>
        _context!.Set<Entity<GuidId>>().AsNoTracking().Single(e => e.Id == _guidIdsKey) is not null;

    /// <summary>Measures an EF Core query by key with StronglyTypedId StronglyTypedGuidId.</summary>
    [Benchmark, BenchmarkCategory("Guid")]
    public bool GuidStronglyTyped() =>
        _context!.Set<Entity<StronglyTypedGuidId>>().AsNoTracking().Single(e => e.Id == _guidStronglyTypedKey)
            is not null;

    /// <summary>Measures an EF Core query by key with Vogen VogenGuidId with its default configuration.</summary>
    [Benchmark, BenchmarkCategory("Guid")]
    public bool GuidVogen() =>
        _context!.Set<Entity<VogenGuidId>>().AsNoTracking().Single(e => e.Id == _guidVogenKey) is not null;

    /// <summary>Measures an EF Core query by key with Vogen VogenNoValidationGuidId compiled with VOGEN_NO_VALIDATION.</summary>
    [Benchmark, BenchmarkCategory("Guid")]
    public bool GuidVogenNoValidation() =>
        _context!.Set<Entity<VogenNoValidationGuidId>>().AsNoTracking().Single(e => e.Id == _guidVogenNoValidationKey)
            is not null;

    /// <summary>Measures an EF Core query by key with the raw string.</summary>
    [Benchmark(Baseline = true), BenchmarkCategory("String")]
    public bool StringRaw() =>
        _context!.Set<Entity<string>>().AsNoTracking().Single(e => e.Id == _stringRawKey) is not null;

    /// <summary>Measures an EF Core query by key with NetEvolve.Ids StringId.</summary>
    [Benchmark, BenchmarkCategory("String")]
    public bool StringIds() =>
        _context!.Set<Entity<StringId>>().AsNoTracking().Single(e => e.Id == _stringIdsKey) is not null;

    /// <summary>Measures an EF Core query by key with StronglyTypedId StronglyTypedStringId.</summary>
    [Benchmark, BenchmarkCategory("String")]
    public bool StringStronglyTyped() =>
        _context!.Set<Entity<StronglyTypedStringId>>().AsNoTracking().Single(e => e.Id == _stringStronglyTypedKey)
            is not null;

    /// <summary>Measures an EF Core query by key with Vogen VogenStringId with its default configuration.</summary>
    [Benchmark, BenchmarkCategory("String")]
    public bool StringVogen() =>
        _context!.Set<Entity<VogenStringId>>().AsNoTracking().Single(e => e.Id == _stringVogenKey) is not null;

    /// <summary>Measures an EF Core query by key with Vogen VogenNoValidationStringId compiled with VOGEN_NO_VALIDATION.</summary>
    [Benchmark, BenchmarkCategory("String")]
    public bool StringVogenNoValidation() =>
        _context!
            .Set<Entity<VogenNoValidationStringId>>()
            .AsNoTracking()
            .Single(e => e.Id == _stringVogenNoValidationKey)
            is not null;
}
