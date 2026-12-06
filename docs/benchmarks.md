# Benchmarks

Each operation is measured for the generated ID against the raw backing type (`Raw` rows are the baseline, `Ratio` is ID divided by raw).
The benchmarks live in `benchmarks/NetEvolve.Ids.Benchmarks`.

## Environment

- BenchmarkDotNet v0.15.8, in-process toolchain, default (full, not short) job
- Linux Debian GNU/Linux 13 (trixie)
- Intel Core i7-7567U CPU 3.50GHz (Kaby Lake), 1 CPU, 4 logical and 2 physical cores
- .NET SDK 11.0.100, runtime .NET 10.0.15 (X64 RyuJIT x86-64-v3), built for `net10.0`

The run was done on a shared developer machine, so single rows carry noise. Rows with a large `Error` or `RatioSD`
(for example the `Guid` rows of the dictionary lookup and format benchmarks) should not be read as a real difference.
The equality and hash code benchmarks measure well below 1 ns, at the resolution limit of the harness, so BenchmarkDotNet
reports no ratio for them. Both operations are a single comparison or a delegation to the backing type.

Accepted differences are explained in the README: [query performance](../README.md#query-performance-ef-core),
[serialization performance](../README.md#serialization-performance-systemtextjson) and [parse performance](../README.md#parse-performance-guid).

To reproduce:

```shell
dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net10.0 -- --filter "*"
```

## DictionaryLookupBenchmarks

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

## EfCoreBenchmarks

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

## EqualityBenchmarks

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

## FormatBenchmarks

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

## HashCodeBenchmarks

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

## JsonBenchmarks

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

## ParseBenchmarks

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
