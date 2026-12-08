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
[serialization performance](../README.md#serialization-performance-systemtextjson), [dictionary keys](../README.md#dictionary-keys-string) and [parse performance](../README.md#parse-performance-guid).

To reproduce:

```shell
dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net10.0 -- --filter "*"
dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*"
```

The `String` and `Ulid` rows were added together with a fresh run of the dictionary lookup, EF Core, equality, format,
hash code, JSON and parse benchmarks (`EfCoreChangeDetectionBenchmarks`, `RelationalBenchmarks` and the sections below were not re-run).
That run used the .NET SDK 11.0.100-rc.2 build on .NET 11.0.0-rc.2 and .NET 10.0.14 (X64 RyuJIT x86-64-v3), in-process, on the same shared machine.
Four things to read with care:

- `DictionaryLookupBenchmarks` `StringId` takes about twice as long as `StringRaw` (30.1 ns against 14.7 ns on .NET 11, no allocation). That difference is accepted, see [dictionary keys](../README.md#dictionary-keys-string).
- A string has nothing to parse and nothing to format: `ParseBenchmarks` and `FormatBenchmarks` return the string itself on both sides, so the `String` rows measure the null check and the call, not work. They sit at the resolution limit of the harness, like the equality and hash code rows of `Ulid`.
- The `String` rows of `EqualityBenchmarks` and `HashCodeBenchmarks` compare a distinct string instance, so the characters are compared and hashed. They differ between the runtimes (for example 1.25x for the hash on .NET 10, 0.99x on .NET 11), which is within the noise of this machine.
- The raw `Ulid` of `EfCoreBenchmarks` is mapped to the same 16 bytes as the generated converter, because EF Core has no mapping for it.

## .NET 10

### DictionaryLookupBenchmarks

Dictionary lookup by key.

| Method    | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Allocated | Alloc Ratio |
|---------- |----------:|----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GuidRaw   |  4.532 ns | 0.0587 ns | 0.0458 ns |  4.544 ns |  1.00 |    0.01 |         - |          NA |
| GuidId    |  5.003 ns | 0.0869 ns | 0.0853 ns |  4.963 ns |  1.10 |    0.02 |         - |          NA |
|           |           |           |           |           |       |         |           |             |
| IntRaw    |  8.912 ns | 1.6493 ns | 4.8111 ns |  8.030 ns |  1.33 |    1.06 |         - |          NA |
| IntId     |  3.993 ns | 0.5856 ns | 1.7175 ns |  2.935 ns |  0.59 |    0.42 |         - |          NA |
|           |           |           |           |           |       |         |           |             |
| LongRaw   |  3.094 ns | 0.0818 ns | 0.0725 ns |  3.060 ns |  1.00 |    0.03 |         - |          NA |
| LongId    |  4.222 ns | 0.1048 ns | 0.1247 ns |  4.215 ns |  1.37 |    0.05 |         - |          NA |
|           |           |           |           |           |       |         |           |             |
| StringRaw | 15.513 ns | 0.3317 ns | 0.3103 ns | 15.392 ns |  1.00 |    0.03 |         - |          NA |
| StringId  | 32.938 ns | 2.1772 ns | 6.3509 ns | 29.179 ns |  2.12 |    0.41 |         - |          NA |
|           |           |           |           |           |       |         |           |             |
| UlidRaw   |  7.461 ns | 0.9672 ns | 2.7752 ns |  6.488 ns |  1.14 |    0.59 |         - |          NA |
| UlidId    |  4.565 ns | 0.1234 ns | 0.1094 ns |  4.578 ns |  0.69 |    0.23 |         - |          NA |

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

| Method    | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Allocated | Alloc Ratio |
|---------- |----------:|----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GuidRaw   | 0.3547 ns | 0.1271 ns | 0.3605 ns | 0.2345 ns |     ? |       ? |         - |           ? |
| GuidId    | 0.3284 ns | 0.0393 ns | 0.0634 ns | 0.3153 ns |     ? |       ? |         - |           ? |
|           |           |           |           |           |       |         |           |             |
| IntRaw    | 0.0326 ns | 0.0305 ns | 0.0386 ns | 0.0155 ns |     ? |       ? |         - |           ? |
| IntId     | 0.0069 ns | 0.0134 ns | 0.0104 ns | 0.0007 ns |     ? |       ? |         - |           ? |
|           |           |           |           |           |       |         |           |             |
| LongRaw   | 0.0000 ns | 0.0000 ns | 0.0000 ns | 0.0000 ns |     ? |       ? |         - |           ? |
| LongId    | 0.0345 ns | 0.0332 ns | 0.0355 ns | 0.0201 ns |     ? |       ? |         - |           ? |
|           |           |           |           |           |       |         |           |             |
| StringRaw | 4.2190 ns | 0.0961 ns | 0.1144 ns | 4.1751 ns |  1.00 |    0.04 |         - |          NA |
| StringId  | 6.7171 ns | 0.1436 ns | 0.1343 ns | 6.6896 ns |  1.59 |    0.05 |         - |          NA |
|           |           |           |           |           |       |         |           |             |
| UlidRaw   | 0.0179 ns | 0.0187 ns | 0.0156 ns | 0.0140 ns |     ? |       ? |         - |           ? |
| UlidId    | 0.0094 ns | 0.0201 ns | 0.0188 ns | 0.0000 ns |     ? |       ? |         - |           ? |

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

`GetHashCode()`.

| Method    | Mean       | Error     | StdDev    | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|---------- |-----------:|----------:|----------:|-----------:|------:|--------:|----------:|------------:|
| GuidRaw   |  0.0345 ns | 0.0307 ns | 0.0388 ns |  0.0266 ns |     ? |       ? |         - |           ? |
| GuidId    |  0.3996 ns | 0.0271 ns | 0.0240 ns |  0.3875 ns |     ? |       ? |         - |           ? |
|           |            |           |           |            |       |         |           |             |
| IntRaw    |  0.0179 ns | 0.0292 ns | 0.0286 ns |  0.0009 ns |     ? |       ? |         - |           ? |
| IntId     |  0.0163 ns | 0.0263 ns | 0.0258 ns |  0.0000 ns |     ? |       ? |         - |           ? |
|           |            |           |           |            |       |         |           |             |
| LongRaw   |  0.0141 ns | 0.0188 ns | 0.0167 ns |  0.0069 ns |     ? |       ? |         - |           ? |
| LongId    |  0.0174 ns | 0.0219 ns | 0.0321 ns |  0.0000 ns |     ? |       ? |         - |           ? |
|           |            |           |           |            |       |         |           |             |
| StringRaw | 19.6890 ns | 0.1915 ns | 0.1791 ns | 19.6461 ns |  1.00 |    0.01 |         - |          NA |
| StringId  | 24.6624 ns | 0.0989 ns | 0.0877 ns | 24.6375 ns |  1.25 |    0.01 |         - |          NA |
|           |            |           |           |            |       |         |           |             |
| UlidRaw   |  0.0259 ns | 0.0283 ns | 0.0325 ns |  0.0120 ns |     ? |       ? |         - |           ? |
| UlidId    |  0.4073 ns | 0.0389 ns | 0.0344 ns |  0.3942 ns |     ? |       ? |         - |           ? |

### JsonBenchmarks

System.Text.Json round trip.

| Method    | Mean     | Error   | StdDev  | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------- |---------:|--------:|--------:|------:|--------:|-------:|----------:|------------:|
| GuidRaw   | 162.9 ns | 1.65 ns | 1.46 ns |  1.00 |    0.01 | 0.0305 |      64 B |        1.00 |
| GuidId    | 172.9 ns | 1.22 ns | 1.14 ns |  1.06 |    0.01 | 0.0305 |      64 B |        1.00 |
|           |          |         |         |       |         |        |           |             |
| IntRaw    | 139.2 ns | 1.56 ns | 1.46 ns |  1.00 |    0.01 | 0.0153 |      32 B |        1.00 |
| IntId     | 149.6 ns | 1.82 ns | 1.62 ns |  1.08 |    0.02 | 0.0153 |      32 B |        1.00 |
|           |          |         |         |       |         |        |           |             |
| LongRaw   | 161.7 ns | 1.75 ns | 1.55 ns |  1.00 |    0.01 | 0.0191 |      40 B |        1.00 |
| LongId    | 173.7 ns | 2.09 ns | 1.96 ns |  1.07 |    0.02 | 0.0191 |      40 B |        1.00 |
|           |          |         |         |       |         |        |           |             |
| StringRaw | 201.8 ns | 1.54 ns | 1.44 ns |  1.00 |    0.01 | 0.0648 |     136 B |        1.00 |
| StringId  | 202.2 ns | 2.80 ns | 2.48 ns |  1.00 |    0.01 | 0.0648 |     136 B |        1.00 |
|           |          |         |         |       |         |        |           |             |
| UlidRaw   | 161.0 ns | 1.45 ns | 1.29 ns |  1.00 |    0.01 | 0.0267 |      56 B |        1.00 |
| UlidId    | 166.8 ns | 0.85 ns | 0.67 ns |  1.04 |    0.01 | 0.0267 |      56 B |        1.00 |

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

Dictionary lookup by key.

| Method    | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Allocated | Alloc Ratio |
|---------- |----------:|----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GuidRaw   |  4.516 ns | 0.5027 ns | 1.4179 ns |  3.769 ns |  1.07 |    0.42 |         - |          NA |
| GuidId    |  4.928 ns | 0.1303 ns | 0.1648 ns |  4.898 ns |  1.17 |    0.27 |         - |          NA |
|           |           |           |           |           |       |         |           |             |
| IntRaw    |  3.943 ns | 0.0981 ns | 0.0870 ns |  3.946 ns |  1.00 |    0.03 |         - |          NA |
| IntId     |  3.252 ns | 0.0829 ns | 0.0922 ns |  3.239 ns |  0.83 |    0.03 |         - |          NA |
|           |           |           |           |           |       |         |           |             |
| LongRaw   |  3.329 ns | 0.0954 ns | 0.0937 ns |  3.322 ns |  1.00 |    0.04 |         - |          NA |
| LongId    |  3.290 ns | 0.0980 ns | 0.1006 ns |  3.270 ns |  0.99 |    0.04 |         - |          NA |
|           |           |           |           |           |       |         |           |             |
| StringRaw | 14.689 ns | 0.2741 ns | 0.2430 ns | 14.607 ns |  1.00 |    0.02 |         - |          NA |
| StringId  | 30.060 ns | 0.3213 ns | 0.2508 ns | 30.096 ns |  2.05 |    0.04 |         - |          NA |
|           |           |           |           |           |       |         |           |             |
| UlidRaw   |  5.057 ns | 0.0954 ns | 0.0846 ns |  5.069 ns |  1.00 |    0.02 |         - |          NA |
| UlidId    |  4.959 ns | 0.1059 ns | 0.0939 ns |  4.949 ns |  0.98 |    0.02 |         - |          NA |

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

Equality comparison.

| Method    | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Allocated | Alloc Ratio |
|---------- |----------:|----------:|----------:|----------:|------:|--------:|----------:|------------:|
| GuidRaw   | 0.0393 ns | 0.0313 ns | 0.0396 ns | 0.0258 ns |     ? |       ? |         - |           ? |
| GuidId    | 0.3002 ns | 0.0384 ns | 0.0394 ns | 0.2979 ns |     ? |       ? |         - |           ? |
|           |           |           |           |           |       |         |           |             |
| IntRaw    | 0.0138 ns | 0.0194 ns | 0.0252 ns | 0.0000 ns |     ? |       ? |         - |           ? |
| IntId     | 0.0061 ns | 0.0112 ns | 0.0100 ns | 0.0000 ns |     ? |       ? |         - |           ? |
|           |           |           |           |           |       |         |           |             |
| LongRaw   | 0.0316 ns | 0.0253 ns | 0.0363 ns | 0.0133 ns |     ? |       ? |         - |           ? |
| LongId    | 0.0442 ns | 0.0312 ns | 0.0383 ns | 0.0415 ns |     ? |       ? |         - |           ? |
|           |           |           |           |           |       |         |           |             |
| StringRaw | 4.4253 ns | 0.1143 ns | 0.1316 ns | 4.4076 ns |  1.00 |    0.04 |         - |          NA |
| StringId  | 4.2897 ns | 0.1186 ns | 0.1165 ns | 4.2649 ns |  0.97 |    0.04 |         - |          NA |
|           |           |           |           |           |       |         |           |             |
| UlidRaw   | 0.2594 ns | 0.0388 ns | 0.0556 ns | 0.2355 ns |  1.04 |    0.29 |         - |          NA |
| UlidId    | 0.6787 ns | 0.0456 ns | 0.0560 ns | 0.6797 ns |  2.72 |    0.53 |         - |          NA |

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

`GetHashCode()`.

| Method    | Mean       | Error     | StdDev    | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|---------- |-----------:|----------:|----------:|-----------:|------:|--------:|----------:|------------:|
| GuidRaw   |  0.0043 ns | 0.0105 ns | 0.0103 ns |  0.0000 ns |     ? |       ? |         - |           ? |
| GuidId    |  0.4463 ns | 0.0410 ns | 0.0547 ns |  0.4313 ns |     ? |       ? |         - |           ? |
|           |            |           |           |            |       |         |           |             |
| IntRaw    |  0.0173 ns | 0.0235 ns | 0.0271 ns |  0.0016 ns |     ? |       ? |         - |           ? |
| IntId     |  0.0269 ns | 0.0271 ns | 0.0302 ns |  0.0199 ns |     ? |       ? |         - |           ? |
|           |            |           |           |            |       |         |           |             |
| LongRaw   |  0.0091 ns | 0.0153 ns | 0.0136 ns |  0.0000 ns |     ? |       ? |         - |           ? |
| LongId    |  0.0235 ns | 0.0291 ns | 0.0286 ns |  0.0069 ns |     ? |       ? |         - |           ? |
|           |            |           |           |            |       |         |           |             |
| StringRaw | 18.4190 ns | 0.2147 ns | 0.1792 ns | 18.4045 ns |  1.00 |    0.01 |         - |          NA |
| StringId  | 18.2228 ns | 0.3282 ns | 0.3070 ns | 18.1212 ns |  0.99 |    0.02 |         - |          NA |
|           |            |           |           |            |       |         |           |             |
| UlidRaw   |  0.8767 ns | 0.3231 ns | 0.9476 ns |  0.3029 ns |     ? |       ? |         - |           ? |
| UlidId    |  0.0000 ns | 0.0000 ns | 0.0000 ns |  0.0000 ns |     ? |       ? |         - |           ? |

### JsonBenchmarks

System.Text.Json round trip.

| Method    | Mean     | Error    | StdDev    | Median   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------- |---------:|---------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| GuidRaw   | 157.8 ns |  3.15 ns |   2.95 ns | 157.4 ns |  1.00 |    0.03 | 0.0305 |      64 B |        1.00 |
| GuidId    | 159.0 ns |  1.12 ns |   0.93 ns | 159.1 ns |  1.01 |    0.02 | 0.0305 |      64 B |        1.00 |
|           |          |          |           |          |       |         |        |           |             |
| IntRaw    | 136.8 ns |  1.43 ns |   1.26 ns | 136.5 ns |  1.00 |    0.01 | 0.0153 |      32 B |        1.00 |
| IntId     | 142.7 ns |  2.88 ns |   3.08 ns | 141.3 ns |  1.04 |    0.02 | 0.0153 |      32 B |        1.00 |
|           |          |          |           |          |       |         |        |           |             |
| LongRaw   | 162.6 ns |  1.97 ns |   1.84 ns | 161.6 ns |  1.00 |    0.02 | 0.0191 |      40 B |        1.00 |
| LongId    | 163.9 ns |  2.20 ns |   3.91 ns | 162.7 ns |  1.01 |    0.03 | 0.0191 |      40 B |        1.00 |
|           |          |          |           |          |       |         |        |           |             |
| StringRaw | 212.0 ns | 10.74 ns |  28.86 ns | 199.2 ns |  1.02 |    0.18 | 0.0648 |     136 B |        1.00 |
| StringId  | 264.4 ns | 37.76 ns | 108.96 ns | 196.5 ns |  1.27 |    0.54 | 0.0648 |     136 B |        1.00 |
|           |          |          |           |          |       |         |        |           |             |
| UlidRaw   | 235.0 ns | 23.40 ns |  68.64 ns | 226.5 ns |  1.09 |    0.45 | 0.0267 |      56 B |        1.00 |
| UlidId    | 154.0 ns |  3.12 ns |   2.61 ns | 153.8 ns |  0.71 |    0.20 | 0.0267 |      56 B |        1.00 |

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

## Generator

Measured once on .NET 11 only, with the full default job, BenchmarkDotNet v0.15.8, in-process, .NET SDK 11.0.100-rc.2, Intel Core i7-7567U (4 logical cores), on 2026-12-08.
The machine is shared and was loaded while measuring (load average 3-6 on 4 cores, other jobs running), so read the allocation and the ratios, not single times.
Both tables below were measured on branch commit `b979db8` (base `72b2dd5`).

To compare two builds of the generator in one run, point `IDS_BASELINE_GENERATOR` at another `NetEvolve.Ids.dll` (a build of the Roslyn 5.0 variant). The baseline is loaded into its own `AssemblyLoadContext`, and a `Generator` column (`Candidate`, `Baseline`) appears in `GeneratorBenchmarks` and `BuildCostBenchmarks`. Without the variable only `Candidate` runs.

### GeneratorBenchmarks

50 synthetic ID declarations in one file, and in a second layout with one ID per file in a namespace with `int`, `long`, `System.Guid` and `string` backing types. Every method runs with two reference sets (`References` column): `Runtime` (the 215 trusted platform assemblies of the benchmark process) and `AspNetCore` (the same plus the ASP.NET Core shared framework, 347 references).
The incremental runs use a driver without step tracking, like a build. A second driver with step tracking is used only to print the tracked steps once in the setup.

- `ColdRun`: first run on a fresh driver, so every step is computed.
- `IncrementalRerunAfterUnrelatedEdit`: incremental run after an edit in a file without IDs.
- `IncrementalRerunAfterShift`: incremental run after a comment line was inserted above the declarations. Only the position of the declarations changes, so the generation step stays unchanged.
- `IncrementalRerunAfterUnrelatedEditPerFileLayout`: like `IncrementalRerunAfterUnrelatedEdit`, on the one-ID-per-file layout.

| Method                                          | References | Generator | Mean     | Error     | StdDev    | Allocated  |
|------------------------------------------------ |----------- |---------- |---------:|----------:|----------:|-----------:|
| ColdRun                                         | Runtime    | Candidate | 6.059 ms | 0.4422 ms | 1.2546 ms | 4336.34 KB |
| IncrementalRerunAfterUnrelatedEdit              | Runtime    | Candidate | 1.637 ms | 0.0148 ms | 0.0123 ms |  449.61 KB |
| IncrementalRerunAfterShift                      | Runtime    | Candidate | 1.792 ms | 0.0208 ms | 0.0194 ms |  489.06 KB |
| IncrementalRerunAfterUnrelatedEditPerFileLayout | Runtime    | Candidate | 2.868 ms | 0.0441 ms | 0.0368 ms |  678.02 KB |
| ColdRun                                         | AspNetCore | Candidate | 5.815 ms | 0.3403 ms | 1.0035 ms | 4354.25 KB |
| IncrementalRerunAfterUnrelatedEdit              | AspNetCore | Candidate | 2.559 ms | 0.0099 ms | 0.0093 ms |  467.08 KB |
| IncrementalRerunAfterShift                      | AspNetCore | Candidate | 2.708 ms | 0.0174 ms | 0.0154 ms |  506.11 KB |
| IncrementalRerunAfterUnrelatedEditPerFileLayout | AspNetCore | Candidate | 3.618 ms | 0.1894 ms | 0.5586 ms |  697.12 KB |

For comparison, the same incremental rows with the previous benchmark (the tracking driver for the timed runs, same generator, same session, same machine state): `Runtime` 16.4 ms / 678 KB (unrelated edit) and 13.0 ms / 714 KB (shift), `AspNetCore` 6.6 ms / 696 KB and 13.2 ms / 732 KB. Tracking the steps costs about 30 % of the allocation and, on this machine, a multiple of the time.

## Build cost (BuildCostBenchmarks)

Same environment, date and commit as the generator section above.
`BuildCostBenchmarks` generates 50 synthetic IDs (`int`, `long`, `System.Guid`, `string` in turn) in several named configurations. The `Emit*` methods parse the generated source text again, as the compiler does in a build, and emit single-threaded (`concurrentBuild: false`), so the time adds up on a loaded machine. `Ratio` is against `EmitCoreOnly` and `GeneratorRunCoreOnly` respectively.

- `GeneratorRunCoreOnly`: first generator run on a fresh driver with `[assembly: IdAutoGeneration(false)]`, the core only.
- `GeneratorRunAuto`: the same with the integrations detected from the references.
- `EmitNone`: parse and emit of the IDs without generated code, the floor.
- `EmitCoreOnly`: the core only (baseline).
- `EmitEntityFramework`, `EmitSystemTextJson`, `EmitTypeConverter`: the core plus that one integration (`[assembly: IdSupport...]`).
- `EmitAuto`: the default, all detected integrations except the opt-in ones (TypeConverter, Newtonsoft.Json).

Only integrations whose library the benchmark process references can be generated, so the other integrations have no row.

| Method               | Mean       | Error      | StdDev     | Ratio | Allocated   | Alloc Ratio |
|--------------------- |-----------:|-----------:|-----------:|------:|------------:|------------:|
| EmitNone             |   2.364 ms |  0.1564 ms |  0.4281 ms | 0.005 |   735.24 KB |        0.02 |
| EmitCoreOnly         | 504.923 ms |  8.0050 ms | 15.2303 ms | 1.001 | 44029.28 KB |        1.00 |
| EmitEntityFramework  | 457.380 ms |  9.1142 ms | 13.0713 ms | 0.907 | 57532.26 KB |        1.31 |
| EmitSystemTextJson   | 633.370 ms | 21.7173 ms | 63.3504 ms | 1.255 | 59572.13 KB |        1.35 |
| EmitTypeConverter    | 496.725 ms | 21.3206 ms | 62.8642 ms | 0.985 | 53842.39 KB |        1.22 |
| EmitAuto             | 604.649 ms |  9.5601 ms | 20.9846 ms | 1.198 | 73189.77 KB |        1.66 |
| GeneratorRunCoreOnly |   4.100 ms |  0.0549 ms |  0.0429 ms |  1.00 | 2522.17 KB  |        1.00 |
| GeneratorRunAuto     |   6.902 ms |  0.0789 ms |  0.0738 ms |  1.68 | 4306.79 KB  |        1.71 |

Read the table with care: the machine was loaded, and the standard deviation of `EmitSystemTextJson` (10.0 %) and `EmitTypeConverter` (12.7 %) is not below 10 % of the mean, so their times (and the ratio of `EmitEntityFramework`, which points the wrong way) are within the noise. A second run with 40 iterations was noisier still (up to 40 % standard deviation) and is not used. The allocation is the stable figure: the integrations add 22-35 % of allocation to the emit of the core, the default configuration 66 %. Re-run on a quiet machine before drawing a time claim.

Generated source (printed by the benchmark setup):

| Configuration   | Generated trees | Generated source (characters) |
|-----------------|----------------:|------------------------------:|
| None            | 0               | 0                             |
| CoreOnly        | 51              | 274,288                       |
| EntityFramework | 102             | 363,630                       |
| SystemTextJson  | 103             | 410,086                       |
| TypeConverter   | 101             | 384,853                       |
| Auto            | 154             | 499,428                       |

To reproduce:

```shell
dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*GeneratorBenchmarks*"
dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*BuildCostBenchmarks*"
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
