# Benchmarks

Each operation is measured for the generated ID against the raw backing type (`Raw` rows are the baseline, `Ratio` is ID divided by raw).
The benchmarks live in `benchmarks/NetEvolve.Ids.Benchmarks`. The full (not short) default job was run once on .NET 10 and once on .NET 11.

## Environment

- BenchmarkDotNet v0.15.8, in-process toolchain
- Linux Debian GNU/Linux 13 (trixie)
- Intel Core i7-7567U CPU (Kaby Lake), 1 CPU, 4 logical and 2 physical cores
- .NET SDK 11.0.100
- Run 1: runtime .NET 10.0.15 (X64 RyuJIT x86-64-v3), built for `net10.0`
- Run 2: runtime .NET 11.0.0 (X64 RyuJIT x86-64-v3), built for `net11.0`
- Re-measured tables (`DictionaryLookupBenchmarks`, `EqualityBenchmarks`, `HashCodeBenchmarks`, `JsonBenchmarks`, see the run record below): runtime .NET 10.0.14 (10.0.14, 10.0.1426.52326) and .NET 11.0.0 (11.0.0-rc.2.26504.105, 11.0.26.50505), both X64 RyuJIT x86-64-v3, SDK 11.0.100-rc.2.26504.105, Intel Core i7-7567U (Kaby Lake)

Both runs were done on a shared developer machine, so single rows carry noise. Rows with a large `Error` or `RatioSD`
(for example the `Guid` rows of the dictionary lookup and format benchmarks) should not be read as a real difference.
The two runs were not taken under identical machine conditions (BenchmarkDotNet reported a different CPU frequency header
for the second run), so compare ratios within a run, not absolute times across runs.
Accepted differences are explained in the README: [query performance](../README.md#query-performance-ef-core), [change tracking performance](../README.md#change-tracking-performance-ef-core),
[serialization performance](../README.md#serialization-performance-systemtextjson), [dictionary keys](../README.md#dictionary-keys-string) and [parse performance](../README.md#parse-performance-guid).

To reproduce:

```shell
dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net10.0 -- --filter "*"
dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*"
```

The `String` and `Ulid` rows were added together with a fresh run of the dictionary lookup, EF Core, equality, format,
hash code, JSON and parse benchmarks; the dictionary lookup, equality, hash code and JSON tables were measured again in the run record below (`EfCoreChangeDetectionBenchmarks`, `RelationalBenchmarks` and the sections below were not re-run).
That run used the .NET SDK 11.0.100-rc.2 build on .NET 11.0.0-rc.2 and .NET 10.0.14 (X64 RyuJIT x86-64-v3), in-process, on the same shared machine.
Four things to read with care:

- `DictionaryLookupBenchmarks` `StringId` takes about 1.7 times as long as `StringRaw` (37.7 ns against 22.4 ns on .NET 11 in the re-measured run, no allocation). That difference is accepted, see [dictionary keys](../README.md#dictionary-keys-string).
- A string has nothing to parse and nothing to format: `ParseBenchmarks` and `FormatBenchmarks` return the string itself on both sides, so the `String` rows measure the null check and the call, not work. They sit at the resolution limit of the harness, like the equality and hash code rows of `Ulid`.
- The `String` rows of `EqualityBenchmarks` and `HashCodeBenchmarks` compare a distinct string instance, so the characters are compared and hashed. In the re-measured run both are at 1.00 +/- 0.04 on both runtimes.
- The raw `Ulid` of `EfCoreBenchmarks` is mapped to the same 16 bytes as the generated converter, because EF Core has no mapping for it.

## Re-measured run record

The `DictionaryLookupBenchmarks`, `EqualityBenchmarks`, `HashCodeBenchmarks` and `JsonBenchmarks` tables below were measured again on 2026-12-08, full default job, in-process, on the benchmark sources of commit `4f862bf` (branch `test/reliable-runtime-benchmarks`, based on `97dbc6e`), one process at a time on a machine with no other benchmark running.
The one-minute load average read from `/proc/loadavg` at the start and the end of each process was 0.93 / 1.00 (.NET 10), 0.98 / 1.14 (.NET 11), 1.00 / 1.02 (.NET 10, `DOTNET_TieredPGO=0`) and 0.97 / 1.03 (.NET 11, `DOTNET_TieredPGO=0`); the load never fell below 0.9, so the machine was not idle and absolute times are only comparable inside one run.
The .NET 10 runs started the `net10.0` build with the `/usr/bin/dotnet` runtime (the 10.0 SDK cannot evaluate the multi-targeted project), the .NET 11 runs used the .NET 11 SDK from `~/.dotnet`.
The tables of the other benchmark classes were not re-run.

All operations are measured per operation: the equality, hash code and dictionary lookup rows iterate over arrays (`OperationsPerInvoke`), so the JIT cannot fold the operands and the numbers are no longer at the resolution limit of the harness. Every row has a ratio and a standard deviation below 5 % of the mean.
Two rows are not within 1.00 +/- 0.03: `GuidId` equality is 1.05 on .NET 11 (1.00 on .NET 10) and `UlidId` equality is 1.05 on .NET 10 (0.97 on .NET 11), a difference of 0.02 to 0.04 ns per comparison.
`DictionaryLookupBenchmarks` `StringId` takes 1.68 to 1.72 times as long as `StringRaw`; `StringIdByValue` (the raw string as key) is at 1.00. That difference is accepted, see [dictionary keys](../README.md#dictionary-keys-string).
The `String` read of `JsonBenchmarks` allocates the 80 B of the string itself on both sides; as a dictionary key the generated `StringId` allocates 376 B against 296 B for the raw string (ratio 1.16): the extra 80 B is a second string of the key, see [serialization performance](../README.md#serialization-performance-systemtextjson).

### Second run with `DOTNET_TieredPGO=0` (string categories)

The `String` rows may depend on tiered profile-guided optimization, so they are measured a second time with it disabled:

```shell
DOTNET_TieredPGO=0 dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*EqualityBenchmarks*" "*HashCodeBenchmarks*" "*DictionaryLookupBenchmarks*" "*JsonBenchmarks*" --anyCategories String StringWrite
```

| Benchmark | Method | .NET 10 PGO on | .NET 10 PGO off | .NET 11 PGO on | .NET 11 PGO off |
|-----------|--------|---------------:|----------------:|---------------:|----------------:|
| DictionaryLookup | StringRaw | 22.44 ns | 26.59 ns | 22.43 ns | 27.81 ns |
| DictionaryLookup | StringId | 38.57 ns (1.72) | 37.98 ns (1.43) | 37.74 ns (1.68) | 38.47 ns (1.38) |
| DictionaryLookup | StringIdByValue | 22.37 ns (1.00) | 26.94 ns (1.01) | 22.34 ns (1.00) | 27.57 ns (0.99) |
| Equality | StringRaw | 3.90 ns | 4.01 ns | 3.71 ns | 4.04 ns |
| Equality | StringId | 3.88 ns (0.99) | 4.09 ns (1.02) | 3.74 ns (1.01) | 4.54 ns (1.12) |
| HashCode | StringRaw | 20.44 ns | 20.54 ns | 20.66 ns | 20.50 ns |
| HashCode | StringId | 20.68 ns (1.01) | 20.67 ns (1.01) | 20.64 ns (1.00) | 20.73 ns (1.01) |
| Json read | StringRaw | 84.37 ns | 98.34 ns | 84.78 ns | 101.25 ns |
| Json read | StringId | 84.87 ns (1.01) | 104.61 ns (1.06) | 87.76 ns (1.04) | 110.60 ns (1.09) |
| Json write | StringRaw | 58.65 ns | 67.34 ns | 50.64 ns | 60.66 ns |
| Json write | StringId | 54.14 ns (0.92) | 72.13 ns (1.07) | 49.49 ns (0.98) | 65.58 ns (1.08) |

The ratio in parentheses is `StringId` over `StringRaw` of the same column. Without PGO the raw string is 15 to 25 % slower in the dictionary lookup and the JSON rows, so the `StringId` / `StringRaw` ratio of the lookup drops from about 1.7 to about 1.4 while the absolute time of `StringId` stays at about 38 ns: read the ratio of the string categories together with this table.

## .NET 10

### DictionaryLookupBenchmarks

Dictionary lookup by key. Every row looks up all 1000 keys of the table in a fixed shuffled order; string keys are distinct instances of the stored keys. One operation is one lookup (`OperationsPerInvoke = 1000`).

| Method          | Mean      | Error     | StdDev    | Ratio | Allocated | Alloc Ratio |
|---------------- |----------:|----------:|----------:|------:|----------:|------------:|
| GuidRaw         |  4.338 ns | 0.0228 ns | 0.0213 ns |  1.00 |         - |          NA |
| GuidId          |  4.469 ns | 0.0399 ns | 0.0354 ns |  1.03 |         - |          NA |
|                 |           |           |           |       |           |             |
| IntRaw          |  2.810 ns | 0.0247 ns | 0.0219 ns |  1.00 |         - |          NA |
| IntId           |  2.799 ns | 0.0062 ns | 0.0052 ns |  1.00 |         - |          NA |
|                 |           |           |           |       |           |             |
| LongRaw         |  2.960 ns | 0.0136 ns | 0.0114 ns |  1.00 |         - |          NA |
| LongId          |  2.974 ns | 0.0094 ns | 0.0079 ns |  1.00 |         - |          NA |
|                 |           |           |           |       |           |             |
| StringRaw       | 22.437 ns | 0.1430 ns | 0.1268 ns |  1.00 |         - |          NA |
| StringId        | 38.572 ns | 0.0951 ns | 0.0890 ns |  1.72 |         - |          NA |
| StringIdByValue | 22.370 ns | 0.1504 ns | 0.1333 ns |  1.00 |         - |          NA |
|                 |           |           |           |       |           |             |
| UlidRaw         |  4.435 ns | 0.0175 ns | 0.0155 ns |  1.00 |         - |          NA |
| UlidId          |  4.450 ns | 0.0344 ns | 0.0322 ns |  1.00 |         - |          NA |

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
| GuidRaw   | 0.7040 ns | 0.0015 ns | 0.0012 ns |  1.00 |         - |          NA |
| GuidId    | 0.7065 ns | 0.0018 ns | 0.0015 ns |  1.00 |         - |          NA |
|           |           |           |           |       |           |             |
| IntRaw    | 0.5164 ns | 0.0022 ns | 0.0020 ns |  1.00 |         - |          NA |
| IntId     | 0.5205 ns | 0.0019 ns | 0.0017 ns |  1.01 |         - |          NA |
|           |           |           |           |       |           |             |
| LongRaw   | 0.5148 ns | 0.0017 ns | 0.0014 ns |  1.00 |         - |          NA |
| LongId    | 0.5161 ns | 0.0012 ns | 0.0011 ns |  1.00 |         - |          NA |
|           |           |           |           |       |           |             |
| StringRaw | 3.9013 ns | 0.0431 ns | 0.0360 ns |  1.00 |         - |          NA |
| StringId  | 3.8778 ns | 0.0192 ns | 0.0180 ns |  0.99 |         - |          NA |
|           |           |           |           |       |           |             |
| UlidRaw   | 0.6753 ns | 0.0024 ns | 0.0021 ns |  1.00 |         - |          NA |
| UlidId    | 0.7095 ns | 0.0012 ns | 0.0010 ns |  1.05 |         - |          NA |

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
| GuidRaw   |  0.5324 ns | 0.0012 ns | 0.0010 ns |  1.00 |         - |          NA |
| GuidId    |  0.5319 ns | 0.0009 ns | 0.0008 ns |  1.00 |         - |          NA |
|           |            |           |           |       |           |             |
| IntRaw    |  0.3169 ns | 0.0011 ns | 0.0010 ns |  1.00 |         - |          NA |
| IntId     |  0.3160 ns | 0.0007 ns | 0.0006 ns |  1.00 |         - |          NA |
|           |            |           |           |       |           |             |
| LongRaw   |  0.5103 ns | 0.0014 ns | 0.0013 ns |  1.00 |         - |          NA |
| LongId    |  0.5103 ns | 0.0015 ns | 0.0012 ns |  1.00 |         - |          NA |
|           |            |           |           |       |           |             |
| StringRaw | 20.4356 ns | 0.0375 ns | 0.0313 ns |  1.00 |         - |          NA |
| StringId  | 20.6762 ns | 0.0386 ns | 0.0322 ns |  1.01 |         - |          NA |
|           |            |           |           |       |           |             |
| UlidRaw   |  0.5321 ns | 0.0015 ns | 0.0014 ns |  1.00 |         - |          NA |
| UlidId    |  0.5328 ns | 0.0025 ns | 0.0022 ns |  1.00 |         - |          NA |

### JsonBenchmarks

System.Text.Json, read and write measured separately. `Int`, `Long`, `Guid`, `Ulid`, `String` read prepared bytes; the `Write` categories serialize into a reused buffer and a reused `Utf8JsonWriter`, so they show the allocation of the converter alone (0 B everywhere). `Property` is the value as a property of an object, `Key` is the value as a dictionary key, `Quoted` reads a number from a JSON string (`JsonSerializerDefaults.Web`).

| Method                 | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------- |----------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| GuidRaw                |  82.15 ns | 0.714 ns | 0.596 ns |  1.00 |    0.01 |      - |         - |          NA |
| GuidId                 |  87.26 ns | 1.033 ns | 0.863 ns |  1.06 |    0.01 |      - |         - |          NA |
|                        |           |          |          |       |         |        |           |             |
| GuidKeyRaw             | 237.47 ns | 2.165 ns | 1.919 ns |  1.00 |    0.01 | 0.1564 |     328 B |        1.00 |
| GuidKeyId              | 236.17 ns | 2.072 ns | 1.837 ns |  0.99 |    0.01 | 0.1564 |     328 B |        1.00 |
|                        |           |          |          |       |         |        |           |             |
| GuidKeyRawWrite        |  77.13 ns | 0.857 ns | 0.759 ns |  1.00 |    0.01 |      - |         - |          NA |
| GuidKeyIdWrite         |  80.87 ns | 1.313 ns | 1.228 ns |  1.05 |    0.02 |      - |         - |          NA |
|                        |           |          |          |       |         |        |           |             |
| GuidPropertyRaw        | 212.25 ns | 1.897 ns | 1.681 ns |  1.00 |    0.01 | 0.0191 |      40 B |        1.00 |
| GuidPropertyId         | 223.12 ns | 1.530 ns | 1.357 ns |  1.05 |    0.01 | 0.0191 |      40 B |        1.00 |
|                        |           |          |          |       |         |        |           |             |
| GuidPropertyRawWrite   |  97.33 ns | 0.705 ns | 0.625 ns |  1.00 |    0.01 |      - |         - |          NA |
| GuidPropertyIdWrite    |  98.61 ns | 1.002 ns | 0.836 ns |  1.01 |    0.01 |      - |         - |          NA |
|                        |           |          |          |       |         |        |           |             |
| GuidRawWrite           |  37.65 ns | 0.490 ns | 0.459 ns |  1.00 |    0.02 |      - |         - |          NA |
| GuidIdWrite            |  38.56 ns | 0.214 ns | 0.167 ns |  1.02 |    0.01 |      - |         - |          NA |
|                        |           |          |          |       |         |        |           |             |
| IntRaw                 |  58.77 ns | 0.389 ns | 0.304 ns |  1.00 |    0.01 |      - |         - |          NA |
| IntId                  |  62.49 ns | 0.498 ns | 0.442 ns |  1.06 |    0.01 |      - |         - |          NA |
|                        |           |          |          |       |         |        |           |             |
| IntKeyRaw              | 182.69 ns | 1.438 ns | 1.274 ns |  1.00 |    0.01 | 0.1109 |     232 B |        1.00 |
| IntKeyId               | 188.42 ns | 2.174 ns | 1.927 ns |  1.03 |    0.01 | 0.1109 |     232 B |        1.00 |
|                        |           |          |          |       |         |        |           |             |
| IntKeyRawWrite         |  83.00 ns | 1.090 ns | 0.966 ns |  1.00 |    0.02 |      - |         - |          NA |
| IntKeyIdWrite          |  84.03 ns | 0.330 ns | 0.258 ns |  1.01 |    0.01 |      - |         - |          NA |
|                        |           |          |          |       |         |        |           |             |
| IntPropertyRaw         | 189.35 ns | 2.875 ns | 2.548 ns |  1.00 |    0.02 | 0.0114 |      24 B |        1.00 |
| IntPropertyId          | 194.06 ns | 1.886 ns | 1.672 ns |  1.03 |    0.02 | 0.0114 |      24 B |        1.00 |
|                        |           |          |          |       |         |        |           |             |
| IntPropertyRawWrite    |  92.75 ns | 0.672 ns | 0.561 ns |  1.00 |    0.01 |      - |         - |          NA |
| IntPropertyIdWrite     | 101.76 ns | 1.705 ns | 1.512 ns |  1.10 |    0.02 |      - |         - |          NA |
|                        |           |          |          |       |         |        |           |             |
| IntRawQuoted           |  69.24 ns | 0.400 ns | 0.334 ns |  1.00 |    0.01 |      - |         - |          NA |
| IntIdQuoted            |  75.16 ns | 0.788 ns | 0.698 ns |  1.09 |    0.01 |      - |         - |          NA |
|                        |           |          |          |       |         |        |           |             |
| IntRawWrite            |  36.43 ns | 0.597 ns | 0.559 ns |  1.00 |    0.02 |      - |         - |          NA |
| IntIdWrite             |  38.06 ns | 0.722 ns | 0.640 ns |  1.04 |    0.02 |      - |         - |          NA |
|                        |           |          |          |       |         |        |           |             |
| LongRaw                |  75.59 ns | 0.410 ns | 0.363 ns |  1.00 |    0.01 |      - |         - |          NA |
| LongId                 |  80.20 ns | 0.663 ns | 0.588 ns |  1.06 |    0.01 |      - |         - |          NA |
|                        |           |          |          |       |         |        |           |             |
| LongRawQuoted          |  57.98 ns | 0.779 ns | 0.691 ns |  1.00 |    0.02 |      - |         - |          NA |
| LongIdQuoted           |  71.97 ns | 0.720 ns | 0.673 ns |  1.24 |    0.02 |      - |         - |          NA |
|                        |           |          |          |       |         |        |           |             |
| LongRawWrite           |  41.09 ns | 0.410 ns | 0.363 ns |  1.00 |    0.01 |      - |         - |          NA |
| LongIdWrite            |  43.05 ns | 0.594 ns | 0.556 ns |  1.05 |    0.02 |      - |         - |          NA |
|                        |           |          |          |       |         |        |           |             |
| StringRaw              |  84.37 ns | 0.580 ns | 0.514 ns |  1.00 |    0.01 | 0.0381 |      80 B |        1.00 |
| StringId               |  84.87 ns | 0.371 ns | 0.329 ns |  1.01 |    0.01 | 0.0381 |      80 B |        1.00 |
|                        |           |          |          |       |         |        |           |             |
| StringKeyRaw           | 210.98 ns | 1.547 ns | 1.292 ns |  1.00 |    0.01 | 0.1414 |     296 B |        1.00 |
| StringKeyId            | 243.77 ns | 2.201 ns | 2.059 ns |  1.16 |    0.01 | 0.1798 |     376 B |        1.27 |
|                        |           |          |          |       |         |        |           |             |
| StringKeyRawWrite      |  97.83 ns | 0.867 ns | 0.769 ns |  1.00 |    0.01 |      - |         - |          NA |
| StringKeyIdWrite       |  99.59 ns | 1.277 ns | 1.132 ns |  1.02 |    0.01 |      - |         - |          NA |
|                        |           |          |          |       |         |        |           |             |
| StringPropertyRaw      | 212.02 ns | 2.229 ns | 2.085 ns |  1.00 |    0.01 | 0.0534 |     112 B |        1.00 |
| StringPropertyId       | 219.42 ns | 2.092 ns | 1.854 ns |  1.03 |    0.01 | 0.0534 |     112 B |        1.00 |
|                        |           |          |          |       |         |        |           |             |
| StringPropertyRawWrite | 119.17 ns | 0.438 ns | 0.366 ns |  1.00 |    0.00 |      - |         - |          NA |
| StringPropertyIdWrite  | 114.33 ns | 0.989 ns | 0.876 ns |  0.96 |    0.01 |      - |         - |          NA |
|                        |           |          |          |       |         |        |           |             |
| StringRawWrite         |  58.65 ns | 1.049 ns | 0.930 ns |  1.00 |    0.02 |      - |         - |          NA |
| StringIdWrite          |  54.14 ns | 0.504 ns | 0.472 ns |  0.92 |    0.02 |      - |         - |          NA |
|                        |           |          |          |       |         |        |           |             |
| UlidRaw                |  66.01 ns | 1.030 ns | 0.963 ns |  1.00 |    0.02 |      - |         - |          NA |
| UlidId                 |  67.07 ns | 0.261 ns | 0.218 ns |  1.02 |    0.01 |      - |         - |          NA |
|                        |           |          |          |       |         |        |           |             |
| UlidRawWrite           |  53.50 ns | 0.539 ns | 0.505 ns |  1.00 |    0.01 |      - |         - |          NA |
| UlidIdWrite            |  56.08 ns | 0.942 ns | 0.882 ns |  1.05 |    0.02 |      - |         - |          NA |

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
| GuidRaw         |  4.373 ns | 0.0584 ns | 0.0546 ns |  1.00 |    0.02 |         - |          NA |
| GuidId          |  4.233 ns | 0.0346 ns | 0.0307 ns |  0.97 |    0.01 |         - |          NA |
|                 |           |           |           |       |         |           |             |
| IntRaw          |  3.312 ns | 0.0128 ns | 0.0100 ns |  1.00 |    0.00 |         - |          NA |
| IntId           |  3.313 ns | 0.0084 ns | 0.0079 ns |  1.00 |    0.00 |         - |          NA |
|                 |           |           |           |       |         |           |             |
| LongRaw         |  3.572 ns | 0.0059 ns | 0.0055 ns |  1.00 |    0.00 |         - |          NA |
| LongId          |  3.576 ns | 0.0234 ns | 0.0208 ns |  1.00 |    0.01 |         - |          NA |
|                 |           |           |           |       |         |           |             |
| StringRaw       | 22.428 ns | 0.1825 ns | 0.1707 ns |  1.00 |    0.01 |         - |          NA |
| StringId        | 37.737 ns | 0.3898 ns | 0.3646 ns |  1.68 |    0.02 |         - |          NA |
| StringIdByValue | 22.344 ns | 0.1440 ns | 0.1276 ns |  1.00 |    0.01 |         - |          NA |
|                 |           |           |           |       |         |           |             |
| UlidRaw         |  4.306 ns | 0.0212 ns | 0.0166 ns |  1.00 |    0.01 |         - |          NA |
| UlidId          |  4.246 ns | 0.0273 ns | 0.0228 ns |  0.99 |    0.01 |         - |          NA |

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
| GuidRaw   | 0.6833 ns | 0.0034 ns | 0.0032 ns |  1.00 |    0.01 |         - |          NA |
| GuidId    | 0.7189 ns | 0.0034 ns | 0.0030 ns |  1.05 |    0.01 |         - |          NA |
|           |           |           |           |       |         |           |             |
| IntRaw    | 0.5171 ns | 0.0025 ns | 0.0022 ns |  1.00 |    0.01 |         - |          NA |
| IntId     | 0.5230 ns | 0.0025 ns | 0.0022 ns |  1.01 |    0.01 |         - |          NA |
|           |           |           |           |       |         |           |             |
| LongRaw   | 0.5174 ns | 0.0028 ns | 0.0025 ns |  1.00 |    0.01 |         - |          NA |
| LongId    | 0.5231 ns | 0.0019 ns | 0.0017 ns |  1.01 |    0.01 |         - |          NA |
|           |           |           |           |       |         |           |             |
| StringRaw | 3.7118 ns | 0.0609 ns | 0.0540 ns |  1.00 |    0.02 |         - |          NA |
| StringId  | 3.7446 ns | 0.0722 ns | 0.0742 ns |  1.01 |    0.02 |         - |          NA |
|           |           |           |           |       |         |           |             |
| UlidRaw   | 0.7351 ns | 0.0050 ns | 0.0047 ns |  1.00 |    0.01 |         - |          NA |
| UlidId    | 0.7132 ns | 0.0027 ns | 0.0023 ns |  0.97 |    0.01 |         - |          NA |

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
| GuidRaw   |  0.5352 ns | 0.0021 ns | 0.0018 ns |  1.00 |         - |          NA |
| GuidId    |  0.5353 ns | 0.0027 ns | 0.0024 ns |  1.00 |         - |          NA |
|           |            |           |           |       |           |             |
| IntRaw    |  0.3184 ns | 0.0009 ns | 0.0008 ns |  1.00 |         - |          NA |
| IntId     |  0.3182 ns | 0.0010 ns | 0.0008 ns |  1.00 |         - |          NA |
|           |            |           |           |       |           |             |
| LongRaw   |  0.5124 ns | 0.0025 ns | 0.0021 ns |  1.00 |         - |          NA |
| LongId    |  0.5132 ns | 0.0022 ns | 0.0020 ns |  1.00 |         - |          NA |
|           |            |           |           |       |           |             |
| StringRaw | 20.6566 ns | 0.1797 ns | 0.1593 ns |  1.00 |         - |          NA |
| StringId  | 20.6386 ns | 0.1131 ns | 0.1058 ns |  1.00 |         - |          NA |
|           |            |           |           |       |           |             |
| UlidRaw   |  0.5351 ns | 0.0021 ns | 0.0019 ns |  1.00 |         - |          NA |
| UlidId    |  0.5346 ns | 0.0015 ns | 0.0013 ns |  1.00 |         - |          NA |

### JsonBenchmarks

System.Text.Json, read and write measured separately. `Int`, `Long`, `Guid`, `Ulid`, `String` read prepared bytes; the `Write` categories serialize into a reused buffer and a reused `Utf8JsonWriter`, so they show the allocation of the converter alone (0 B everywhere). `Property` is the value as a property of an object, `Key` is the value as a dictionary key, `Quoted` reads a number from a JSON string (`JsonSerializerDefaults.Web`).

| Method                 | Mean      | Error    | StdDev   | Median    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------- |----------:|---------:|---------:|----------:|------:|--------:|-------:|----------:|------------:|
| GuidRaw                |  82.69 ns | 1.603 ns | 1.846 ns |  82.07 ns |  1.00 |    0.03 |      - |         - |          NA |
| GuidId                 |  85.45 ns | 1.358 ns | 1.271 ns |  85.06 ns |  1.03 |    0.03 |      - |         - |          NA |
|                        |           |          |          |           |       |         |        |           |             |
| GuidKeyRaw             | 231.26 ns | 2.538 ns | 2.250 ns | 231.62 ns |  1.00 |    0.01 | 0.1566 |     328 B |        1.00 |
| GuidKeyId              | 230.53 ns | 2.949 ns | 2.758 ns | 229.64 ns |  1.00 |    0.01 | 0.1566 |     328 B |        1.00 |
|                        |           |          |          |           |       |         |        |           |             |
| GuidKeyRawWrite        |  71.84 ns | 1.328 ns | 1.177 ns |  71.31 ns |  1.00 |    0.02 |      - |         - |          NA |
| GuidKeyIdWrite         |  78.38 ns | 0.553 ns | 0.490 ns |  78.19 ns |  1.09 |    0.02 |      - |         - |          NA |
|                        |           |          |          |           |       |         |        |           |             |
| GuidPropertyRaw        | 213.56 ns | 2.384 ns | 1.991 ns | 214.16 ns |  1.00 |    0.01 | 0.0191 |      40 B |        1.00 |
| GuidPropertyId         | 219.32 ns | 1.482 ns | 1.238 ns | 219.00 ns |  1.03 |    0.01 | 0.0191 |      40 B |        1.00 |
|                        |           |          |          |           |       |         |        |           |             |
| GuidPropertyRawWrite   |  90.57 ns | 1.580 ns | 1.400 ns |  90.33 ns |  1.00 |    0.02 |      - |         - |          NA |
| GuidPropertyIdWrite    |  99.78 ns | 1.953 ns | 1.827 ns | 100.26 ns |  1.10 |    0.03 |      - |         - |          NA |
|                        |           |          |          |           |       |         |        |           |             |
| GuidRawWrite           |  30.49 ns | 0.628 ns | 0.645 ns |  30.10 ns |  1.00 |    0.03 |      - |         - |          NA |
| GuidIdWrite            |  32.65 ns | 0.636 ns | 0.595 ns |  32.37 ns |  1.07 |    0.03 |      - |         - |          NA |
|                        |           |          |          |           |       |         |        |           |             |
| IntRaw                 |  60.55 ns | 0.794 ns | 0.743 ns |  60.19 ns |  1.00 |    0.02 |      - |         - |          NA |
| IntId                  |  66.73 ns | 1.295 ns | 1.684 ns |  66.78 ns |  1.10 |    0.03 |      - |         - |          NA |
|                        |           |          |          |           |       |         |        |           |             |
| IntKeyRaw              | 177.67 ns | 1.606 ns | 1.341 ns | 177.32 ns |  1.00 |    0.01 | 0.1109 |     232 B |        1.00 |
| IntKeyId               | 184.66 ns | 2.762 ns | 2.584 ns | 184.22 ns |  1.04 |    0.02 | 0.1109 |     232 B |        1.00 |
|                        |           |          |          |           |       |         |        |           |             |
| IntKeyRawWrite         |  81.36 ns | 1.173 ns | 1.098 ns |  80.85 ns |  1.00 |    0.02 |      - |         - |          NA |
| IntKeyIdWrite          |  80.16 ns | 1.157 ns | 1.026 ns |  79.70 ns |  0.99 |    0.02 |      - |         - |          NA |
|                        |           |          |          |           |       |         |        |           |             |
| IntPropertyRaw         | 187.53 ns | 2.422 ns | 2.147 ns | 187.32 ns |  1.00 |    0.02 | 0.0114 |      24 B |        1.00 |
| IntPropertyId          | 193.33 ns | 2.986 ns | 2.647 ns | 191.88 ns |  1.03 |    0.02 | 0.0114 |      24 B |        1.00 |
|                        |           |          |          |           |       |         |        |           |             |
| IntPropertyRawWrite    |  91.16 ns | 1.314 ns | 1.229 ns |  91.04 ns |  1.00 |    0.02 |      - |         - |          NA |
| IntPropertyIdWrite     | 102.78 ns | 2.061 ns | 2.454 ns | 102.80 ns |  1.13 |    0.03 |      - |         - |          NA |
|                        |           |          |          |           |       |         |        |           |             |
| IntRawQuoted           |  58.23 ns | 1.160 ns | 1.085 ns |  58.23 ns |  1.00 |    0.03 |      - |         - |          NA |
| IntIdQuoted            |  67.64 ns | 1.374 ns | 1.971 ns |  67.27 ns |  1.16 |    0.04 |      - |         - |          NA |
|                        |           |          |          |           |       |         |        |           |             |
| IntRawWrite            |  36.03 ns | 0.749 ns | 0.999 ns |  35.90 ns |  1.00 |    0.04 |      - |         - |          NA |
| IntIdWrite             |  38.91 ns | 1.158 ns | 3.030 ns |  37.97 ns |  1.08 |    0.09 |      - |         - |          NA |
|                        |           |          |          |           |       |         |        |           |             |
| LongRaw                |  77.04 ns | 1.205 ns | 1.127 ns |  76.60 ns |  1.00 |    0.02 |      - |         - |          NA |
| LongId                 |  81.75 ns | 1.459 ns | 1.364 ns |  81.73 ns |  1.06 |    0.02 |      - |         - |          NA |
|                        |           |          |          |           |       |         |        |           |             |
| LongRawQuoted          |  57.65 ns | 1.020 ns | 0.954 ns |  57.17 ns |  1.00 |    0.02 |      - |         - |          NA |
| LongIdQuoted           |  79.15 ns | 1.526 ns | 1.428 ns |  79.31 ns |  1.37 |    0.03 |      - |         - |          NA |
|                        |           |          |          |           |       |         |        |           |             |
| LongRawWrite           |  40.80 ns | 0.678 ns | 0.601 ns |  40.49 ns |  1.00 |    0.02 |      - |         - |          NA |
| LongIdWrite            |  45.29 ns | 0.809 ns | 0.757 ns |  45.13 ns |  1.11 |    0.02 |      - |         - |          NA |
|                        |           |          |          |           |       |         |        |           |             |
| StringRaw              |  84.78 ns | 0.624 ns | 0.487 ns |  84.80 ns |  1.00 |    0.01 | 0.0381 |      80 B |        1.00 |
| StringId               |  87.76 ns | 1.413 ns | 1.180 ns |  87.77 ns |  1.04 |    0.01 | 0.0381 |      80 B |        1.00 |
|                        |           |          |          |           |       |         |        |           |             |
| StringKeyRaw           | 207.50 ns | 3.743 ns | 3.501 ns | 207.04 ns |  1.00 |    0.02 | 0.1414 |     296 B |        1.00 |
| StringKeyId            | 241.32 ns | 4.609 ns | 4.733 ns | 240.19 ns |  1.16 |    0.03 | 0.1798 |     376 B |        1.27 |
|                        |           |          |          |           |       |         |        |           |             |
| StringKeyRawWrite      |  82.20 ns | 1.547 ns | 1.520 ns |  81.76 ns |  1.00 |    0.03 |      - |         - |          NA |
| StringKeyIdWrite       |  86.58 ns | 1.491 ns | 1.394 ns |  85.96 ns |  1.05 |    0.02 |      - |         - |          NA |
|                        |           |          |          |           |       |         |        |           |             |
| StringPropertyRaw      | 214.93 ns | 3.986 ns | 3.729 ns | 215.25 ns |  1.00 |    0.02 | 0.0534 |     112 B |        1.00 |
| StringPropertyId       | 221.40 ns | 4.074 ns | 3.811 ns | 220.97 ns |  1.03 |    0.02 | 0.0534 |     112 B |        1.00 |
|                        |           |          |          |           |       |         |        |           |             |
| StringPropertyRawWrite | 119.52 ns | 2.411 ns | 4.223 ns | 118.21 ns |  1.00 |    0.05 |      - |         - |          NA |
| StringPropertyIdWrite  | 111.36 ns | 1.939 ns | 1.619 ns | 111.12 ns |  0.93 |    0.03 |      - |         - |          NA |
|                        |           |          |          |           |       |         |        |           |             |
| StringRawWrite         |  50.64 ns | 1.039 ns | 1.112 ns |  50.35 ns |  1.00 |    0.03 |      - |         - |          NA |
| StringIdWrite          |  49.49 ns | 0.940 ns | 1.119 ns |  49.33 ns |  0.98 |    0.03 |      - |         - |          NA |
|                        |           |          |          |           |       |         |        |           |             |
| UlidRaw                |  66.74 ns | 1.205 ns | 1.127 ns |  66.33 ns |  1.00 |    0.02 |      - |         - |          NA |
| UlidId                 |  68.46 ns | 1.185 ns | 1.108 ns |  68.10 ns |  1.03 |    0.02 |      - |         - |          NA |
|                        |           |          |          |           |       |         |        |           |             |
| UlidRawWrite           |  47.42 ns | 0.956 ns | 0.939 ns |  47.05 ns |  1.00 |    0.03 |      - |         - |          NA |
| UlidIdWrite            |  41.08 ns | 0.631 ns | 0.590 ns |  41.08 ns |  0.87 |    0.02 |      - |         - |          NA |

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

Measured once on .NET 11 only, with the full default job, BenchmarkDotNet v0.15.8, in-process, .NET 11.0.0 (11.0.0-rc.2.26504.105), SDK 11.0.100-rc.2.26504.105, Intel Core i7-7567U (4 logical cores), on 2026-12-09, at commit `46c9227`.
One process per class, nothing else running; the load average at the start was 0.95 (`GeneratorBenchmarks`) and 0.92 (`ForeignGeneratorBenchmarks`).

To compare two builds of the generator in one run, point `IDS_BASELINE_GENERATOR` at another `NetEvolve.Ids.dll` (a build of the Roslyn 5.0 variant). The baseline is loaded into its own `AssemblyLoadContext`, and a `Generator` column (`Candidate`, `Baseline`) appears in `GeneratorBenchmarks` and `BuildCostBenchmarks`. Without the variable only `Candidate` runs.

Both generators share the JIT state of the process, and BenchmarkDotNet runs `Baseline` first. `BuildCostBenchmarks` warms the JIT up once in the setup so the order barely matters (see below). For an exact allocation comparison use one process per build instead: run the benchmark for build A, then B, then A, then B again, and compare the pairs.

### GeneratorBenchmarks

50 synthetic ID declarations in one file, and in a second layout with one ID per file in a namespace with `int`, `long`, `System.Guid` and `string` backing types. Every method runs with two reference sets (`References` column): `Runtime` (the 215 trusted platform assemblies of the benchmark process) and `AspNetCore` (the same plus the ASP.NET Core shared framework, 347 references).
The incremental runs use a driver without step tracking, like a build. A second driver with step tracking is used only to print the tracked steps once in the setup.

- `ColdRun`: first run on a fresh driver, so every step is computed.
- `IncrementalRerunAfterUnrelatedEdit`: incremental run after an edit in a file without IDs.
- `IncrementalRerunAfterShift`: incremental run after a comment line was inserted above the declarations. Only the position of the declarations changes, so the generation step stays unchanged.
- `IncrementalRerunAfterUnrelatedEditPerFileLayout`: like `IncrementalRerunAfterUnrelatedEdit`, on the one-ID-per-file layout.
- `IncrementalRerunAfterAssemblyAttributeShift`: the same 50 IDs with `[assembly: IdSupportTypeConverter]` in the second file, incremental run after a comment line was inserted above the attribute. Only the position of the attribute changes, so the resolved models of the IDs stay cached. Not measured yet, so the table below has no row for it.

| Method                                          | References | Generator | Mean     | Error     | StdDev    | Allocated  |
|------------------------------------------------ |----------- |---------- |---------:|----------:|----------:|-----------:|
| ColdRun                                         | Runtime    | Candidate | 3.931 ms | 0.1138 ms | 0.3227 ms | 4730.33 KB |
| IncrementalRerunAfterUnrelatedEdit              | Runtime    | Candidate | 1.353 ms | 0.0263 ms | 0.0314 ms |   376.4 KB |
| IncrementalRerunAfterShift                      | Runtime    | Candidate | 1.390 ms | 0.0270 ms | 0.0266 ms |  379.78 KB |
| IncrementalRerunAfterUnrelatedEditPerFileLayout | Runtime    | Candidate | 2.336 ms | 0.0331 ms | 0.0293 ms |  605.72 KB |
| ColdRun                                         | AspNetCore | Candidate | 3.973 ms | 0.0761 ms | 0.0712 ms |  4747.7 KB |
| IncrementalRerunAfterUnrelatedEdit              | AspNetCore | Candidate | 1.521 ms | 0.0197 ms | 0.0165 ms |   394.0 KB |
| IncrementalRerunAfterShift                      | AspNetCore | Candidate | 1.561 ms | 0.0229 ms | 0.0191 ms |  397.38 KB |
| IncrementalRerunAfterUnrelatedEditPerFileLayout | AspNetCore | Candidate | 2.562 ms | 0.0509 ms | 0.0451 ms |  628.13 KB |

For comparison, the same incremental rows with the previous benchmark (the tracking driver for the timed runs, same generator, same session, same machine state): `Runtime` 16.4 ms / 678 KB (unrelated edit) and 13.0 ms / 714 KB (shift), `AspNetCore` 6.6 ms / 696 KB and 13.2 ms / 732 KB. Tracking the steps costs about 30 % of the allocation and, on this machine, a multiple of the time.

### ForeignGeneratorBenchmarks

An assembly that requests three integrations (`EntityFramework`, `SystemTextJson`, `Dapper`) for each of 100 IDs of a domain assembly, 300 `[assembly: IdSupport...<T>]` requests. The domain assembly is built in the setup with the generator under test and added as the last of all references (218 together), so the accessibility checks of the generator look through every other reference first. No local ID is declared.

- `ColdRun`: first run on a fresh driver, so every step is computed.
- `IncrementalRerunAfterUnrelatedEdit`: incremental run after an edit in a file without requests. The requests are read from the compilation again on every edit, so this is the cost per keystroke of an assembly that uses IDs of another assembly.
- `IncrementalRerunAfterRequestShift`: incremental run after a comment line was inserted above the requests. Only the position of the requests changes, so the foreign models stay cached. Not measured yet, so the table below has no row for it.

| Method                             | Generator | Mean     | Error     | StdDev    | Allocated |
|----------------------------------- |---------- |---------:|----------:|----------:|----------:|
| ColdRun                            | Candidate | 4.833 ms | 0.0816 ms | 0.0838 ms |   2.09 MB |
| IncrementalRerunAfterUnrelatedEdit | Candidate | 3.760 ms | 0.0523 ms | 0.0489 ms |   1.29 MB |

## Build cost (BuildCostBenchmarks)

Measured with the full default job (candidate only), BenchmarkDotNet v0.15.8, in-process, .NET 11.0.0 (11.0.0-rc.2.26504.105), Intel Core i7-7567U (4 logical cores), on 2026-12-08, at commit `7b08939` (base `c2c720c`). Load average at the start: 0.87.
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
| EmitNone             |   1.441 ms | 0.0255 ms | 0.0239 ms | 0.007 |   694.84 KB |        0.02 |
| EmitCoreOnly         | 220.660 ms | 4.2818 ms | 4.9309 ms | 1.000 | 29259.46 KB |        1.00 |
| EmitEntityFramework  | 296.399 ms | 4.8905 ms | 4.3353 ms | 1.344 | 39153.85 KB |        1.34 |
| EmitSystemTextJson   | 332.560 ms | 5.2209 ms | 4.6282 ms | 1.508 |  47735.6 KB |        1.63 |
| EmitTypeConverter    | 287.753 ms | 4.8041 ms | 4.2587 ms | 1.305 | 37302.56 KB |        1.27 |
| EmitAuto             | 421.937 ms | 8.2963 ms | 8.5197 ms | 1.913 | 59056.98 KB |        2.02 |
| GeneratorRunCoreOnly |   3.420 ms | 0.0675 ms | 0.0631 ms |  1.00 |  2390.46 KB |        1.00 |
| GeneratorRunAuto     |   4.141 ms | 0.0450 ms | 0.0399 ms |  1.21 |  4264.09 KB |        1.78 |

The standard deviation is at most 2.2 % of the mean. The integrations add 27-63 % allocation and 30-51 % time to the emit of the core, the default configuration 102 % and 91 %.

Run order: before the JIT warm-up, the case that ran first measured 2.3-2.6 times the time and up to 27 % more allocation than the identical generator running second, whichever name it had. With the warm-up the times are within 4 % in both orders, and the allocation differs by up to 13 % in `EmitCoreOnly` and by less than 1 % in the other rows.

Generated source (printed by the benchmark setup):

| Configuration   | Generated trees | Generated source (characters) |
|-----------------|----------------:|------------------------------:|
| None            | 0               | 0                             |
| CoreOnly        | 51              | 264,214                       |
| EntityFramework | 102             | 341,074                       |
| SystemTextJson  | 103             | 408,995                       |
| TypeConverter   | 101             | 376,729                       |
| Auto            | 155             | 492,663                       |

To reproduce:

```shell
dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*GeneratorBenchmarks*"
dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*ForeignGeneratorBenchmarks*"
dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*BuildCostBenchmarks*"
```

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
Run on .NET 11.0.0 (11.0.0-rc.2), in-process, on the shared machine. Before: one `if` block per ID; after: one static `Dictionary<Type, Type>`.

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
Run on .NET 11.0.0 (11.0.0-rc.2), in-process, on a shared machine whose load changed between runs (standard deviations up to 30 %), so read the ratio inside one run, not across runs. Before: one `ByTransforming<TId>` per ID (`71beeb5`); after: one policy with a static `Dictionary<Type, Func<object, object?>>` (`4de2add`). Allocated is unchanged: 616 B for `Plain`, 760 B for `Order`.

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

## Comparison with StronglyTypedId and Vogen

The benchmark classes with the prefix `Comparison` measure NetEvolve.Ids side by side with [StronglyTypedId](https://github.com/andrewlock/StronglyTypedId) and [Vogen](https://github.com/SteveDunn/Vogen) against the raw value. The figures, the versions and the way every library is declared are in [comparison.md](comparison.md). One filter runs exactly these classes:

```shell
dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*Comparison*"
```

The classes are `ComparisonEqualityBenchmarks`, `ComparisonHashCodeBenchmarks`, `ComparisonDictionaryLookupBenchmarks`, `ComparisonSpanFormatBenchmarks`, `ComparisonParseBenchmarks`, `ComparisonJsonBenchmarks`, `ComparisonEfCoreBenchmarks` and `ComparisonBuildCostBenchmarks`.
