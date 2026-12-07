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

Both runs were done on a shared developer machine, so single rows carry noise. Rows with a large `Error` or `RatioSD`
(for example the `Guid` rows of the dictionary lookup and format benchmarks) should not be read as a real difference.
The two runs were not taken under identical machine conditions (BenchmarkDotNet reported a different CPU frequency header
for the second run), so compare ratios within a run, not absolute times across runs.
The equality and hash code benchmarks measure well below 1 ns, at the resolution limit of the harness, so BenchmarkDotNet
reports no ratio for them. Both operations are a single comparison or a delegation to the backing type.
The constant-field `HashCodeBenchmarks` and `EqualityBenchmarks` rows are partly folded by the JIT, so read them with care;
`IdHashBenchmarks` iterates over an array of synthetic values and is the reliable hash code measurement.

Accepted differences are explained in the README: [query performance](../README.md#query-performance-ef-core), [change tracking performance](../README.md#change-tracking-performance-ef-core),
[serialization performance](../README.md#serialization-performance-systemtextjson) and [parse performance](../README.md#parse-performance-guid).

To reproduce:

```shell
dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net10.0 -- --filter "*"
dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*"
```

## .NET 10

### DictionaryLookupBenchmarks

Dictionary lookup by key.

| Method  | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------- |----------:|----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GuidRaw | 12.582 ns | 0.4419 ns | 1.2537 ns | 12.153 ns |  1.01 |    0.14 |         - |          NA |
| GuidId  |  8.255 ns | 0.8977 ns | 2.6469 ns |  9.623 ns |  0.66 |    0.22 |         - |          NA |
|         |           |           |           |           |       |         |           |             |
| IntRaw  |  3.854 ns | 0.1047 ns | 0.1120 ns |  3.843 ns |  1.00 |    0.04 |         - |          NA |
| IntId   |  3.392 ns | 0.1000 ns | 0.1027 ns |  3.375 ns |  0.88 |    0.04 |         - |          NA |
|         |           |           |           |           |       |         |           |             |
| LongRaw |  3.418 ns | 0.1015 ns | 0.1320 ns |  3.362 ns |  1.00 |    0.05 |         - |          NA |
| LongId  |  3.376 ns | 0.1007 ns | 0.1160 ns |  3.336 ns |  0.99 |    0.05 |         - |          NA |

### EfCoreBenchmarks

EF Core query by key (SQLite in-memory).

| Method  | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------- |---------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| GuidRaw | 32.77 μs | 0.614 μs | 0.574 μs |  1.00 |    0.02 | 3.9063 |   8.09 KB |        1.00 |
| GuidId  | 34.04 μs | 0.305 μs | 0.285 μs |  1.04 |    0.02 | 3.9673 |   8.13 KB |        1.00 |
|         |          |          |          |       |         |        |           |             |
| IntRaw  | 31.44 μs | 0.383 μs | 0.358 μs |  1.00 |    0.02 | 3.7231 |   7.66 KB |        1.00 |
| IntId   | 31.97 μs | 0.581 μs | 0.543 μs |  1.02 |    0.02 | 3.7842 |   7.81 KB |        1.02 |
|         |          |          |          |       |         |        |           |             |
| LongRaw | 31.61 μs | 0.580 μs | 0.543 μs |  1.00 |    0.02 | 3.7231 |   7.66 KB |        1.00 |
| LongId  | 32.26 μs | 0.525 μs | 0.491 μs |  1.02 |    0.02 | 3.7842 |   7.82 KB |        1.02 |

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

Equality comparison.

| Method  | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------- |----------:|----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GuidRaw | 0.0169 ns | 0.0206 ns | 0.0203 ns | 0.0100 ns |     ? |       ? |         - |           ? |
| GuidId  | 0.0617 ns | 0.0293 ns | 0.0625 ns | 0.0535 ns |     ? |       ? |         - |           ? |
|         |           |           |           |           |       |         |           |             |
| IntRaw  | 0.1101 ns | 0.0477 ns | 0.0835 ns | 0.0946 ns |     ? |       ? |         - |           ? |
| IntId   | 2.7419 ns | 0.7308 ns | 2.1433 ns | 2.4783 ns |     ? |       ? |         - |           ? |
|         |           |           |           |           |       |         |           |             |
| LongRaw | 0.2876 ns | 0.2588 ns | 0.7589 ns | 0.0000 ns |     ? |       ? |         - |           ? |
| LongId  | 0.2351 ns | 0.2398 ns | 0.7070 ns | 0.0000 ns |     ? |       ? |         - |           ? |

### FormatBenchmarks

`ToString()` formatting.

| Method  | Mean     | Error    | StdDev    | Median   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------- |---------:|---------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| GuidRaw | 51.75 ns | 9.218 ns | 26.449 ns | 48.71 ns |  1.39 |    1.26 | 0.0459 |      96 B |        1.00 |
| GuidId  | 26.95 ns | 3.551 ns | 10.471 ns | 33.19 ns |  0.72 |    0.59 | 0.0459 |      96 B |        1.00 |
|         |          |          |           |          |       |         |        |           |             |
| IntRaw  | 13.42 ns | 0.334 ns |  0.705 ns | 13.35 ns |  1.00 |    0.07 | 0.0191 |      40 B |        1.00 |
| IntId   | 12.52 ns | 0.313 ns |  0.488 ns | 12.39 ns |  0.94 |    0.06 | 0.0191 |      40 B |        1.00 |
|         |          |          |           |          |       |         |        |           |             |
| LongRaw | 20.01 ns | 0.363 ns |  0.321 ns | 20.00 ns |  1.00 |    0.02 | 0.0229 |      48 B |        1.00 |
| LongId  | 20.56 ns | 0.452 ns |  0.484 ns | 20.49 ns |  1.03 |    0.03 | 0.0229 |      48 B |        1.00 |

### HashCodeBenchmarks

`GetHashCode()`.

| Method  | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------- |----------:|----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GuidRaw | 0.0145 ns | 0.0199 ns | 0.0279 ns | 0.0000 ns |     ? |       ? |         - |           ? |
| GuidId  | 0.4089 ns | 0.0410 ns | 0.0439 ns | 0.4000 ns |     ? |       ? |         - |           ? |
|         |           |           |           |           |       |         |           |             |
| IntRaw  | 0.0281 ns | 0.0249 ns | 0.0341 ns | 0.0176 ns |     ? |       ? |         - |           ? |
| IntId   | 0.0027 ns | 0.0074 ns | 0.0091 ns | 0.0000 ns |     ? |       ? |         - |           ? |
|         |           |           |           |           |       |         |           |             |
| LongRaw | 0.0143 ns | 0.0193 ns | 0.0288 ns | 0.0000 ns |     ? |       ? |         - |           ? |
| LongId  | 0.0057 ns | 0.0129 ns | 0.0127 ns | 0.0000 ns |     ? |       ? |         - |           ? |

### JsonBenchmarks

System.Text.Json round trip.

| Method  | Mean     | Error     | StdDev    | Median   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------- |---------:|----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| GuidRaw | 164.9 ns |   1.19 ns |   0.99 ns | 165.0 ns |  1.00 |    0.01 | 0.0305 |      64 B |        1.00 |
| GuidId  | 371.0 ns |  56.32 ns | 164.29 ns | 360.3 ns |  2.25 |    0.99 | 0.0305 |      64 B |        1.00 |
|         |          |           |           |          |       |         |        |           |             |
| IntRaw  | 958.7 ns | 188.73 ns | 556.46 ns | 827.3 ns |  1.45 |    1.32 | 0.0153 |      32 B |        1.00 |
| IntId   | 354.9 ns |  20.75 ns |  55.74 ns | 332.5 ns |  0.54 |    0.34 | 0.0153 |      32 B |        1.00 |
|         |          |           |           |          |       |         |        |           |             |
| LongRaw | 355.1 ns |   7.09 ns |  13.14 ns | 354.0 ns |  1.00 |    0.05 | 0.0191 |      40 B |        1.00 |
| LongId  | 373.1 ns |   7.40 ns |  14.61 ns | 369.6 ns |  1.05 |    0.06 | 0.0191 |      40 B |        1.00 |

### ParseBenchmarks

`Parse`.

| Method  | Mean     | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------- |---------:|---------:|---------:|------:|--------:|----------:|------------:|
| GuidRaw | 54.78 ns | 0.806 ns | 0.673 ns |  1.00 |    0.02 |         - |          NA |
| GuidId  | 75.51 ns | 1.635 ns | 4.769 ns |  1.38 |    0.09 |         - |          NA |
|         |          |          |          |       |         |           |             |
| IntRaw  | 19.08 ns | 0.488 ns | 1.424 ns |  1.01 |    0.10 |         - |          NA |
| IntId   | 19.24 ns | 0.894 ns | 2.565 ns |  1.01 |    0.15 |         - |          NA |
|         |          |          |          |       |         |           |             |
| LongRaw | 30.79 ns | 0.767 ns | 2.225 ns |  1.01 |    0.10 |         - |          NA |
| LongId  | 31.13 ns | 0.660 ns | 1.287 ns |  1.02 |    0.08 |         - |          NA |

## .NET 11

### DictionaryLookupBenchmarks

Dictionary lookup by key.

| Method  | Mean      | Error     | StdDev     | Median    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------- |----------:|----------:|-----------:|----------:|------:|--------:|----------:|------------:|
| GuidRaw | 17.581 ns | 2.6951 ns |  7.9041 ns | 17.018 ns |  1.25 |    0.89 |         - |          NA |
| GuidId  | 18.057 ns | 3.8231 ns | 11.0304 ns | 14.722 ns |  1.28 |    1.09 |         - |          NA |
|         |           |           |            |           |       |         |           |             |
| IntRaw  |  8.514 ns | 0.2310 ns |  0.6516 ns |  8.398 ns |  1.01 |    0.11 |         - |          NA |
| IntId   |  8.352 ns | 0.2096 ns |  0.5219 ns |  8.293 ns |  0.99 |    0.09 |         - |          NA |
|         |           |           |            |           |       |         |           |             |
| LongRaw |  3.342 ns | 0.2250 ns |  0.6347 ns |  3.141 ns |  1.03 |    0.26 |         - |          NA |
| LongId  |  3.404 ns | 0.1012 ns |  0.1039 ns |  3.427 ns |  1.05 |    0.18 |         - |          NA |

### EfCoreBenchmarks

EF Core query by key (SQLite in-memory).

| Method  | Mean     | Error    | StdDev   | Median   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------- |---------:|---------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| GuidRaw | 35.17 μs | 0.701 μs | 1.334 μs | 35.03 μs |  1.00 |    0.05 | 3.9063 |   8.02 KB |        1.00 |
| GuidId  | 36.29 μs | 0.821 μs | 2.408 μs | 35.25 μs |  1.03 |    0.08 | 3.9063 |   8.06 KB |        1.00 |
|         |          |          |          |          |       |         |        |           |             |
| IntRaw  | 32.22 μs | 0.615 μs | 0.604 μs | 32.13 μs |  1.00 |    0.03 | 3.6621 |   7.59 KB |        1.00 |
| IntId   | 33.09 μs | 0.618 μs | 0.578 μs | 33.04 μs |  1.03 |    0.03 | 3.8452 |   7.87 KB |        1.04 |
|         |          |          |          |          |       |         |        |           |             |
| LongRaw | 31.98 μs | 0.623 μs | 0.639 μs | 31.82 μs |  1.00 |    0.03 | 3.6621 |    7.6 KB |        1.00 |
| LongId  | 32.54 μs | 0.415 μs | 0.347 μs | 32.57 μs |  1.02 |    0.02 | 3.7842 |   7.76 KB |        1.02 |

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

Equality comparison.

| Method  | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------- |----------:|----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GuidRaw | 0.0000 ns | 0.0000 ns | 0.0000 ns | 0.0000 ns |     ? |       ? |         - |           ? |
| GuidId  | 0.0343 ns | 0.0232 ns | 0.0347 ns | 0.0262 ns |     ? |       ? |         - |           ? |
|         |           |           |           |           |       |         |           |             |
| IntRaw  | 0.0109 ns | 0.0146 ns | 0.0210 ns | 0.0000 ns |     ? |       ? |         - |           ? |
| IntId   | 0.0599 ns | 0.0289 ns | 0.0853 ns | 0.0113 ns |     ? |       ? |         - |           ? |
|         |           |           |           |           |       |         |           |             |
| LongRaw | 0.0162 ns | 0.0211 ns | 0.0310 ns | 0.0000 ns |     ? |       ? |         - |           ? |
| LongId  | 0.5824 ns | 0.2228 ns | 0.6427 ns | 0.2196 ns |     ? |       ? |         - |           ? |

### FormatBenchmarks

`ToString()` formatting.

| Method  | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------- |---------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| GuidRaw | 12.78 ns | 0.313 ns | 0.373 ns |  1.00 |    0.04 | 0.0459 |      96 B |        1.00 |
| GuidId  | 12.63 ns | 0.317 ns | 0.444 ns |  0.99 |    0.04 | 0.0459 |      96 B |        1.00 |
|         |          |          |          |       |         |        |           |             |
| IntRaw  | 11.59 ns | 0.293 ns | 0.274 ns |  1.00 |    0.03 | 0.0191 |      40 B |        1.00 |
| IntId   | 11.85 ns | 0.292 ns | 0.324 ns |  1.02 |    0.04 | 0.0191 |      40 B |        1.00 |
|         |          |          |          |       |         |        |           |             |
| LongRaw | 19.11 ns | 0.432 ns | 0.404 ns |  1.00 |    0.03 | 0.0229 |      48 B |        1.00 |
| LongId  | 18.91 ns | 0.433 ns | 0.532 ns |  0.99 |    0.03 | 0.0229 |      48 B |        1.00 |

### HashCodeBenchmarks

`GetHashCode()`.

| Method  | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------- |----------:|----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GuidRaw | 0.0240 ns | 0.0235 ns | 0.0196 ns | 0.0164 ns |     ? |       ? |         - |           ? |
| GuidId  | 0.6976 ns | 0.0475 ns | 0.0601 ns | 0.6748 ns |     ? |       ? |         - |           ? |
|         |           |           |           |           |       |         |           |             |
| IntRaw  | 0.0165 ns | 0.0199 ns | 0.0244 ns | 0.0000 ns |     ? |       ? |         - |           ? |
| IntId   | 0.0086 ns | 0.0179 ns | 0.0176 ns | 0.0000 ns |     ? |       ? |         - |           ? |
|         |           |           |           |           |       |         |           |             |
| LongRaw | 0.0209 ns | 0.0231 ns | 0.0216 ns | 0.0253 ns |     ? |       ? |         - |           ? |
| LongId  | 0.0122 ns | 0.0147 ns | 0.0185 ns | 0.0000 ns |     ? |       ? |         - |           ? |

### JsonBenchmarks

System.Text.Json round trip.

| Method  | Mean     | Error   | StdDev  | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------- |---------:|--------:|--------:|------:|--------:|-------:|----------:|------------:|
| GuidRaw | 163.9 ns | 2.76 ns | 2.44 ns |  1.00 |    0.02 | 0.0305 |      64 B |        1.00 |
| GuidId  | 168.4 ns | 3.07 ns | 2.56 ns |  1.03 |    0.02 | 0.0305 |      64 B |        1.00 |
|         |          |         |         |       |         |        |           |             |
| IntRaw  | 141.9 ns | 2.75 ns | 2.70 ns |  1.00 |    0.03 | 0.0153 |      32 B |        1.00 |
| IntId   | 157.8 ns | 3.17 ns | 6.55 ns |  1.11 |    0.05 | 0.0153 |      32 B |        1.00 |
|         |          |         |         |       |         |        |           |             |
| LongRaw | 168.7 ns | 3.14 ns | 4.50 ns |  1.00 |    0.04 | 0.0191 |      40 B |        1.00 |
| LongId  | 166.2 ns | 2.61 ns | 2.44 ns |  0.99 |    0.03 | 0.0191 |      40 B |        1.00 |

### ParseBenchmarks

`Parse`.

| Method  | Mean     | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------- |---------:|---------:|---------:|------:|--------:|----------:|------------:|
| GuidRaw | 22.76 ns | 0.418 ns | 0.391 ns |  1.00 |    0.02 |         - |          NA |
| GuidId  | 37.63 ns | 0.772 ns | 1.131 ns |  1.65 |    0.06 |         - |          NA |
|         |          |          |          |       |         |           |             |
| IntRaw  | 10.59 ns | 0.241 ns | 0.236 ns |  1.00 |    0.03 |         - |          NA |
| IntId   | 10.64 ns | 0.232 ns | 0.238 ns |  1.00 |    0.03 |         - |          NA |
|         |          |          |          |       |         |           |             |
| LongRaw | 16.07 ns | 0.351 ns | 0.514 ns |  1.00 |    0.04 |         - |          NA |
| LongId  | 15.43 ns | 0.337 ns | 0.449 ns |  0.96 |    0.04 |         - |          NA |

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

## Generator

Measured once on .NET 11 only, with the same environment as above.

### GeneratorBenchmarks

50 synthetic ID declarations, measured on the branch head of the generator transform change (full default job, .NET 11):

- `ColdRun`: first run on a fresh driver, so every step is computed.
- `IncrementalRerunAfterUnrelatedEdit`: incremental run after an edit in a file without IDs.
- `IncrementalRerunAfterShift`: incremental run after a comment line was inserted above the declarations. Only the position of the declarations changes, so the generation step stays unchanged.
- `IncrementalRerunAfterFreshUnrelatedEdit`: like `IncrementalRerunAfterUnrelatedEdit`, but every call hands the driver a new compilation, like a keystroke in an IDE.

Every method runs with two reference sets (`References` column): `Runtime` (the 215 trusted platform assemblies of the benchmark process) and `AspNetCore` (the same plus the ASP.NET Core shared framework, 347 references, like an ASP.NET Core and EF Core application). The table below predates this parameter and shows the `Runtime` set only.

The integrations are detected by looking each type up in its home assembly, found by name among the references, instead of searching every reference. Measured against the lookup over all references (three interleaved runs each, means), the incremental runs are 4.6-9.3 % faster (about 0.1-0.2 ms), the cold run is unchanged within the noise (-1.3 to -3.8 %), and the allocation changes by less than 0.5 %. The pull request of the change lists the full table.

| Method                             | Mean     | Error     | StdDev    | Gen0      | Gen1     | Gen2    | Allocated |
|----------------------------------- |---------:|----------:|----------:|----------:|---------:|--------:|----------:|
| ColdRun                            | 5.196 ms | 0.1036 ms | 0.2580 ms | 1500.0000 | 281.2500 | 31.2500 | 9004.7 KB |
| IncrementalRerunAfterUnrelatedEdit | 1.850 ms | 0.0114 ms | 0.0106 ms |  162.1094 |  70.3125 |       - |  588.8 KB |
| IncrementalRerunAfterShift         | 1.946 ms | 0.0163 ms | 0.0127 ms |  164.0625 |  66.4063 |       - | 624.54 KB |

The times of these runs depend strongly on the load of the shared machine; the allocation is the stable figure.

## Build cost (BuildCostBenchmarks)

Measured once on .NET 11 with the full default job and the same environment as above (BenchmarkDotNet v0.15.8, in-process, .NET SDK 11.0.100-rc.2, Intel Core i7-7567U, 215 trusted platform assemblies as references), on top of `df922d3`.
`BuildCostBenchmarks` generates 50 synthetic IDs (`int`, `long`, `System.Guid`, `string` in turn) and measures the generator run (`GeneratorRun`) and the `Compilation.Emit` of a fresh compilation that contains the generated sources (`EmitGeneratedSources`). `TypeConverter=False` is the default, `TypeConverter=True` adds `[assembly: IdSupportTypeConverter]`.

The TypeConverter is opt-in because the C# compiler, not the generator, pays for it: every ID gets one more source file that has to be bound and emitted.

| Method               | TypeConverter | Mean       | Error      | StdDev     | Median     | Allocated |
|--------------------- |-------------- |-----------:|-----------:|-----------:|-----------:|----------:|
| GeneratorRun         | False         |   5.257 ms |  0.6878 ms |  2.0280 ms |   4.447 ms |   4.08 MB |
| GeneratorRun         | True          |   4.355 ms |  0.0857 ms |  0.0880 ms |   4.346 ms |    5.2 MB |
| EmitGeneratedSources | False         | 292.071 ms | 24.7694 ms | 70.6684 ms | 272.469 ms |  45.92 MB |
| EmitGeneratedSources | True          | 256.314 ms | 10.2861 ms | 27.6329 ms | 246.412 ms |  56.18 MB |

Generated source (printed by the benchmark setup):

| TypeConverter | Generated trees | Generated source (characters) | of which `*.TypeConverter.g.cs` |
|---------------|----------------:|------------------------------:|--------------------------------:|
| False         | 154             | 499,969                       | 0                               |
| True          | 204             | 610,534                       | 110,565 (about 2,211 per ID)    |

Opting in adds 50 trees and 22 % source characters, 1.12 MB (+27 %) of allocation in the generator run and 10.26 MB (+22 %) of allocation in the emit.
The times do not show the cost: the machine was shared, and the standard deviation of the emit rows (25-71 ms) is larger than the difference between them, which even points the wrong way (the `True` rows are faster). Read the allocation, it is the stable figure, and do not take a time claim from this table.
The issue measured about 1-1.2 ms per ID of compile time for the TypeConverter file on a quieter machine, which is not reproduced here.
The `True` rows were run with a build that still reported the then-redundant `NEID0008` warning for the attribute (`Diagnostics: 1` in the setup output); the warning does not change the generated sources.

To reproduce:

```shell
dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*BuildCostBenchmarks*"
```
