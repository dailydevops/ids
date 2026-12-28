# Benchmarks

Each operation is measured for the generated ID against the raw backing type (`Raw` rows are the baseline, `Ratio` is ID divided by raw).
The benchmarks live in `benchmarks/NetEvolve.Ids.Benchmarks`. The full (not short) default job was run once on .NET 10 and once on .NET 11.

## Environment

Re-measured tables (`DictionaryLookupBenchmarks`, `EqualityBenchmarks`, `HashCodeBenchmarks`, `JsonBenchmarks` on .NET 10 and .NET 11, and the generator tables `GeneratorBenchmarks`, `ForeignGeneratorBenchmarks`), taken from the BenchmarkDotNet header of the runs on 2026-12-21:

- BenchmarkDotNet v0.15.8, in-process toolchain
- Windows 11 (10.0.26300.10191)
- Intel Core Ultra 7 155H 1.40GHz, 1 CPU, 22 logical and 16 physical cores
- .NET SDK 11.0.101
- Run 1: runtime .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3, built for `net10.0`
- Run 2: runtime .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3, built for `net11.0`

The `BuildCostBenchmarks` tables were measured on a GitHub-hosted runner; [their section](#build-cost-buildcostbenchmarks) names the environment.

All other tables of this page (EF Core, format, parse, relational, hash, span format, type lookup, Serilog) were not measured again in this refresh. They keep the environment of the original runs:

- Linux Debian GNU/Linux 13 (trixie), Intel Core i7-7567U CPU (Kaby Lake), 1 CPU, 4 logical and 2 physical cores
- .NET SDK 11 pre-release build (before the released 11.0.101)
- Run 1: runtime .NET 10.0.15 (X64 RyuJIT x86-64-v3), built for `net10.0`
- Run 2: runtime .NET 11 pre-release build (X64 RyuJIT x86-64-v3), built for `net11.0`

Absolute times of the two environments are not comparable; compare ratios within a table.

Both runs were done on a shared developer machine, so single rows carry noise. Rows with a large `Error` or `RatioSD`
(for example the `Guid` rows of the dictionary lookup and format benchmarks) should not be read as a real difference.
The two runs were not taken under identical machine conditions, so compare ratios within a run, not absolute times across runs.
The 2026-12-21 runs shared the machine with other builds and test runs, which show in the standard deviations of the generator tables (up to 32 % of the mean).
Accepted differences are explained in the README: [query performance](../README.md#query-performance-ef-core), [change tracking performance](../README.md#change-tracking-performance-ef-core),
[serialization performance](../README.md#serialization-performance-systemtextjson), [dictionary keys](../README.md#dictionary-keys-string) and [parse performance](../README.md#parse-performance-guid).

To reproduce:

```shell
dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net10.0 -- --filter "*"
dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*"
```

The `String` and `Ulid` rows were added together with a fresh run of the dictionary lookup, EF Core, equality, format,
hash code, JSON and parse benchmarks; the dictionary lookup, equality, hash code and JSON tables were measured again on the released runtimes in the run record below (the other tables were not re-run).
That run used the .NET SDK 11.0.101 on .NET 11.0.1 and .NET 10.0.16 (X64 RyuJIT x86-64-v3), in-process, on the same shared Windows machine.
Four things to read with care:

- `DictionaryLookupBenchmarks` `StringId` takes about 1.9 to 2.0 times as long as `StringRaw` (26.4 ns against 13.2 ns on .NET 11 in the re-measured run, no allocation). That difference is accepted, see [dictionary keys](../README.md#dictionary-keys-string).
- A string has nothing to parse and nothing to format: `ParseBenchmarks` and `FormatBenchmarks` return the string itself on both sides, so the `String` rows measure the null check and the call, not work. They sit at the resolution limit of the harness, like the equality and hash code rows of `Ulid`.
- The `String` rows of `EqualityBenchmarks` and `HashCodeBenchmarks` compare a distinct string instance, so the characters are compared and hashed. In the re-measured run the ratios are 0.92 (.NET 10) and 1.14 (.NET 11) for equality and 1.04 and 0.96 for the hash code; the equality rows are about 3 ns, so the difference is inside the noise of the run.
- The raw `Ulid` of `EfCoreBenchmarks` is mapped to the same 16 bytes as the generated converter, because EF Core has no mapping for it.

## Re-measured run record

The `DictionaryLookupBenchmarks`, `EqualityBenchmarks`, `HashCodeBenchmarks` and `JsonBenchmarks` tables below were measured again on 2026-12-21, full default job, in-process, on the benchmark sources of commit `66d7d91`, one process at a time.
Windows offers no load average, and other builds and test runs shared the machine, so absolute times are only comparable inside one run. A first .NET 11 run was discarded because the machine was so busy that `RatioSD` reached 0.85; the tables are from the run that was repeated afterwards.
The .NET 10 runs started the `net10.0` build on the installed .NET 10.0.16 runtime, the .NET 11 runs the `net11.0` build on .NET 11.0.1; BenchmarkDotNet reports the .NET SDK 11.0.101 in both headers.
The tables of the other benchmark classes were not re-run.

All operations are measured per operation: the equality, hash code and dictionary lookup rows iterate over arrays (`OperationsPerInvoke`), so the JIT cannot fold the operands. The standard deviation is at most 5 to 16 % of the mean (the `Guid` rows of the dictionary lookup on .NET 10 are the widest), the value type rows of equality and hash code take 0.2 to 0.5 ns, so their ratios (0.80 to 1.03) are read as 1.00 within the noise.
`DictionaryLookupBenchmarks` `StringId` takes 1.87 (.NET 10) and about 2.0 (.NET 11) times as long as `StringRaw`; `StringIdByValue` (the raw string as key) is at 1.12 and 1.01. That difference is accepted, see [dictionary keys](../README.md#dictionary-keys-string).
The `String` read of `JsonBenchmarks` allocates the 80 B of the string itself on both sides; as a dictionary key the generated `StringId` allocates 376 B against 296 B for the raw string (`Alloc Ratio` 1.27): the extra 80 B is a second string of the key, see [serialization performance](../README.md#serialization-performance-systemtextjson).

### Second run with `DOTNET_TieredPGO=0` (string categories)

The `String` rows may depend on tiered profile-guided optimization, so they are measured a second time with it disabled:

```shell
DOTNET_TieredPGO=0 dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*EqualityBenchmarks*" "*HashCodeBenchmarks*" "*DictionaryLookupBenchmarks*" "*JsonBenchmarks*" --anyCategories String StringWrite
```

| Benchmark | Method | .NET 10 PGO on | .NET 10 PGO off | .NET 11 PGO on | .NET 11 PGO off |
|-----------|--------|---------------:|----------------:|---------------:|----------------:|
| DictionaryLookup | StringRaw | 13.50 ns | 25.91 ns | 13.20 ns | 18.40 ns |
| DictionaryLookup | StringId | 25.27 ns (1.87) | 27.01 ns (1.04) | 26.43 ns (2.00) | 27.27 ns (1.48) |
| DictionaryLookup | StringIdByValue | 15.07 ns (1.12) | 21.37 ns (0.82) | 13.33 ns (1.01) | 18.17 ns (0.99) |
| Equality | StringRaw | 3.52 ns | 2.84 ns | 2.98 ns | 2.76 ns |
| Equality | StringId | 3.24 ns (0.92) | 2.80 ns (0.99) | 3.40 ns (1.14) | 2.72 ns (0.99) |
| HashCode | StringRaw | 14.24 ns | 15.63 ns | 14.96 ns | 14.82 ns |
| HashCode | StringId | 14.79 ns (1.04) | 15.09 ns (0.97) | 14.28 ns (0.95) | 15.00 ns (1.01) |
| Json read | StringRaw | 50.90 ns | 55.49 ns | 50.48 ns | 57.86 ns |
| Json read | StringId | 48.30 ns (0.95) | 60.90 ns (1.10) | 49.11 ns (0.97) | 62.34 ns (1.08) |
| Json write | StringRaw | 43.15 ns | 48.12 ns | 30.70 ns | 39.41 ns |
| Json write | StringId | 38.07 ns (0.88) | 50.27 ns (1.04) | 27.71 ns (0.90) | 47.13 ns (1.20) |

The ratio in parentheses is `StringId` over `StringRaw` of the same column. Without PGO the raw string is 9 to 92 % slower in the dictionary lookup and the JSON rows, so the `StringId` / `StringRaw` ratio of the lookup drops from about 1.9 to 2.0 to 1.0 (.NET 10) and 1.5 (.NET 11) while the absolute time of `StringId` stays at about 26 to 27 ns: read the ratio of the string categories together with this table.

## .NET 10

### DictionaryLookupBenchmarks

Dictionary lookup by key. Every row looks up all 1000 keys of the table in a fixed shuffled order; string keys are distinct instances of the stored keys. One operation is one lookup (`OperationsPerInvoke = 1000`).

| Method          | Mean      | Error     | StdDev    | Ratio | Allocated | Alloc Ratio |
|---------------- |----------:|----------:|----------:|------:|----------:|------------:|
| GuidRaw         |  2.875 ns | 0.1264 ns | 0.3628 ns |  1.01 |         - |          NA |
| GuidId          |  2.577 ns | 0.0514 ns | 0.0800 ns |  0.91 |         - |          NA |
|                 |           |           |           |       |           |             |
| IntRaw          |  1.607 ns | 0.0319 ns | 0.0614 ns |  1.00 |         - |          NA |
| IntId           |  1.646 ns | 0.0299 ns | 0.0624 ns |  1.03 |         - |          NA |
|                 |           |           |           |       |           |             |
| LongRaw         |  1.682 ns | 0.0332 ns | 0.0476 ns |  1.00 |         - |          NA |
| LongId          |  1.834 ns | 0.0387 ns | 0.1099 ns |  1.09 |         - |          NA |
|                 |           |           |           |       |           |             |
| StringRaw       | 13.505 ns | 0.2641 ns | 0.6120 ns |  1.00 |         - |          NA |
| StringId        | 25.265 ns | 0.5037 ns | 1.2545 ns |  1.87 |         - |          NA |
| StringIdByValue | 15.066 ns | 0.8873 ns | 2.4588 ns |  1.12 |         - |          NA |
|                 |           |           |           |       |           |             |
| UlidRaw         |  2.645 ns | 0.0526 ns | 0.1239 ns |  1.00 |         - |          NA |
| UlidId          |  2.613 ns | 0.0521 ns | 0.1428 ns |  0.99 |         - |          NA |

### EfCoreBenchmarks

EF Core query by key (SQLite in-memory).

| Method    | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------- |---------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| GuidRaw   | 32.52 μs | 0.203 μs | 0.170 μs |  1.00 |    0.01 | 3.9063 |   8.09 KB |        1.00 |
| GuidId    | 34.10 μs | 0.177 μs | 0.166 μs |  1.05 |    0.01 | 3.9673 |   8.13 KB |        1.00 |
|           |          |          |          |       |         |        |           |             |
| IntRaw    | 31.37 μs | 0.296 μs | 0.277 μs |  1.00 |    0.01 | 3.7231 |   7.66 KB |        1.00 |
| IntId     | 31.81 μs | 0.133 μs | 0.111 μs |  1.01 |    0.01 | 3.7842 |   7.81 KB |        1.02 |
|           |          |          |          |       |         |        |           |             |
| LongRaw   | 31.56 μs | 0.392 μs | 0.367 μs |  1.00 |    0.02 | 3.7231 |   7.66 KB |        1.00 |
| LongId    | 31.93 μs | 0.256 μs | 0.227 μs |  1.01 |    0.01 | 3.7842 |   7.82 KB |        1.02 |
|           |          |          |          |       |         |        |           |             |
| StringRaw | 34.56 μs | 0.292 μs | 0.273 μs |  1.00 |    0.01 | 3.9063 |   7.98 KB |        1.00 |
| StringId  | 33.64 μs | 0.242 μs | 0.227 μs |  0.97 |    0.01 | 3.8452 |   7.95 KB |        1.00 |
|           |          |          |          |       |         |        |           |             |
| UlidRaw   | 34.08 μs | 0.417 μs | 0.390 μs |  1.00 |    0.02 | 3.8452 |   7.92 KB |        1.00 |
| UlidId    | 33.69 μs | 0.152 μs | 0.135 μs |  0.99 |    0.01 | 3.8452 |   7.93 KB |        1.00 |

### EfCoreStartupBenchmarks

A fresh EF Core model with 200 ID properties (20 property bag entity types with 10 IDs each, covering all five backing types), one insert and one query per entity type, on SQLite in memory. A new internal service provider per invocation, so the model and the type mappings are built from scratch.
Figures: see the pull request that added it.

### EfCoreChangeDetectionBenchmarks

EF Core `DetectChanges()` over 1000 tracked entities (SQLite in-memory). The `StringId` row allocates 48 bytes per entity more than
`StringRaw` and exactly as much as the raw `int`: EF Core boxes every value-type property, see [change tracking performance](../README.md#change-tracking-performance-ef-core).

| Method    | Mean     | Error   | StdDev  | Ratio | RatioSD | Gen0     | Allocated | Alloc Ratio |
|---------- |---------:|--------:|--------:|------:|--------:|---------:|----------:|------------:|
| IntRaw    | 204.8 us | 1.71 us | 1.33 us |  1.00 |    0.01 | 129.8828 | 265.68 KB |        1.00 |
| IntId     | 226.6 us | 3.35 us | 3.13 us |  1.11 |    0.02 | 129.8828 | 265.68 KB |        1.00 |
|           |          |         |         |       |         |          |           |             |
| StringRaw | 219.1 us | 2.96 us | 2.47 us |  1.00 |    0.02 | 106.9336 | 218.81 KB |        1.00 |
| StringId  | 233.6 us | 4.63 us | 7.61 us |  1.07 |    0.04 | 129.8828 | 265.68 KB |        1.21 |

### EqualityBenchmarks

Equality comparison. Every row compares two arrays of 1024 values element by element; the second array holds distinct instances, so strings are compared by their characters. One operation is one comparison (`OperationsPerInvoke = 1024`).

| Method    | Mean      | Error     | StdDev    | Ratio | Allocated | Alloc Ratio |
|---------- |----------:|----------:|----------:|------:|----------:|------------:|
| GuidRaw   | 0.4894 ns | 0.0094 ns | 0.0116 ns |  1.00 |         - |          NA |
| GuidId    | 0.4996 ns | 0.0100 ns | 0.0245 ns |  1.02 |         - |          NA |
|           |           |           |           |       |           |             |
| IntRaw    | 0.3989 ns | 0.0080 ns | 0.0223 ns |  1.00 |         - |          NA |
| IntId     | 0.3462 ns | 0.0120 ns | 0.0316 ns |  0.87 |         - |          NA |
|           |           |           |           |       |           |             |
| LongRaw   | 0.3998 ns | 0.0079 ns | 0.0136 ns |  1.00 |         - |          NA |
| LongId    | 0.3389 ns | 0.0066 ns | 0.0105 ns |  0.85 |         - |          NA |
|           |           |           |           |       |           |             |
| StringRaw | 3.5235 ns | 0.0756 ns | 0.2134 ns |  1.00 |         - |          NA |
| StringId  | 3.2437 ns | 0.0643 ns | 0.1566 ns |  0.92 |         - |          NA |
|           |           |           |           |       |           |             |
| UlidRaw   | 0.4903 ns | 0.0080 ns | 0.0071 ns |  1.00 |         - |          NA |
| UlidId    | 0.4970 ns | 0.0098 ns | 0.0172 ns |  1.01 |         - |          NA |

### FormatBenchmarks

`ToString()` formatting.

| Method    | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| GuidRaw   | 14.4664 ns | 0.2682 ns | 0.2509 ns |  1.00 |    0.02 | 0.0459 |      96 B |        1.00 |
| GuidId    | 15.3073 ns | 0.2796 ns | 0.2479 ns |  1.06 |    0.02 | 0.0459 |      96 B |        1.00 |
|           |            |           |           |       |         |        |           |             |
| IntRaw    | 12.8775 ns | 0.3146 ns | 0.3864 ns |  1.00 |    0.04 | 0.0191 |      40 B |        1.00 |
| IntId     | 13.0877 ns | 0.3162 ns | 0.3514 ns |  1.02 |    0.04 | 0.0191 |      40 B |        1.00 |
|           |            |           |           |       |         |        |           |             |
| LongRaw   | 19.6092 ns | 0.2804 ns | 0.2486 ns |  1.00 |    0.02 | 0.0229 |      48 B |        1.00 |
| LongId    | 19.3980 ns | 0.2448 ns | 0.2289 ns |  0.99 |    0.02 | 0.0229 |      48 B |        1.00 |
|           |            |           |           |       |         |        |           |             |
| StringRaw |  0.4439 ns | 0.0484 ns | 0.0453 ns |  1.01 |    0.14 |      - |         - |          NA |
| StringId  |  0.5107 ns | 0.0761 ns | 0.0712 ns |  1.16 |    0.19 |      - |         - |          NA |
|           |            |           |           |       |         |        |           |             |
| UlidRaw   | 21.8203 ns | 0.2426 ns | 0.2151 ns |  1.00 |    0.01 | 0.0382 |      80 B |        1.00 |
| UlidId    | 20.5460 ns | 0.3419 ns | 0.3031 ns |  0.94 |    0.02 | 0.0382 |      80 B |        1.00 |

### HashCodeBenchmarks

Hash code. Every row hashes the elements of an array of 1024 distinct values. One operation is one hash (`OperationsPerInvoke = 1024`).

| Method    | Mean       | Error     | StdDev    | Ratio | Allocated | Alloc Ratio |
|---------- |-----------:|----------:|----------:|------:|----------:|------------:|
| GuidRaw   |  0.3685 ns | 0.0066 ns | 0.0051 ns |  1.00 |         - |          NA |
| GuidId    |  0.3773 ns | 0.0075 ns | 0.0140 ns |  1.02 |         - |          NA |
|           |            |           |           |       |           |             |
| IntRaw    |  0.2380 ns | 0.0048 ns | 0.0065 ns |  1.00 |         - |          NA |
| IntId     |  0.2414 ns | 0.0048 ns | 0.0103 ns |  1.02 |         - |          NA |
|           |            |           |           |       |           |             |
| LongRaw   |  0.2894 ns | 0.0051 ns | 0.0058 ns |  1.00 |         - |          NA |
| LongId    |  0.2985 ns | 0.0059 ns | 0.0162 ns |  1.03 |         - |          NA |
|           |            |           |           |       |           |             |
| StringRaw | 14.2428 ns | 0.2787 ns | 0.3525 ns |  1.00 |         - |          NA |
| StringId  | 14.7909 ns | 0.2939 ns | 0.6135 ns |  1.04 |         - |          NA |
|           |            |           |           |       |           |             |
| UlidRaw   |  0.3772 ns | 0.0075 ns | 0.0139 ns |  1.00 |         - |          NA |
| UlidId    |  0.3795 ns | 0.0076 ns | 0.0185 ns |  1.01 |         - |          NA |

### JsonBenchmarks

System.Text.Json, read and write measured separately. `Int`, `Long`, `Guid`, `Ulid`, `String` read prepared bytes; the `Write` categories serialize into a reused buffer and a reused `Utf8JsonWriter`, so they show the allocation of the converter alone (0 B everywhere). `Property` is the value as a property of an object, `Key` is the value as a dictionary key, `Quoted` reads a number from a JSON string (`JsonSerializerDefaults.Web`).

| Method                       | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| GuidRaw                      |  49.31 ns | 0.997 ns | 0.884 ns |  1.00 |    0.02 |      - |         - |          NA |
| GuidId                       |  52.16 ns | 1.093 ns | 1.701 ns |  1.06 |    0.04 |      - |         - |          NA |
|                              |           |          |          |       |         |        |           |             |
| GuidKeyRaw                   | 133.54 ns | 2.698 ns | 5.691 ns |  1.00 |    0.06 | 0.0260 |     328 B |        1.00 |
| GuidKeyId                    | 136.83 ns | 2.762 ns | 7.654 ns |  1.03 |    0.07 | 0.0260 |     328 B |        1.00 |
|                              |           |          |          |       |         |        |           |             |
| GuidKeyRawWrite              |  57.12 ns | 1.168 ns | 2.385 ns |  1.00 |    0.06 |      - |         - |          NA |
| GuidKeyIdWrite               |  63.39 ns | 1.289 ns | 3.484 ns |  1.11 |    0.08 |      - |         - |          NA |
|                              |           |          |          |       |         |        |           |             |
| GuidPropertyRaw              | 131.25 ns | 2.529 ns | 5.860 ns |  1.00 |    0.06 | 0.0031 |      40 B |        1.00 |
| GuidPropertyId               | 135.75 ns | 2.745 ns | 4.735 ns |  1.04 |    0.06 | 0.0031 |      40 B |        1.00 |
|                              |           |          |          |       |         |        |           |             |
| GuidPropertyRawWrite         |  56.82 ns | 1.187 ns | 2.451 ns |  1.00 |    0.06 |      - |         - |          NA |
| GuidPropertyIdWrite          |  58.33 ns | 1.172 ns | 2.022 ns |  1.03 |    0.06 |      - |         - |          NA |
|                              |           |          |          |       |         |        |           |             |
| GuidRawWrite                 |  29.07 ns | 0.425 ns | 0.490 ns |  1.00 |    0.02 |      - |         - |          NA |
| GuidIdWrite                  |  30.52 ns | 0.639 ns | 1.231 ns |  1.05 |    0.05 |      - |         - |          NA |
|                              |           |          |          |       |         |        |           |             |
| IntRaw                       |  33.58 ns | 0.688 ns | 1.326 ns |  1.00 |    0.05 |      - |         - |          NA |
| IntId                        |  38.12 ns | 0.794 ns | 1.948 ns |  1.14 |    0.07 |      - |         - |          NA |
|                              |           |          |          |       |         |        |           |             |
| IntKeyRaw                    | 109.89 ns | 2.221 ns | 5.850 ns |  1.00 |    0.07 | 0.0185 |     232 B |        1.00 |
| IntKeyId                     | 112.38 ns | 2.273 ns | 4.539 ns |  1.03 |    0.07 | 0.0185 |     232 B |        1.00 |
|                              |           |          |          |       |         |        |           |             |
| IntKeyRawWrite               |  54.51 ns | 1.089 ns | 1.416 ns |  1.00 |    0.04 |      - |         - |          NA |
| IntKeyIdWrite                |  53.75 ns | 1.085 ns | 2.115 ns |  0.99 |    0.05 |      - |         - |          NA |
|                              |           |          |          |       |         |        |           |             |
| IntPropertyRaw               | 120.24 ns | 2.430 ns | 6.186 ns |  1.00 |    0.07 | 0.0019 |      24 B |        1.00 |
| IntPropertyId                | 122.12 ns | 2.445 ns | 5.811 ns |  1.02 |    0.07 | 0.0019 |      24 B |        1.00 |
|                              |           |          |          |       |         |        |           |             |
| IntPropertyRawWrite          |  57.56 ns | 1.164 ns | 1.879 ns |  1.00 |    0.04 |      - |         - |          NA |
| IntPropertyIdWrite           |  59.18 ns | 1.202 ns | 2.588 ns |  1.03 |    0.06 |      - |         - |          NA |
|                              |           |          |          |       |         |        |           |             |
| IntPropertyRawWriteAsString  |  70.72 ns | 2.100 ns | 5.642 ns |  1.01 |    0.11 |      - |         - |          NA |
| IntPropertyIdWriteAsString   |  77.45 ns | 1.567 ns | 2.345 ns |  1.10 |    0.08 |      - |         - |          NA |
|                              |           |          |          |       |         |        |           |             |
| IntRawQuoted                 |  34.96 ns | 0.687 ns | 0.675 ns |  1.00 |    0.03 |      - |         - |          NA |
| IntIdQuoted                  |  44.27 ns | 0.918 ns | 2.072 ns |  1.27 |    0.06 |      - |         - |          NA |
|                              |           |          |          |       |         |        |           |             |
| IntRawWrite                  |  29.89 ns | 0.622 ns | 1.004 ns |  1.00 |    0.05 |      - |         - |          NA |
| IntIdWrite                   |  29.32 ns | 0.598 ns | 1.576 ns |  0.98 |    0.06 |      - |         - |          NA |
|                              |           |          |          |       |         |        |           |             |
| IntRawWriteAsString          |  33.83 ns | 0.694 ns | 0.799 ns |  1.00 |    0.03 |      - |         - |          NA |
| IntIdWriteAsString           |  45.28 ns | 0.937 ns | 2.057 ns |  1.34 |    0.07 |      - |         - |          NA |
|                              |           |          |          |       |         |        |           |             |
| LongRaw                      |  50.41 ns | 1.032 ns | 1.637 ns |  1.00 |    0.04 |      - |         - |          NA |
| LongId                       |  53.10 ns | 1.090 ns | 2.300 ns |  1.05 |    0.06 |      - |         - |          NA |
|                              |           |          |          |       |         |        |           |             |
| LongPropertyRawWriteAsString |  79.77 ns | 1.609 ns | 4.007 ns |  1.00 |    0.07 |      - |         - |          NA |
| LongPropertyIdWriteAsString  |  76.39 ns | 1.548 ns | 2.982 ns |  0.96 |    0.06 |      - |         - |          NA |
|                              |           |          |          |       |         |        |           |             |
| LongRawQuoted                |  36.97 ns | 0.766 ns | 1.745 ns |  1.00 |    0.06 |      - |         - |          NA |
| LongIdQuoted                 |  53.50 ns | 1.091 ns | 2.816 ns |  1.45 |    0.10 |      - |         - |          NA |
|                              |           |          |          |       |         |        |           |             |
| LongRawWrite                 |  31.33 ns | 0.593 ns | 1.184 ns |  1.00 |    0.05 |      - |         - |          NA |
| LongIdWrite                  |  32.43 ns | 0.611 ns | 1.101 ns |  1.04 |    0.05 |      - |         - |          NA |
|                              |           |          |          |       |         |        |           |             |
| LongRawWriteAsString         |  34.84 ns | 0.711 ns | 1.386 ns |  1.00 |    0.05 |      - |         - |          NA |
| LongIdWriteAsString          |  38.05 ns | 0.772 ns | 1.726 ns |  1.09 |    0.06 |      - |         - |          NA |
|                              |           |          |          |       |         |        |           |             |
| StringRaw                    |  50.90 ns | 1.065 ns | 2.898 ns |  1.00 |    0.08 | 0.0063 |      80 B |        1.00 |
| StringId                     |  48.30 ns | 1.019 ns | 1.864 ns |  0.95 |    0.06 | 0.0063 |      80 B |        1.00 |
|                              |           |          |          |       |         |        |           |             |
| StringKeyRaw                 | 121.45 ns | 2.415 ns | 4.230 ns |  1.00 |    0.05 | 0.0234 |     296 B |        1.00 |
| StringKeyId                  | 147.56 ns | 2.947 ns | 7.393 ns |  1.22 |    0.07 | 0.0298 |     376 B |        1.27 |
|                              |           |          |          |       |         |        |           |             |
| StringKeyRawWrite            |  64.38 ns | 1.301 ns | 3.240 ns |  1.00 |    0.07 |      - |         - |          NA |
| StringKeyIdWrite             |  60.57 ns | 0.981 ns | 1.342 ns |  0.94 |    0.05 |      - |         - |          NA |
|                              |           |          |          |       |         |        |           |             |
| StringPropertyRaw            | 132.80 ns | 2.668 ns | 6.444 ns |  1.00 |    0.07 | 0.0088 |     112 B |        1.00 |
| StringPropertyId             | 141.09 ns | 2.963 ns | 8.454 ns |  1.06 |    0.08 | 0.0088 |     112 B |        1.00 |
|                              |           |          |          |       |         |        |           |             |
| StringPropertyRawWrite       |  70.61 ns | 1.433 ns | 2.762 ns |  1.00 |    0.05 |      - |         - |          NA |
| StringPropertyIdWrite        |  74.59 ns | 1.510 ns | 3.282 ns |  1.06 |    0.06 |      - |         - |          NA |
|                              |           |          |          |       |         |        |           |             |
| StringRawWrite               |  43.15 ns | 0.950 ns | 2.725 ns |  1.00 |    0.09 |      - |         - |          NA |
| StringIdWrite                |  38.07 ns | 0.769 ns | 0.823 ns |  0.89 |    0.06 |      - |         - |          NA |
|                              |           |          |          |       |         |        |           |             |
| UlidRaw                      |  43.07 ns | 0.885 ns | 2.286 ns |  1.00 |    0.07 |      - |         - |          NA |
| UlidId                       |  44.12 ns | 0.888 ns | 0.950 ns |  1.03 |    0.06 |      - |         - |          NA |
|                              |           |          |          |       |         |        |           |             |
| UlidRawWrite                 |  43.80 ns | 0.900 ns | 1.529 ns |  1.00 |    0.05 |      - |         - |          NA |
| UlidIdWrite                  |  43.46 ns | 0.845 ns | 0.904 ns |  0.99 |    0.04 |      - |         - |          NA |

### ParseBenchmarks

`Parse`.

| Method    | Mean       | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|---------- |-----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GuidRaw   | 25.9044 ns | 0.2563 ns | 0.2272 ns |  1.00 |    0.01 |         - |          NA |
| GuidId    | 35.8052 ns | 0.5497 ns | 0.4873 ns |  1.38 |    0.02 |         - |          NA |
|           |            |           |           |       |         |           |             |
| IntRaw    |  8.6082 ns | 0.0721 ns | 0.0639 ns |  1.00 |    0.01 |         - |          NA |
| IntId     |  8.9659 ns | 0.2045 ns | 0.2100 ns |  1.04 |    0.02 |         - |          NA |
|           |            |           |           |       |         |           |             |
| LongRaw   | 15.3477 ns | 0.2189 ns | 0.1940 ns |  1.00 |    0.02 |         - |          NA |
| LongId    | 15.2143 ns | 0.1548 ns | 0.1293 ns |  0.99 |    0.01 |         - |          NA |
|           |            |           |           |       |         |           |             |
| StringRaw |  0.4757 ns | 0.0479 ns | 0.0424 ns |  1.01 |    0.12 |         - |          NA |
| StringId  |  0.4149 ns | 0.0571 ns | 0.0561 ns |  0.88 |    0.14 |         - |          NA |
|           |            |           |           |       |         |           |             |
| UlidRaw   | 13.2868 ns | 0.1605 ns | 0.1502 ns |  1.00 |    0.02 |         - |          NA |
| UlidId    | 13.3808 ns | 0.2530 ns | 0.2367 ns |  1.01 |    0.02 |         - |          NA |

## .NET 11

### DictionaryLookupBenchmarks

Dictionary lookup by key. Every row looks up all 1000 keys of the table in a fixed shuffled order; string keys are distinct instances of the stored keys. One operation is one lookup (`OperationsPerInvoke = 1000`).

| Method          | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|---------------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GuidRaw         |  2.414 ns | 0.0479 ns | 0.1203 ns |  1.00 |    0.07 |         - |          NA |
| GuidId          |  2.421 ns | 0.0481 ns | 0.0626 ns |  1.01 |    0.06 |         - |          NA |
|                 |           |           |           |       |         |           |             |
| IntRaw          |  1.524 ns | 0.0298 ns | 0.0560 ns |  1.00 |    0.05 |         - |          NA |
| IntId           |  1.527 ns | 0.0287 ns | 0.0625 ns |  1.00 |    0.05 |         - |          NA |
|                 |           |           |           |       |         |           |             |
| LongRaw         |  1.699 ns | 0.0338 ns | 0.0913 ns |  1.00 |    0.07 |         - |          NA |
| LongId          |  1.732 ns | 0.0345 ns | 0.0792 ns |  1.02 |    0.07 |         - |          NA |
|                 |           |           |           |       |         |           |             |
| StringRaw       | 13.196 ns | 0.2631 ns | 0.4608 ns |  1.00 |    0.05 |         - |          NA |
| StringId        | 26.435 ns | 0.5222 ns | 1.1893 ns |  2.01 |    0.11 |         - |          NA |
| StringIdByValue | 13.329 ns | 0.2448 ns | 0.2514 ns |  1.01 |    0.04 |         - |          NA |
|                 |           |           |           |       |         |           |             |
| UlidRaw         |  2.525 ns | 0.0484 ns | 0.0663 ns |  1.00 |    0.04 |         - |          NA |
| UlidId          |  2.531 ns | 0.0498 ns | 0.0898 ns |  1.00 |    0.04 |         - |          NA |

### EfCoreBenchmarks

EF Core query by key (SQLite in-memory).

| Method    | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------- |---------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| GuidRaw   | 30.40 μs | 0.171 μs | 0.143 μs |  1.00 |    0.01 | 3.9063 |   7.99 KB |        1.00 |
| GuidId    | 32.41 μs | 0.480 μs | 0.449 μs |  1.07 |    0.02 | 3.9063 |   8.03 KB |        1.00 |
|           |          |          |          |       |         |        |           |             |
| IntRaw    | 29.29 μs | 0.297 μs | 0.263 μs |  1.00 |    0.01 | 3.6926 |   7.56 KB |        1.00 |
| IntId     | 30.25 μs | 0.441 μs | 0.412 μs |  1.03 |    0.02 | 3.7537 |   7.72 KB |        1.02 |
|           |          |          |          |       |         |        |           |             |
| LongRaw   | 29.73 μs | 0.589 μs | 0.631 μs |  1.00 |    0.03 | 3.6621 |   7.57 KB |        1.00 |
| LongId    | 29.97 μs | 0.350 μs | 0.311 μs |  1.01 |    0.02 | 3.7537 |   7.73 KB |        1.02 |
|           |          |          |          |       |         |        |           |             |
| StringRaw | 33.01 μs | 0.275 μs | 0.230 μs |  1.00 |    0.01 | 3.9673 |    8.2 KB |        1.00 |
| StringId  | 32.22 μs | 0.557 μs | 0.494 μs |  0.98 |    0.02 | 3.8452 |   7.86 KB |        0.96 |
|           |          |          |          |       |         |        |           |             |
| UlidRaw   | 32.65 μs | 0.646 μs | 0.572 μs |  1.00 |    0.02 | 3.7842 |   7.83 KB |        1.00 |
| UlidId    | 32.76 μs | 0.647 μs | 0.719 μs |  1.00 |    0.03 | 3.7842 |   7.84 KB |        1.00 |

### EfCoreChangeDetectionBenchmarks

EF Core `DetectChanges()` over 1000 tracked entities (SQLite in-memory). The `StringId` row allocates 48 bytes per entity more than
`StringRaw` and exactly as much as the raw `int`: EF Core boxes every value-type property, see [change tracking performance](../README.md#change-tracking-performance-ef-core).

| Method    | Mean     | Error   | StdDev  | Ratio | RatioSD | Gen0     | Allocated | Alloc Ratio |
|---------- |---------:|--------:|--------:|------:|--------:|---------:|----------:|------------:|
| IntRaw    | 218.3 us | 4.16 us | 4.27 us |  1.00 |    0.03 | 129.8828 | 265.68 KB |        1.00 |
| IntId     | 255.0 us | 3.12 us | 2.77 us |  1.17 |    0.03 | 129.8828 | 265.68 KB |        1.00 |
|           |          |         |         |       |         |          |           |             |
| StringRaw | 251.3 us | 4.91 us | 4.59 us |  1.00 |    0.02 | 106.9336 | 218.81 KB |        1.00 |
| StringId  | 261.8 us | 2.42 us | 2.14 us |  1.04 |    0.02 | 129.8828 | 265.68 KB |        1.21 |

### EqualityBenchmarks

Equality comparison. Every row compares two arrays of 1024 values element by element; the second array holds distinct instances, so strings are compared by their characters. One operation is one comparison (`OperationsPerInvoke = 1024`).

| Method    | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|---------- |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GuidRaw   | 0.5274 ns | 0.0188 ns | 0.0517 ns |  1.01 |    0.13 |         - |          NA |
| GuidId    | 0.4871 ns | 0.0081 ns | 0.0072 ns |  0.93 |    0.08 |         - |          NA |
|           |           |           |           |       |         |           |             |
| IntRaw    | 0.3928 ns | 0.0078 ns | 0.0165 ns |  1.00 |    0.06 |         - |          NA |
| IntId     | 0.3836 ns | 0.0169 ns | 0.0493 ns |  0.98 |    0.13 |         - |          NA |
|           |           |           |           |       |         |           |             |
| LongRaw   | 0.5201 ns | 0.0104 ns | 0.0211 ns |  1.00 |    0.06 |         - |          NA |
| LongId    | 0.4149 ns | 0.0085 ns | 0.0236 ns |  0.80 |    0.05 |         - |          NA |
|           |           |           |           |       |         |           |             |
| StringRaw | 2.9783 ns | 0.0580 ns | 0.1310 ns |  1.00 |    0.06 |         - |          NA |
| StringId  | 3.4016 ns | 0.0532 ns | 0.0653 ns |  1.14 |    0.05 |         - |          NA |
|           |           |           |           |       |         |           |             |
| UlidRaw   | 0.4992 ns | 0.0099 ns | 0.0211 ns |  1.00 |    0.06 |         - |          NA |
| UlidId    | 0.4855 ns | 0.0097 ns | 0.0115 ns |  0.97 |    0.05 |         - |          NA |

### FormatBenchmarks

`ToString()` formatting.

| Method    | Mean       | Error     | StdDev    | Median     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------- |-----------:|----------:|----------:|-----------:|------:|--------:|-------:|----------:|------------:|
| GuidRaw   | 13.0953 ns | 0.3253 ns | 0.2884 ns | 13.0356 ns |  1.00 |    0.03 | 0.0459 |      96 B |        1.00 |
| GuidId    | 12.7893 ns | 0.3119 ns | 0.3063 ns | 12.7303 ns |  0.98 |    0.03 | 0.0459 |      96 B |        1.00 |
|           |            |           |           |            |       |         |        |           |             |
| IntRaw    | 13.5727 ns | 0.3347 ns | 0.5009 ns | 13.5176 ns |  1.00 |    0.05 | 0.0191 |      40 B |        1.00 |
| IntId     | 13.1217 ns | 0.2845 ns | 0.3162 ns | 13.0000 ns |  0.97 |    0.04 | 0.0191 |      40 B |        1.00 |
|           |            |           |           |            |       |         |        |           |             |
| LongRaw   | 21.2864 ns | 0.3314 ns | 0.2587 ns | 21.2536 ns |  1.00 |    0.02 | 0.0229 |      48 B |        1.00 |
| LongId    | 18.7772 ns | 0.4366 ns | 0.4671 ns | 18.7205 ns |  0.88 |    0.02 | 0.0229 |      48 B |        1.00 |
|           |            |           |           |            |       |         |        |           |             |
| StringRaw |  0.0445 ns | 0.0426 ns | 0.0523 ns |  0.0250 ns |     ? |       ? |      - |         - |           ? |
| StringId  |  0.0585 ns | 0.0638 ns | 0.0566 ns |  0.0443 ns |     ? |       ? |      - |         - |           ? |
|           |            |           |           |            |       |         |        |           |             |
| UlidRaw   | 20.7283 ns | 1.2104 ns | 3.2725 ns | 21.2651 ns |  1.02 |    0.22 | 0.0382 |      80 B |        1.00 |
| UlidId    | 19.3155 ns | 0.4090 ns | 0.3826 ns | 19.2240 ns |  0.95 |    0.13 | 0.0382 |      80 B |        1.00 |

### HashCodeBenchmarks

Hash code. Every row hashes the elements of an array of 1024 distinct values. One operation is one hash (`OperationsPerInvoke = 1024`).

| Method    | Mean       | Error     | StdDev    | Ratio | Allocated | Alloc Ratio |
|---------- |-----------:|----------:|----------:|------:|----------:|------------:|
| GuidRaw   |  0.3758 ns | 0.0075 ns | 0.0179 ns |  1.00 |         - |          NA |
| GuidId    |  0.3761 ns | 0.0073 ns | 0.0140 ns |  1.00 |         - |          NA |
|           |            |           |           |       |           |             |
| IntRaw    |  0.2390 ns | 0.0048 ns | 0.0067 ns |  1.00 |         - |          NA |
| IntId     |  0.2417 ns | 0.0048 ns | 0.0108 ns |  1.01 |         - |          NA |
|           |            |           |           |       |           |             |
| LongRaw   |  0.2938 ns | 0.0058 ns | 0.0097 ns |  1.00 |         - |          NA |
| LongId    |  0.2965 ns | 0.0059 ns | 0.0132 ns |  1.01 |         - |          NA |
|           |            |           |           |       |           |             |
| StringRaw | 14.9607 ns | 0.2984 ns | 0.8417 ns |  1.00 |         - |          NA |
| StringId  | 14.2803 ns | 0.2340 ns | 0.1954 ns |  0.96 |         - |          NA |
|           |            |           |           |       |           |             |
| UlidRaw   |  0.3758 ns | 0.0075 ns | 0.0189 ns |  1.00 |         - |          NA |
| UlidId    |  0.3880 ns | 0.0091 ns | 0.0260 ns |  1.03 |         - |          NA |

### JsonBenchmarks

System.Text.Json, read and write measured separately. `Int`, `Long`, `Guid`, `Ulid`, `String` read prepared bytes; the `Write` categories serialize into a reused buffer and a reused `Utf8JsonWriter`, so they show the allocation of the converter alone (0 B everywhere). `Property` is the value as a property of an object, `Key` is the value as a dictionary key, `Quoted` reads a number from a JSON string (`JsonSerializerDefaults.Web`).

| Method                       | Mean      | Error    | StdDev    | Median    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------:|---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| GuidRaw                      |  48.57 ns | 0.990 ns |  1.482 ns |  48.34 ns |  1.00 |    0.04 |      - |         - |          NA |
| GuidId                       |  53.55 ns | 1.058 ns |  2.161 ns |  52.86 ns |  1.10 |    0.05 |      - |         - |          NA |
|                              |           |          |           |           |       |         |        |           |             |
| GuidKeyRaw                   | 136.93 ns | 2.770 ns |  6.252 ns | 134.94 ns |  1.00 |    0.06 | 0.0260 |     328 B |        1.00 |
| GuidKeyId                    | 137.20 ns | 2.759 ns |  6.923 ns | 134.55 ns |  1.00 |    0.07 | 0.0260 |     328 B |        1.00 |
|                              |           |          |           |           |       |         |        |           |             |
| GuidKeyRawWrite              |  48.39 ns | 0.791 ns |  0.701 ns |  48.29 ns |  1.00 |    0.02 |      - |         - |          NA |
| GuidKeyIdWrite               |  52.05 ns | 1.072 ns |  2.767 ns |  51.06 ns |  1.08 |    0.06 |      - |         - |          NA |
|                              |           |          |           |           |       |         |        |           |             |
| GuidPropertyRaw              | 121.87 ns | 2.413 ns |  4.162 ns | 120.17 ns |  1.00 |    0.05 | 0.0031 |      40 B |        1.00 |
| GuidPropertyId               | 130.17 ns | 2.633 ns |  6.049 ns | 127.66 ns |  1.07 |    0.06 | 0.0031 |      40 B |        1.00 |
|                              |           |          |           |           |       |         |        |           |             |
| GuidPropertyRawWrite         |  53.24 ns | 1.091 ns |  2.634 ns |  52.77 ns |  1.00 |    0.07 |      - |         - |          NA |
| GuidPropertyIdWrite          |  53.92 ns | 1.100 ns |  2.438 ns |  53.07 ns |  1.02 |    0.07 |      - |         - |          NA |
|                              |           |          |           |           |       |         |        |           |             |
| GuidRawWrite                 |  20.59 ns | 0.443 ns |  1.060 ns |  20.23 ns |  1.00 |    0.07 |      - |         - |          NA |
| GuidIdWrite                  |  22.43 ns | 0.479 ns |  1.148 ns |  21.93 ns |  1.09 |    0.08 |      - |         - |          NA |
|                              |           |          |           |           |       |         |        |           |             |
| IntRaw                       |  34.02 ns | 0.695 ns |  1.254 ns |  33.74 ns |  1.00 |    0.05 |      - |         - |          NA |
| IntId                        |  35.28 ns | 0.734 ns |  0.816 ns |  35.01 ns |  1.04 |    0.04 |      - |         - |          NA |
|                              |           |          |           |           |       |         |        |           |             |
| IntKeyRaw                    | 106.58 ns | 2.098 ns |  3.675 ns | 105.39 ns |  1.00 |    0.05 | 0.0185 |     232 B |        1.00 |
| IntKeyId                     | 108.67 ns | 2.181 ns |  4.202 ns | 108.38 ns |  1.02 |    0.05 | 0.0185 |     232 B |        1.00 |
|                              |           |          |           |           |       |         |        |           |             |
| IntKeyRawWrite               |  46.34 ns | 0.950 ns |  2.436 ns |  45.32 ns |  1.00 |    0.07 |      - |         - |          NA |
| IntKeyIdWrite                |  46.47 ns | 0.930 ns |  2.002 ns |  45.62 ns |  1.01 |    0.07 |      - |         - |          NA |
|                              |           |          |           |           |       |         |        |           |             |
| IntPropertyRaw               | 109.29 ns | 2.204 ns |  5.065 ns | 106.60 ns |  1.00 |    0.06 | 0.0019 |      24 B |        1.00 |
| IntPropertyId                | 114.84 ns | 2.312 ns |  4.563 ns | 113.05 ns |  1.05 |    0.06 | 0.0019 |      24 B |        1.00 |
|                              |           |          |           |           |       |         |        |           |             |
| IntPropertyRawWrite          |  53.14 ns | 1.084 ns |  2.512 ns |  52.46 ns |  1.00 |    0.07 |      - |         - |          NA |
| IntPropertyIdWrite           |  55.21 ns | 1.128 ns |  2.147 ns |  54.47 ns |  1.04 |    0.06 |      - |         - |          NA |
|                              |           |          |           |           |       |         |        |           |             |
| IntPropertyRawWriteAsString  |  59.90 ns | 1.201 ns |  1.475 ns |  59.68 ns |  1.00 |    0.03 |      - |         - |          NA |
| IntPropertyIdWriteAsString   |  66.65 ns | 1.362 ns |  3.730 ns |  65.19 ns |  1.11 |    0.07 |      - |         - |          NA |
|                              |           |          |           |           |       |         |        |           |             |
| IntRawQuoted                 |  32.71 ns | 0.666 ns |  0.818 ns |  32.41 ns |  1.00 |    0.03 |      - |         - |          NA |
| IntIdQuoted                  |  44.78 ns | 0.922 ns |  1.905 ns |  44.11 ns |  1.37 |    0.07 |      - |         - |          NA |
|                              |           |          |           |           |       |         |        |           |             |
| IntRawWrite                  |  21.91 ns | 0.468 ns |  1.209 ns |  21.45 ns |  1.00 |    0.08 |      - |         - |          NA |
| IntIdWrite                   |  23.39 ns | 0.493 ns |  1.051 ns |  22.99 ns |  1.07 |    0.07 |      - |         - |          NA |
|                              |           |          |           |           |       |         |        |           |             |
| IntRawWriteAsString          |  25.94 ns | 0.535 ns |  1.281 ns |  25.48 ns |  1.00 |    0.07 |      - |         - |          NA |
| IntIdWriteAsString           |  29.81 ns | 0.626 ns |  1.452 ns |  29.30 ns |  1.15 |    0.08 |      - |         - |          NA |
|                              |           |          |           |           |       |         |        |           |             |
| LongRaw                      |  45.91 ns | 0.931 ns |  1.177 ns |  45.58 ns |  1.00 |    0.04 |      - |         - |          NA |
| LongId                       |  49.45 ns | 1.013 ns |  2.466 ns |  48.64 ns |  1.08 |    0.06 |      - |         - |          NA |
|                              |           |          |           |           |       |         |        |           |             |
| LongPropertyRawWriteAsString |  63.73 ns | 1.229 ns |  2.216 ns |  63.23 ns |  1.00 |    0.05 |      - |         - |          NA |
| LongPropertyIdWriteAsString  |  64.40 ns | 1.255 ns |  1.541 ns |  63.87 ns |  1.01 |    0.04 |      - |         - |          NA |
|                              |           |          |           |           |       |         |        |           |             |
| LongRawQuoted                |  35.15 ns | 0.682 ns |  1.021 ns |  34.89 ns |  1.00 |    0.04 |      - |         - |          NA |
| LongIdQuoted                 |  51.08 ns | 0.981 ns |  1.819 ns |  50.58 ns |  1.45 |    0.07 |      - |         - |          NA |
|                              |           |          |           |           |       |         |        |           |             |
| LongRawWrite                 |  25.64 ns | 0.517 ns |  1.091 ns |  25.30 ns |  1.00 |    0.06 |      - |         - |          NA |
| LongIdWrite                  |  27.20 ns | 0.573 ns |  1.184 ns |  26.81 ns |  1.06 |    0.06 |      - |         - |          NA |
|                              |           |          |           |           |       |         |        |           |             |
| LongRawWriteAsString         |  27.21 ns | 0.589 ns |  1.306 ns |  26.66 ns |  1.00 |    0.07 |      - |         - |          NA |
| LongIdWriteAsString          |  29.96 ns | 0.629 ns |  1.518 ns |  29.47 ns |  1.10 |    0.07 |      - |         - |          NA |
|                              |           |          |           |           |       |         |        |           |             |
| StringRaw                    |  50.48 ns | 1.058 ns |  2.367 ns |  49.92 ns |  1.00 |    0.06 | 0.0063 |      80 B |        1.00 |
| StringId                     |  49.11 ns | 1.025 ns |  2.313 ns |  48.33 ns |  0.97 |    0.06 | 0.0063 |      80 B |        1.00 |
|                              |           |          |           |           |       |         |        |           |             |
| StringKeyRaw                 | 121.77 ns | 2.450 ns |  6.541 ns | 119.98 ns |  1.00 |    0.07 | 0.0234 |     296 B |        1.00 |
| StringKeyId                  | 147.94 ns | 2.925 ns |  7.009 ns | 146.09 ns |  1.22 |    0.08 | 0.0298 |     376 B |        1.27 |
|                              |           |          |           |           |       |         |        |           |             |
| StringKeyRawWrite            |  50.42 ns | 1.033 ns |  2.591 ns |  49.29 ns |  1.00 |    0.07 |      - |         - |          NA |
| StringKeyIdWrite             |  51.38 ns | 1.050 ns |  2.576 ns |  50.90 ns |  1.02 |    0.07 |      - |         - |          NA |
|                              |           |          |           |           |       |         |        |           |             |
| StringPropertyRaw            | 119.30 ns | 2.383 ns |  5.180 ns | 118.04 ns |  1.00 |    0.06 | 0.0088 |     112 B |        1.00 |
| StringPropertyId             | 124.57 ns | 1.776 ns |  1.661 ns | 124.48 ns |  1.05 |    0.05 | 0.0088 |     112 B |        1.00 |
|                              |           |          |           |           |       |         |        |           |             |
| StringPropertyRawWrite       |  74.00 ns | 4.901 ns | 13.581 ns |  69.03 ns |  1.03 |    0.25 |      - |         - |          NA |
| StringPropertyIdWrite        |  60.98 ns | 1.250 ns |  2.871 ns |  59.96 ns |  0.85 |    0.14 |      - |         - |          NA |
|                              |           |          |           |           |       |         |        |           |             |
| StringRawWrite               |  30.70 ns | 0.640 ns |  1.753 ns |  29.97 ns |  1.00 |    0.08 |      - |         - |          NA |
| StringIdWrite                |  27.71 ns | 0.582 ns |  1.254 ns |  27.16 ns |  0.91 |    0.06 |      - |         - |          NA |
|                              |           |          |           |           |       |         |        |           |             |
| UlidRaw                      |  41.71 ns | 0.861 ns |  2.030 ns |  41.17 ns |  1.00 |    0.07 |      - |         - |          NA |
| UlidId                       |  42.98 ns | 0.873 ns |  1.039 ns |  42.76 ns |  1.03 |    0.05 |      - |         - |          NA |
|                              |           |          |           |           |       |         |        |           |             |
| UlidRawWrite                 |  30.28 ns | 0.635 ns |  0.930 ns |  30.11 ns |  1.00 |    0.04 |      - |         - |          NA |
| UlidIdWrite                  |  31.86 ns | 0.653 ns |  1.090 ns |  31.53 ns |  1.05 |    0.05 |      - |         - |          NA |

### ParseBenchmarks

`Parse`.

| Method    | Mean       | Error     | StdDev     | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|---------- |-----------:|----------:|-----------:|-----------:|------:|--------:|----------:|------------:|
| GuidRaw   | 53.0771 ns | 7.7897 ns | 22.9682 ns | 50.1341 ns |  1.23 |    0.83 |         - |          NA |
| GuidId    | 56.6558 ns | 6.9504 ns | 20.4935 ns | 47.2506 ns |  1.31 |    0.82 |         - |          NA |
|           |            |           |            |            |       |         |           |             |
| IntRaw    | 10.6113 ns | 0.1816 ns |  0.3830 ns | 10.5111 ns |  1.00 |    0.05 |         - |          NA |
| IntId     | 10.7739 ns | 0.1974 ns |  0.2350 ns | 10.7351 ns |  1.02 |    0.04 |         - |          NA |
|           |            |           |            |            |       |         |           |             |
| LongRaw   | 24.0282 ns | 2.7699 ns |  8.1672 ns | 21.5337 ns |  1.11 |    0.51 |         - |          NA |
| LongId    | 15.2011 ns | 0.2886 ns |  0.2410 ns | 15.1871 ns |  0.70 |    0.21 |         - |          NA |
|           |            |           |            |            |       |         |           |             |
| StringRaw |  0.0195 ns | 0.0177 ns |  0.0138 ns |  0.0208 ns |     ? |       ? |         - |           ? |
| StringId  |  0.0719 ns | 0.0565 ns |  0.0501 ns |  0.0887 ns |     ? |       ? |         - |           ? |
|           |            |           |            |            |       |         |           |             |
| UlidRaw   | 13.7024 ns | 0.1362 ns |  0.1063 ns | 13.6893 ns |  1.00 |    0.01 |         - |          NA |
| UlidId    | 13.7115 ns | 0.2262 ns |  0.1889 ns | 13.6817 ns |  1.00 |    0.02 |         - |          NA |

### RelationalBenchmarks

Relational operators `<`, `<=`, `>`, `>=` (per comparison of two neighbouring array elements). Measured on .NET 11 only, with the direct `_value` comparison the generator emits for integer-backed IDs.

| Method                    | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------- |----------:|----------:|----------:|----------:|------:|--------:|----------:|------------:|
| IntRawGreaterThan         | 0.6999 ns | 0.0035 ns | 0.0029 ns | 0.6992 ns |  1.00 |    0.01 |         - |          NA |
| IntIdGreaterThan          | 0.6807 ns | 0.0034 ns | 0.0030 ns | 0.6805 ns |  0.97 |    0.01 |         - |          NA |
|                           |           |           |           |           |       |         |           |             |
| IntRawGreaterThanOrEqual  | 0.7041 ns | 0.0078 ns | 0.0073 ns | 0.7010 ns |  1.00 |    0.01 |         - |          NA |
| IntIdGreaterThanOrEqual   | 0.6857 ns | 0.0066 ns | 0.0055 ns | 0.6847 ns |  0.97 |    0.01 |         - |          NA |
|                           |           |           |           |           |       |         |           |             |
| IntRawLessThan            | 0.7229 ns | 0.0029 ns | 0.0024 ns | 0.7236 ns |  1.00 |    0.00 |         - |          NA |
| IntIdLessThan             | 0.7044 ns | 0.0134 ns | 0.0118 ns | 0.7032 ns |  0.97 |    0.02 |         - |          NA |
|                           |           |           |           |           |       |         |           |             |
| IntRawLessThanOrEqual     | 0.7115 ns | 0.0138 ns | 0.0202 ns | 0.7062 ns |  1.00 |    0.04 |         - |          NA |
| IntIdLessThanOrEqual      | 0.7029 ns | 0.0190 ns | 0.0501 ns | 0.6850 ns |  0.99 |    0.07 |         - |          NA |
|                           |           |           |           |           |       |         |           |             |
| LongRawGreaterThan        | 0.7102 ns | 0.0083 ns | 0.0070 ns | 0.7077 ns |  1.00 |    0.01 |         - |          NA |
| LongIdGreaterThan         | 0.6839 ns | 0.0065 ns | 0.0061 ns | 0.6811 ns |  0.96 |    0.01 |         - |          NA |
|                           |           |           |           |           |       |         |           |             |
| LongRawGreaterThanOrEqual | 0.7009 ns | 0.0060 ns | 0.0047 ns | 0.6996 ns |  1.00 |    0.01 |         - |          NA |
| LongIdGreaterThanOrEqual  | 0.6794 ns | 0.0035 ns | 0.0033 ns | 0.6780 ns |  0.97 |    0.01 |         - |          NA |
|                           |           |           |           |           |       |         |           |             |
| LongRawLessThan           | 0.7005 ns | 0.0032 ns | 0.0028 ns | 0.7000 ns |  1.00 |    0.01 |         - |          NA |
| LongIdLessThan            | 0.6824 ns | 0.0035 ns | 0.0031 ns | 0.6826 ns |  0.97 |    0.01 |         - |          NA |
|                           |           |           |           |           |       |         |           |             |
| LongRawLessThanOrEqual    | 0.7001 ns | 0.0028 ns | 0.0026 ns | 0.7000 ns |  1.00 |    0.01 |         - |          NA |
| LongIdLessThanOrEqual     | 0.6781 ns | 0.0023 ns | 0.0021 ns | 0.6786 ns |  0.97 |    0.00 |         - |          NA |

### IdHashBenchmarks

`GetHashCode()` and `HashSet<T>.Contains` for Guid- and Ulid-backed IDs, per operation over an array of 1024 synthetic values. Measured on .NET 11 only, with the direct `_value.GetHashCode()` the generator emits for all non-string IDs. Mean of three runs, interleaved with the previous generator output; the before and after figures are in pull request #182.

| Method          | Mean      | Ratio | Allocated |
|---------------- |----------:|------:|----------:|
| GuidRawHash     |  0.545 ns |  1.00 |         - |
| GuidIdHash      |  0.558 ns |  1.02 |         - |
| UlidRawHash     |  0.558 ns |  1.00 |         - |
| UlidIdHash      |  0.560 ns |  1.00 |         - |
| GuidRawContains |  4.751 ns |  1.00 |         - |
| GuidIdContains  |  4.650 ns |  0.98 |         - |
| UlidRawContains |  5.336 ns |  1.00 |         - |
| UlidIdContains  |  4.735 ns |  0.89 |         - |

### SpanFormatBenchmarks

`TryFormat(Span<char>)` and `TryFormat(Span<byte>)` of `int`, `long`, `Guid` and `Ulid`, raw type against generated ID, per call over an array of 1024 synthetic values into a reused buffer. The generated `TryFormat` of integers, `Guid` and `Ulid` calls the public overload of the backing type directly.

Measured on .NET 11 only, with the full default job and `DOTNET_TieredPGO=0`, two runs before (`b166dc8`) and two after (`8205226`), alternating, one process at a time. With dynamic PGO on, the `Guid` rows swap sign between builds (raw 3.55 ns / ID 2.65 ns before, raw 2.60 ns / ID 3.56 ns after, reproducible, same machine code path after the change), so those rows are not usable as a ratio. Ratio is ID to raw (before, after):

| Rows           | Before (2 runs) | After (2 runs) | Main `46c9227` (1 run) |
|--------------- |----------------:|---------------:|-----------------------:|
| GuidIdChars    | 1.13, 1.09      | 0.96, 0.96     | 0.97                   |
| GuidIdBytes    | 1.10, 1.08      | 0.97, 0.98     | 0.94                   |
| IntIdChars     | 1.00, 1.00      | 1.00, 1.00     | 1.01                   |
| IntIdBytes     | 0.99, 1.02      | 1.02, 1.02     | 1.00                   |
| LongIdChars    | 1.00, 1.03      | 1.02, 0.99     | 1.00                   |
| LongIdBytes    | 0.99, 1.00      | 1.00, 1.01     | 1.00                   |
| UlidIdChars    | 1.05, 1.08      | 1.05, 1.05     | 0.99                   |
| UlidIdBytes    | 1.05, 1.05      | 1.05, 1.04     | 1.00                   |

The `Ulid` rows were at 1.04 to 1.08 while the generated `TryFormat` went through a generic helper. It now calls the `Ulid` overloads directly and the ratio is 0.99 to 1.00 (raw 15.7 ns, ID 15.5 ns for chars; raw 15.9 ns, ID 15.9 ns for bytes).

The last column was measured once on 2026-12-09, full default job and `DOTNET_TieredPGO=0`, on commit `46c9227`; the environment is the one of the generator section below.

To reproduce:

```shell
DOTNET_TieredPGO=0 dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*SpanFormatBenchmarks*"
```

## Generator

Measured once on .NET 11 only, with the full default job, BenchmarkDotNet v0.15.8, in-process, .NET 11.0.1 (11.0.1, 11.0.126.57004), SDK 11.0.101, Intel Core Ultra 7 155H (22 logical cores), Windows 11, on 2026-12-21, at commit `66d7d91`.
One process for `GeneratorBenchmarks`, `ForeignGeneratorBenchmarks` and the earlier `BuildCostBenchmarks` run; other builds and test runs shared the machine, so read the ratios inside one run and the standard deviations before the absolute times.

To compare two builds of the generator in one run, point `IDS_BASELINE_GENERATOR` at another `NetEvolve.Ids.dll` (a build of the Roslyn 5.0 variant). The baseline is loaded into its own `AssemblyLoadContext`, and a `Generator` column (`Candidate`, `Baseline`) appears in `GeneratorBenchmarks` and `BuildCostBenchmarks`. Without the variable only `Candidate` runs. `GeneratorBenchmarks` also has a `Features` column: with `True`, every declaration has a `NormalizeInput` method, a `Validate` method and one `[IdInstance]`. The "Compare benchmarks" workflow (`.github/workflows/benchmark-compare.yml`, started manually) compares two commits on one hosted runner.

Both generators share the JIT state of the process, and BenchmarkDotNet runs `Baseline` first. `BuildCostBenchmarks` warms the JIT up once in the setup so the order barely matters (see below). For an exact allocation comparison use one process per build instead: run the benchmark for build A, then B, then A, then B again, and compare the pairs.

### GeneratorBenchmarks

50 synthetic ID declarations in one file, and in a second layout with one ID per file in a namespace with `int`, `long`, `System.Guid` and `string` backing types. Every method runs with two reference sets (`References` column): `Runtime` (the 215 trusted platform assemblies of the benchmark process) and `AspNetCore` (the same plus the ASP.NET Core shared framework, 347 references).
The incremental runs use a driver without step tracking, like a build. A second driver with step tracking is used only to print the tracked steps once in the setup.

- `ColdRun`: first run on a fresh driver, so every step is computed.
- `IncrementalRerunAfterUnrelatedEdit`: incremental run after an edit in a file without IDs.
- `IncrementalRerunAfterShift`: incremental run after a comment line was inserted above the declarations. Only the position of the declarations changes, so the generation step stays unchanged.
- `IncrementalRerunAfterUnrelatedEditPerFileLayout`: like `IncrementalRerunAfterUnrelatedEdit`, on the one-ID-per-file layout.
- `IncrementalRerunAfterAssemblyAttributeShift`: the same 50 IDs with `[assembly: IdSupportTypeConverter]` in the second file, incremental run after a comment line was inserted above the attribute. Only the position of the attribute changes, so the resolved models of the IDs stay cached.

| Method                                          | References | Generator | Mean      | Error     | StdDev    | Allocated  |
|------------------------------------------------ |----------- |---------- |----------:|----------:|----------:|-----------:|
| ColdRun                                         | Runtime    | Candidate | 11.365 ms | 0.7454 ms | 2.1863 ms |  5983.6 KB |
| IncrementalRerunAfterUnrelatedEdit              | Runtime    | Candidate |  2.966 ms | 0.1321 ms | 0.3616 ms |  402.87 KB |
| IncrementalRerunAfterShift                      | Runtime    | Candidate |  3.286 ms | 0.1753 ms | 0.4859 ms |  405.44 KB |
| IncrementalRerunAfterAssemblyAttributeShift     | Runtime    | Candidate |  7.916 ms | 0.6420 ms | 1.8931 ms |   544.5 KB |
| IncrementalRerunAfterUnrelatedEditPerFileLayout | Runtime    | Candidate |  8.513 ms | 0.5969 ms | 1.7600 ms |  636.71 KB |
| ColdRun                                         | AspNetCore | Candidate | 17.592 ms | 0.9695 ms | 2.8585 ms | 6000.68 KB |
| IncrementalRerunAfterUnrelatedEdit              | AspNetCore | Candidate |  4.696 ms | 0.2310 ms | 0.6517 ms |  419.16 KB |
| IncrementalRerunAfterShift                      | AspNetCore | Candidate |  4.929 ms | 0.3652 ms | 1.0536 ms |  423.03 KB |
| IncrementalRerunAfterAssemblyAttributeShift     | AspNetCore | Candidate |  5.791 ms | 0.2428 ms | 0.6810 ms |  561.25 KB |
| IncrementalRerunAfterUnrelatedEditPerFileLayout | AspNetCore | Candidate |  6.404 ms | 0.4085 ms | 1.1916 ms |  679.61 KB |

For comparison, the same incremental rows with the previous benchmark (the tracking driver for the timed runs, same generator, same session, same machine state): `Runtime` 16.4 ms / 678 KB (unrelated edit) and 13.0 ms / 714 KB (shift), `AspNetCore` 6.6 ms / 696 KB and 13.2 ms / 732 KB. Tracking the steps costs about 30 % of the allocation and, on this machine, a multiple of the time.

### ForeignGeneratorBenchmarks

An assembly that requests three integrations (`EntityFramework`, `SystemTextJson`, `Dapper`) for each of 100 IDs of a domain assembly, 300 `[assembly: IdSupport...<T>]` requests. The domain assembly is built in the setup with the generator under test and added as the last of all references (218 together), so the accessibility checks of the generator look through every other reference first. No local ID is declared.

- `ColdRun`: first run on a fresh driver, so every step is computed.
- `IncrementalRerunAfterUnrelatedEdit`: incremental run after an edit in a file without requests. The requests are read from the compilation again on every edit, so this is the cost per keystroke of an assembly that uses IDs of another assembly.
- `IncrementalRerunAfterRequestShift`: incremental run after a comment line was inserted above the requests. Only the position of the requests changes, so the foreign models stay cached.

| Method                             | Generator | Mean      | Error     | StdDev   | Allocated |
|----------------------------------- |---------- |----------:|----------:|---------:|----------:|
| ColdRun                            | Candidate | 13.497 ms | 0.4884 ms | 1.393 ms |    2.5 MB |
| IncrementalRerunAfterUnrelatedEdit | Candidate | 10.502 ms | 0.4971 ms | 1.434 ms |   1.33 MB |
| IncrementalRerunAfterRequestShift  | Candidate |  6.158 ms | 0.6593 ms | 1.944 ms |   1.38 MB |

### EfCoreQueryAnalyzerBenchmarks

The action of the NEID0011 analyzer, one call for each of the invocations of a source with 30 classes of 10 methods each. `IDS_BASELINE_GENERATOR` adds a second build of `NetEvolve.Ids.dll` to compare with, as for the generator benchmarks.
Figures: see the pull request that added it.

## Build cost (BuildCostBenchmarks)

Measured with the full default job, BenchmarkDotNet v0.15.8, in-process, .NET 11.0.1 (11.0.1, 11.0.126.57004), SDK 11.0.101, AMD EPYC 7763 (4 logical cores), Ubuntu 26.04.1 on a GitHub-hosted runner, on 2026-12-24, at commit `dafb865`.
The rows are those of the current generator from a run of the "Compare benchmarks" workflow.
`BuildCostBenchmarks` generates 50 synthetic IDs (`int`, `long`, `System.Guid`, `string` in turn) in several named configurations. The `Emit*` methods parse the generated source text again, as the compiler does in a build, and emit single-threaded (`concurrentBuild: false`), so the time adds up on a loaded machine. `Ratio` is against `EmitCoreOnly` and `GeneratorRunCoreOnly` respectively.

- `GeneratorRunCoreOnly`: first generator run on a fresh driver with `[assembly: IdAutoGeneration(false)]`, the core only.
- `GeneratorRunAuto`: the same with the integrations detected from the references.
- `EmitNone`: parse and emit of the IDs without generated code, the floor.
- `EmitCoreOnly`: the core only (baseline).
- `EmitEntityFramework`, `EmitSystemTextJson`, `EmitTypeConverter`: the core plus that one integration (`[assembly: IdSupport...]`).
- `EmitAuto`: the default, all detected integrations except the opt-in ones (TypeConverter, Newtonsoft.Json).

Only integrations whose library the benchmark process references can be generated, so the other integrations have no row.

| Method               | Mean       | Error     | StdDev    | Ratio | Allocated   | Alloc Ratio |
|--------------------- |-----------:|----------:|----------:|------:|------------:|------------:|
| EmitNone             |   1.231 ms | 0.0105 ms | 0.0093 ms | 0.005 |   709.11 KB |        0.03 |
| EmitCoreOnly         | 226.875 ms | 0.7170 ms | 0.6356 ms | 1.000 | 27635.97 KB |        1.00 |
| EmitEntityFramework  | 301.722 ms | 1.2337 ms | 1.1540 ms | 1.330 | 39060.89 KB |        1.41 |
| EmitSystemTextJson   | 360.788 ms | 4.7353 ms | 4.1977 ms | 1.590 | 47980.52 KB |        1.74 |
| EmitTypeConverter    | 309.027 ms | 2.5661 ms | 2.4004 ms | 1.362 | 36968.25 KB |        1.34 |
| EmitAuto             | 435.459 ms | 2.3009 ms | 2.0397 ms | 1.919 | 59138.64 KB |        2.14 |
|                      |            |           |           |       |             |             |
| GeneratorRunCoreOnly |   3.929 ms | 0.0524 ms | 0.0464 ms |  1.00 |  2935.51 KB |        1.00 |
| GeneratorRunAuto     |   4.589 ms | 0.0460 ms | 0.0408 ms |  1.17 |  5209.02 KB |        1.77 |

A single integration adds 34-74 % allocation to the emit of the core, the default configuration 114 %. The standard deviation of the `Emit*` rows is up to 1 % of the mean.

Run order: the same run also measured this build in the other role order. Between the two, the times differ by up to 1.2 % and the allocation by up to 0.3 %.

Generated source (printed by the benchmark setup):

| Configuration   | Generated trees | Generated source (characters) |
|-----------------|----------------:|------------------------------:|
| None            | 0               | 0                             |
| CoreOnly        | 51              | 257,295                       |
| EntityFramework | 52              | 331,892                       |
| SystemTextJson  | 53              | 391,572                       |
| TypeConverter   | 51              | 359,658                       |
| Auto            | 55              | 473,197                       |

To reproduce:

```shell
dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*GeneratorBenchmarks*"
dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*ForeignGeneratorBenchmarks*"
dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*BuildCostBenchmarks*"
```

### Cost of normalization, validation and pre-set instances

Commit `dafb865` against `837efaf` (before the three features), both generators in one process, run twice with swapped roles, on GitHub-hosted runners (2026-12-24). Each figure is the newer generator against the older one; two values are the two runs.

IDs that use none of the features, 50 IDs (`BuildCostBenchmarks`):

| Method | Time | Allocated |
|---|---:|---:|
| `GeneratorRunCoreOnly` | +4.9 % / +1.7 % | +0.9 % |
| `GeneratorRunAuto` | +2.1 % / +2.9 % (about 0.1 ms) | +0.6 % |
| `EmitAuto` | +0.6 % / +0.2 % | +0.3 % / +0.2 % |

IDs that use all three, 50 IDs with `NormalizeInput`, `Validate` and one `[IdInstance]` each (`GeneratorBenchmarks`, `Runtime` references, current generator, without features → with features)[^features]:

| Method | Time | Allocated |
|---|---:|---:|
| `ColdRun` | 3.1 ms → 4.8 / 4.7 ms | 5.0 MB → 6.6 MB |
| `IncrementalRerunAfterUnrelatedEdit` | 0.85 / 0.83 ms → 2.0 / 2.1 ms | 353 KB → 748 / 747 KB |

The features are not free for an ID that declares them: the first run takes about 1.5 times as long, a re-run after an edit about 2.4 times.

[^features]: The declarations with features are also more source code, so part of the difference is not the generator's own work. The older generator, which ignores the methods and does not know the attribute, takes 4.5 / 4.4 ms (cold) and 2.2 ms (re-run) on the same source; against that, the current generator takes 6 % / 8 % longer and allocates 24 % more in the cold run.

### AllIntegrationsEmitBenchmarks

`Emit` parses and emits, single-threaded like `BuildCostBenchmarks`, the generated code of 100 IDs (`int`, `long`, `System.Guid`, `string` in turn, in a namespace) with every integration: all integration libraries referenced and `[assembly: IdSupportTypeConverter]`. The benchmark process does not reference all of these libraries, so `IDS_INTEGRATION_LIBRARIES` must name a folder that holds them, for example the output of `NetEvolve.Ids.Tests.Integration` for the same target framework. The ASP.NET Core shared framework is added for the OpenAPI libraries. With `IDS_BASELINE_GENERATOR` set as well, the `Generator` column compares two builds of the generator. Not measured yet, so there is no table.

```shell
dotnet build -c Release tests/NetEvolve.Ids.Tests.Integration -f net11.0
IDS_INTEGRATION_LIBRARIES=tests/NetEvolve.Ids.Tests.Integration/bin/Release/net11.0 \
  dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*AllIntegrationsEmitBenchmarks*"
```

### TypeLookupBenchmarks

The `GetRawType` lookup of the generated OpenAPI extensions, with 10 and 1000 IDs, as a hit on the ID that sorts last and as a miss.
The benchmark runs the generator on synthetic IDs and compiles the lookup of the generated source, so it measures what the generator emits.
Run on a .NET 11 pre-release build (before the released 11.0.1), in-process, on the shared Linux machine of the original runs; not measured again, because the before column needs the earlier generator. Before: one `if` block per ID; after: one static `Dictionary<Type, Type>`.

| Count | Lookup | Before | After |
|------:|--------|-------:|------:|
| 10    | hit    | 84.25 ns | 42.43 ns |
| 10    | miss   | 57.86 ns | 43.88 ns |
| 1000  | hit    | 27,187.96 ns | 45.40 ns |
| 1000  | miss   | 20,205.34 ns | 17.04 ns |

The generated OpenAPI file has 164 lines for 10 IDs before and 125 after, and 5114 lines for 1000 IDs before and 1115 after.

To reproduce:

```shell
dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*TypeLookupBenchmarks*"
```

### SerilogBenchmarks

The cost of the generated `Destructure{Assembly}Ids` registration for one log call to a no-op sink, with 1, 10 and 50 registered IDs: `{@Plain}` for an object without any ID, `PlainUnregistered` for the same object through a logger without the registration, and `{@Order}` for an object with two ID properties.
The benchmark runs the generator on synthetic IDs and compiles the registration of the generated source, so it measures what the generator emits.
Run on a .NET 11 pre-release build (before the released 11.0.1), in-process, on a shared machine whose load changed between runs (standard deviations up to 30 %), so read the ratio inside one run, not across runs. Before: one `ByTransforming<TId>` per ID (`71beeb5`); after: one policy with a static `Dictionary<Type, Func<object, object?>>` (`4de2add`). Allocated is unchanged: 616 B for `Plain`, 760 B for `Order`.

| Count | Method            | Before   | After (run 1) | After (run 2) |
|------:|-------------------|---------:|--------------:|--------------:|
| 1     | Plain             | 436.0 ns | 881.8 ns      | 540.9 ns      |
| 1     | PlainUnregistered | 458.6 ns | 731.4 ns      | 519.3 ns      |
| 1     | Order             | 710.5 ns | 1,588.0 ns    | 847.9 ns      |
| 10    | Plain             | 527.2 ns | 532.2 ns      | 555.9 ns      |
| 10    | PlainUnregistered | 788.0 ns | 473.1 ns      | 524.2 ns      |
| 10    | Order             | 1,133.1 ns | 758.8 ns    | 1,818.2 ns    |
| 50    | Plain             | 767.3 ns | 500.8 ns      | 1,143.5 ns    |
| 50    | PlainUnregistered | 502.7 ns | 478.3 ns      | 1,080.0 ns    |
| 50    | Order             | 1,110.4 ns | 790.5 ns    | 1,715.5 ns    |

At 50 IDs, `Plain` over `PlainUnregistered` is 1.53 before and 1.05 / 1.06 after. `Order` at 50 IDs is 29 % lower in run 1 and higher in run 2, which the load of the machine explains; no run supports a 50 % reduction.
The generated registration grows from 26, 35 and 75 lines (1, 10, 50 IDs) to 53, 62 and 102 lines: the policy is a fixed cost of 27 lines, each ID still costs one line.

To reproduce:

```shell
dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*SerilogBenchmarks*"
```

### HookBenchmarks

An ID with a `NormalizeInput` method next to the same ID without one, whose generated code is the same as before the hooks: creation, parsing, System.Text.Json and the read of the Entity Framework Core converter. The hook returns its input.

```shell
dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*HookBenchmarks*"
```

### InstanceBenchmarks

Reading a pre-set instance of an `int` and a `Guid` ID next to `Empty` and to a static field that holds the same value. Each method compares the value it reads with a field of the benchmark.

```shell
dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*InstanceBenchmarks*"
```

## Comparison with StronglyTypedId and Vogen

The benchmark classes with the prefix `Comparison` measure NetEvolve.Ids side by side with [StronglyTypedId](https://github.com/andrewlock/StronglyTypedId) and [Vogen](https://github.com/SteveDunn/Vogen) against the raw value. The figures, the versions and the way every library is declared are in [comparison.md](comparison.md). One filter runs exactly these classes:

```shell
dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*Comparison*"
```

The classes are `ComparisonEqualityBenchmarks`, `ComparisonHashCodeBenchmarks`, `ComparisonDictionaryLookupBenchmarks`, `ComparisonSpanFormatBenchmarks`, `ComparisonParseBenchmarks`, `ComparisonJsonBenchmarks`, `ComparisonEfCoreBenchmarks`, `ComparisonHookBenchmarks`, `ComparisonHookEfCoreBenchmarks` and `ComparisonBuildCostBenchmarks`. The two `Hook` classes compare IDs that normalize and validate their value with Vogen.
