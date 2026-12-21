# Comparison with StronglyTypedId and Vogen

[StronglyTypedId](https://github.com/andrewlock/StronglyTypedId) (Andrew Lock), [Vogen](https://github.com/SteveDunn/Vogen) (Steve Dunn) and NetEvolve.Ids are source generators that remove primitive obsession in .NET. Read on 2026-12-08.

## Summary

- **NetEvolve.Ids**: IDs as structs with 11 backing types and integrations that are detected from the project references.
- **StronglyTypedId**: IDs as structs with user-defined templates for custom code and custom backing types, for any target framework.
- **Vogen**: general value objects (struct, class, record) with validation, normalization, pre-set instances and any wrapped type.

| Library | Version | Released | Note |
|---------|---------|----------|------|
| NetEvolve.Ids | 0.41.0 | 2026-12-07 | code and READMEs of this repository at commit `cd14174` |
| StronglyTypedId | 1.0.0-beta08 | 2024-04-25 | the version its README installs; latest stable is 0.2.1 from 2020 |
| Vogen | 8.0.7 | 2026-07-21 | latest stable; newest pre-release is 9.0.0-beta.1 |

## Feature comparison

Legend: ✅ supported, 🟡 partly or with conditions, ❌ not supported, "not verified" = not confirmed in the documentation or source of the version above (not the same as "not supported"). The community templates (`StronglyTypedId.Templates` 1.0.0-beta08) count as StronglyTypedId wherever a cell says "template". Sources are listed [at the end](#sources).

### Basics

| Feature | NetEvolve.Ids | StronglyTypedId | Vogen |
|---|---|---|---|
| Declaration | `[Id<int>]` | `[StronglyTypedId(Template.Int)]` | `[ValueObject<int>]` |
| Struct | ✅ | ✅ | ✅ |
| Class, record | ❌ | ❌ | ✅ |
| Backing types | ✅ 11 types | 🟡 4 built in, more by template | ✅ any type |
| Custom backing types | ❌ | ✅ template | ✅ |
| Validation | 🟡 `string` rejects `null` | 🟡 `string` rejects `null` | ✅ `Validate` method |
| Normalization | ❌ | ❌ | ✅ |
| Pre-set instances | ❌ | ❌ | ✅ |
| Custom code generation | ❌ | ✅ templates | 🟡 options only |
| User-defined members | ✅ | ✅ | ✅ |
| Replace a generated member with your own | ✅ skips declared members | 🟡 via custom template | 🟡 `ToString`, `GetHashCode`, some `Equals` |
| `default` value | ✅ allowed, `Empty` | ✅ allowed | 🟡 analyzer error, `Value` throws |
| Size of the ID | backing value | backing value | 🟡 + `_isInitialized` field by default |
| License | MIT | MIT | Apache-2.0 |

### Generated members

| Feature | NetEvolve.Ids | StronglyTypedId | Vogen |
|---|---|---|---|
| `Value`, equality, comparison, operators | ✅ | ✅ | ✅ |
| `Empty` | ✅ | ✅ | ❌ |
| `IsEmpty` | ✅ | ❌ | ❌ |
| `IFormattable`, `ISpanFormattable`, `IUtf8SpanFormattable` | ✅ | ✅ | ✅ |
| `IParsable<T>`, `ISpanParsable<T>`, `IUtf8SpanParsable<T>` | ✅ | ✅ | ✅ |
| `IConvertible` | ❌ | ❌ | ✅ |
| Explicit conversions to and from the raw value | ✅ | ❌ | ✅ default |
| Implicit conversions to and from the raw value | ❌ | ❌ | 🟡 opt-in `CastOperator.Implicit` |
| `New()` for `Guid` | ✅ `CreateVersion7()` | ✅ `NewGuid()` | 🟡 opt-in `FromNewGuid()` |
| `New()` for `Ulid` | ✅ | ❌ | ❌ |

### Integrations

| Integration | NetEvolve.Ids | StronglyTypedId | Vogen |
|---|---|---|---|
| System.Text.Json | ✅ detected | ✅ built-in templates | ✅ default |
| TypeConverter | ✅ opt-in | ✅ built-in templates | ✅ default |
| Entity Framework Core | ✅ one convention | ✅ template, per property | ✅ per property or convention |
| Newtonsoft.Json | ✅ opt-in | ✅ template | ✅ |
| Dapper | ✅ detected | ✅ template | ✅ |
| MessagePack | ✅ detected, 2, 3 and 4 | ❌ no template | ✅ |
| Orleans | ✅ detected | ❌ no template | ✅ .NET 8, C# 12 |
| Serilog | ✅ detected | ❌ no template | 🟡 hand-written policy |
| Microsoft.AspNetCore.OpenApi | ✅ detected | ❌ no template | not verified |
| Swashbuckle | ✅ detected | ❌ no template | ✅ on request |
| NSwag | ✅ detected | ❌ no template | not verified |
| FastEndpoints, Marten, Refit | ✅ | not verified | not verified |
| MongoDB BSON, LinqToDB, ServiceStack.Text, XML | ❌ | not verified | ✅ |
| Integrations detected from references | ✅ | ❌ | ❌ |
| IDs declared in another project | 🟡 all but TypeConverter, Newtonsoft.Json | ❌ none found | 🟡 EF Core, BSON, MessagePack |

### Tooling and platform

| Feature | NetEvolve.Ids | StronglyTypedId | Vogen |
|---|---|---|---|
| Analyzer rules | 12 | 4 | 35 |
| Code fixes | ❌ | ✅ | ✅ |
| Consuming project | .NET 8+, C# 11+ | any target | any target, C# 6+ |
| Minimum SDK | .NET SDK 10 | .NET SDK 7 | not verified |
| Roslyn builds in the package | 5.0, 5.6 | not verified | 4.4 to 4.12 |
| Run-time assembly | none | optional, can be excluded | `Vogen.SharedTypes.dll`, 18 KB |
| NativeAOT | 🟡 tested: System.Text.Json, MessagePack | not verified | 🟡 documented, not tested here |

## When to choose which

- **NetEvolve.Ids**: IDs of the supported backing types in .NET 8+ projects that use several integrations, picked up from the references.
- **StronglyTypedId**: IDs that need custom generated code or custom backing types, or projects older than .NET 8.
- **Vogen**: value objects with validation or normalization, class or record types, or wrapped types other than IDs.

## Benchmarks

<!--
Generated tables: every table of this section sits between a marker pair named
benchmarks:KEY:start and benchmarks:KEY:end (written as HTML comments). The tables
between the markers are generated and must not be edited by hand. Headings and
text outside the markers are maintained by hand. Keys:
ratio-equality, ratio-format-parse, ratio-json-efcore, build-cost, environment,
raw-comparison-equality, raw-comparison-hash-code, raw-comparison-dictionary-lookup,
raw-comparison-span-format, raw-comparison-parse, raw-comparison-json,
raw-comparison-ef-core, raw-comparison-build-cost.
-->

Each library is declared as its documentation recommends: `[Id<T>]`; `[StronglyTypedId(Template.Int)]` with the `int-efcore`, `guid-efcore` and `string-efcore` templates for EF Core; `[ValueObject<T>(conversions: Conversions.Default | Conversions.EfCoreValueConverter)]` created with `From`. "Vogen without validation" is the same declaration compiled with the documented switch `VOGEN_NO_VALIDATION`, which removes the initialization check Vogen includes by default; it lives in `benchmarks/NetEvolve.Ids.Benchmarks.VogenNoValidation`. Types are `int`, `System.Guid` and `string` where the operation applies. The classes are the `Comparison*` classes of `benchmarks/NetEvolve.Ids.Benchmarks`, listed in [benchmarks.md](benchmarks.md#comparison-with-stronglytypedid-and-vogen).

### Ratio to the raw value

Raw = 1.00 in every row; lower is faster. Compare ratios inside a table, not times across tables.

#### Equality, hash code, dictionary lookup

<!-- benchmarks:ratio-equality:start -->

| Operation, type | NetEvolve.Ids | StronglyTypedId | Vogen | Vogen without validation |
|---|---:|---:|---:|---:|
| Equals, `int` | 1.00 | 1.00 | 2.08 | 1.39 |
| Equals, `Guid` | 1.00 | 1.00 | 1.69 | 1.01 |
| Equals, `string` | 0.94 | 0.96 | 1.03 | 0.94 |
| GetHashCode, `int` | 1.00 | 1.00 | 1.01 | 1.01 |
| GetHashCode, `Guid` | 1.00 | 2.13 | 2.16 | 2.07 |
| GetHashCode, `string` | 1.00 | 1.00 | 1.01 | 1.00 |
| Dictionary lookup, `int` | 1.03 | 1.03 | 1.26 | 1.03 |
| Dictionary lookup, `Guid` | 1.00 | 1.01 | 1.31 | 1.00 |
| Dictionary lookup, `string` | 1.66 | 1.63 | 1.70 | 1.67 |

<!-- benchmarks:ratio-equality:end -->

#### Format and parse

<!-- benchmarks:ratio-format-parse:start -->

| Operation, type | NetEvolve.Ids | StronglyTypedId | Vogen | Vogen without validation |
|---|---:|---:|---:|---:|
| TryFormat to UTF-8, `int` | 0.97 | 0.96 | 1.08 | 1.03 |
| TryFormat to UTF-8, `Guid` | 1.00 | 1.65 | 1.49 | 1.24 |
| TryFormat to chars, `int` | 0.96 | 1.00 | 1.01 | 0.96 |
| TryFormat to chars, `Guid` | 0.99 | 1.22 | 1.34 | 1.17 |
| Parse, `int` | 1.01 | 1.00 | 1.02 | 1.02 |
| Parse, `Guid` | 1.09 | 1.09 | 1.33 | 1.10 |

<!-- benchmarks:ratio-format-parse:end -->

#### System.Text.Json and EF Core

<!-- benchmarks:ratio-json-efcore:start -->

| Operation, type | NetEvolve.Ids | StronglyTypedId | Vogen | Vogen without validation |
|---|---:|---:|---:|---:|
| JSON read, `int` | 1.04 | 1.02 | 2.89 | 2.87 |
| JSON write, `int` | 1.03 | 1.02 | 1.87 | 1.84 |
| JSON read, `Guid` | 1.07 | 1.03 | 1.09 | 1.03 |
| JSON write, `Guid` | 1.03 | 1.00 | 1.13 | 1.00 |
| JSON read, `string` | 1.02 | 1.03 | 1.04 | 1.05 |
| JSON write, `string` | 1.01 | 0.97 | 1.00 | 0.98 |
| EF Core query, `int` | 1.01 | 1.01 | 1.01 | 1.01 |
| EF Core query, `Guid` | 1.03 | 1.05 | 1.04 | 1.05 |
| EF Core query, `string` | 1.00 | 0.99 | 1.00 | 1.00 |

<!-- benchmarks:ratio-json-efcore:end -->

† standard deviation above 10 % of the mean: the ratio of a marked cell is not a difference. A group whose raw baseline is noisy is left out of the ratio tables; its figures are in the raw tables below.

### Build cost

50 IDs (`int`, `System.Guid`, `string` in turn). "Generator run" is the first run on a fresh driver; "emit" parses the generated sources and compiles single-threaded. NetEvolve.Ids is set to TypeConverter and System.Text.Json only (`[assembly: IdAutoGeneration(false)]`), the defaults of the other two. The generators ran as incremental generators in the compiler API, not through an IDE or the other analyzers of each package.

<!-- benchmarks:build-cost:start -->

| | NetEvolve.Ids | StronglyTypedId | Vogen | No generator |
|---|---:|---:|---:|---:|
| Generator run, ms | 4.565 | 2.136 | 418.474 | |
| Generator run, MB allocated | 5.52 | 4.32 | 117.74 | |
| Emit, ms | 300.155 | 232.255 | 600.805 | 1.060 |
| Emit, MB allocated | 40.07 | 30.24 | 84.80 | 0.66 |
| Generated files | 53 | 53 | 51 | |
| Generated characters | 494,742 | 518,735 | 1,435,881 | |

<!-- benchmarks:build-cost:end -->

### Environment

The tables and the environment block below currently come from one manual run on the shared benchmark machine. On Mondays and Thursdays a workflow rewrites the content between the `benchmarks` markers, the environment block included, from a run on a GitHub-hosted runner, which other jobs share. After such a refresh the machine row names that runner: compare the ratios, not the absolute times.

<!-- benchmarks:environment:start -->

| | |
|---|---|
| Date | 2026-12-21 |
| Benchmark sources | commit `90c88eb` |
| Command | `dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*Comparison*"`, the full default job, in-process |
| BenchmarkDotNet | 0.15.8, `InProcessEmitToolchain` |
| Runtime | .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT; SDK 11.0.101 |
| Machine | INTEL XEON PLATINUM 8573C, 1 CPU, 4 logical and 2 physical cores, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon) |
| Load average (1, 5, 15 minutes) | 0.42 0.21 0.09 at the start, 1.02 1.09 1.06 at the end |
| Packages | NetEvolve.Ids from commit `90c88eb`, StronglyTypedId 1.0.0-beta08, StronglyTypedId.Templates 1.0.0-beta08, Vogen 8.0.7, Microsoft.EntityFrameworkCore.Sqlite 11.0.1 |
| Not measured | .NET 10 (one runtime is measured), the generators in an IDE or with the other analyzers of the packages |

<!-- benchmarks:environment:end -->

<details>
<summary>Raw tables with Mean and Allocated</summary>

Columns: `Ratio` to the raw value, `Mean` per operation, `Allocated` per operation. † marks a standard deviation above 10 % of the mean.

#### `ComparisonEqualityBenchmarks`: `Equals`, one operation is one comparison (`OperationsPerInvoke = 1024`)

<!-- benchmarks:raw-comparison-equality:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 0.6855 ns | 0 B |
| GuidIds | 1.00 | 0.6871 ns | 0 B |
| GuidStronglyTyped | 1.00 | 0.6855 ns | 0 B |
| GuidVogen | 1.69 | 1.1585 ns | 0 B |
| GuidVogenNoValidation | 1.01 | 0.6894 ns | 0 B |
| IntRaw | 1.00 | 0.4944 ns | 0 B |
| IntIds | 1.00 | 0.4947 ns | 0 B |
| IntStronglyTyped | 1.00 | 0.4953 ns | 0 B |
| IntVogen | 2.08 | 1.0290 ns | 0 B |
| IntVogenNoValidation | 1.39 | 0.6859 ns | 0 B |
| StringRaw | 1.00 | 3.7385 ns | 0 B |
| StringIds | 0.94 | 3.5099 ns | 0 B |
| StringStronglyTyped | 0.96 | 3.5965 ns | 0 B |
| StringVogen | 1.03 | 3.8540 ns | 0 B |
| StringVogenNoValidation | 0.94 | 3.5102 ns | 0 B |

<!-- benchmarks:raw-comparison-equality:end -->

#### `ComparisonHashCodeBenchmarks`: `GetHashCode`, one operation is one hash

<!-- benchmarks:raw-comparison-hash-code:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 0.5042 ns | 0 B |
| GuidIds | 1.00 | 0.5059 ns | 0 B |
| GuidStronglyTyped | 2.13 | 1.0732 ns | 0 B |
| GuidVogen | 2.16 | 1.0897 ns | 0 B |
| GuidVogenNoValidation | 2.07 | 1.0435 ns | 0 B |
| IntRaw | 1.00 | 0.3536 ns | 0 B |
| IntIds | 1.00 | 0.3526 ns | 0 B |
| IntStronglyTyped | 1.00 | 0.3526 ns | 0 B |
| IntVogen | 1.01 | 0.3586 ns | 0 B |
| IntVogenNoValidation | 1.01 | 0.3567 ns | 0 B |
| StringRaw | 1.00 | 20.5110 ns | 0 B |
| StringIds | 1.00 | 20.4602 ns | 0 B |
| StringStronglyTyped | 1.00 | 20.4245 ns | 0 B |
| StringVogen | 1.01 | 20.6820 ns | 0 B |
| StringVogenNoValidation | 1.00 | 20.4297 ns | 0 B |

<!-- benchmarks:raw-comparison-hash-code:end -->

#### `ComparisonDictionaryLookupBenchmarks`: lookup in a `Dictionary<T, int>` of 1024 keys, one operation is one lookup

<!-- benchmarks:raw-comparison-dictionary-lookup:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 3.497 ns | 0 B |
| GuidIds | 1.00 | 3.503 ns | 0 B |
| GuidStronglyTyped | 1.01 | 3.540 ns | 0 B |
| GuidVogen | 1.31 | 4.578 ns | 0 B |
| GuidVogenNoValidation | 1.00 | 3.499 ns | 0 B |
| IntRaw | 1.00 | 2.213 ns | 0 B |
| IntIds | 1.03 | 2.285 ns | 0 B |
| IntStronglyTyped | 1.03 | 2.289 ns | 0 B |
| IntVogen | 1.26 | 2.787 ns | 0 B |
| IntVogenNoValidation | 1.03 | 2.284 ns | 0 B |
| StringRaw | 1.00 | 23.784 ns | 0 B |
| StringIds | 1.66 | 39.457 ns | 0 B |
| StringStronglyTyped | 1.63 | 38.816 ns | 0 B |
| StringVogen | 1.70 | 40.408 ns | 0 B |
| StringVogenNoValidation | 1.67 | 39.678 ns | 0 B |

<!-- benchmarks:raw-comparison-dictionary-lookup:end -->

#### `ComparisonSpanFormatBenchmarks`: `TryFormat` into a `Span<char>` and a `Span<byte>` (UTF-8), one operation is one value

<!-- benchmarks:raw-comparison-span-format:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRawBytes | 1.00 | 2.260 ns | 0 B |
| GuidIdsBytes | 1.00 | 2.261 ns | 0 B |
| GuidStronglyTypedBytes | 1.65 | 3.727 ns | 0 B |
| GuidVogenBytes | 1.49 | 3.374 ns | 0 B |
| GuidVogenNoValidationBytes | 1.24 | 2.793 ns | 0 B |
| GuidRawChars | 1.00 | 2.763 ns | 0 B |
| GuidIdsChars | 0.99 | 2.743 ns | 0 B |
| GuidStronglyTypedChars | 1.22 | 3.373 ns | 0 B |
| GuidVogenChars | 1.34 | 3.711 ns | 0 B |
| GuidVogenNoValidationChars | 1.17 | 3.230 ns | 0 B |
| IntRawBytes | 1.00 | 8.322 ns | 0 B |
| IntIdsBytes | 0.97 | 8.110 ns | 0 B |
| IntStronglyTypedBytes | 0.96 | 8.020 ns | 0 B |
| IntVogenBytes | 1.08 | 9.025 ns | 0 B |
| IntVogenNoValidationBytes | 1.03 | 8.534 ns | 0 B |
| IntRawChars | 1.00 | 9.621 ns | 0 B |
| IntIdsChars | 0.96 | 9.194 ns | 0 B |
| IntStronglyTypedChars | 1.00 | 9.664 ns | 0 B |
| IntVogenChars | 1.01 | 9.675 ns | 0 B |
| IntVogenNoValidationChars | 0.96 | 9.239 ns | 0 B |

<!-- benchmarks:raw-comparison-span-format:end -->

#### `ComparisonParseBenchmarks`: `ISpanParsable<T>.Parse` of a `ReadOnlySpan<char>`, one operation is one value

<!-- benchmarks:raw-comparison-parse:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 35.75 ns | 0 B |
| GuidIds | 1.09 | 39.11 ns | 0 B |
| GuidStronglyTyped | 1.09 | 39.11 ns | 0 B |
| GuidVogen | 1.33 | 47.51 ns | 0 B |
| GuidVogenNoValidation | 1.10 | 39.23 ns | 0 B |
| IntRaw | 1.00 | 13.20 ns | 0 B |
| IntIds | 1.01 | 13.29 ns | 0 B |
| IntStronglyTyped | 1.00 | 13.27 ns | 0 B |
| IntVogen | 1.02 | 13.52 ns | 0 B |
| IntVogenNoValidation | 1.02 | 13.51 ns | 0 B |

<!-- benchmarks:raw-comparison-parse:end -->

#### `ComparisonJsonBenchmarks`: System.Text.Json, the `Write` rows serialize into a reused buffer, the other rows deserialize prepared bytes

<!-- benchmarks:raw-comparison-json:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 70.68 ns | 0 B |
| GuidIds | 1.07 | 75.38 ns | 0 B |
| GuidStronglyTyped | 1.03 | 72.49 ns | 0 B |
| GuidVogen | 1.09 | 76.95 ns | 0 B |
| GuidVogenNoValidation | 1.03 | 72.45 ns | 0 B |
| GuidRawWrite | 1.00 | 21.68 ns | 0 B |
| GuidIdsWrite | 1.03 | 22.33 ns | 0 B |
| GuidStronglyTypedWrite | 1.00 | 21.75 ns | 0 B |
| GuidVogenWrite | 1.13 | 24.43 ns | 0 B |
| GuidVogenNoValidationWrite | 1.00 | 21.73 ns | 0 B |
| IntRaw | 1.00 | 60.99 ns | 0 B |
| IntIds | 1.04 | 63.26 ns | 0 B |
| IntStronglyTyped | 1.02 | 62.42 ns | 0 B |
| IntVogen | 2.89 | 176.09 ns | 0 B |
| IntVogenNoValidation | 2.87 | 174.84 ns | 0 B |
| IntRawWrite | 1.00 | 32.24 ns | 0 B |
| IntIdsWrite | 1.03 | 33.08 ns | 0 B |
| IntStronglyTypedWrite | 1.02 | 32.95 ns | 0 B |
| IntVogenWrite | 1.87 | 60.31 ns | 0 B |
| IntVogenNoValidationWrite | 1.84 | 59.40 ns | 0 B |
| StringRaw | 1.00 | 71.94 ns | 80 B |
| StringIds | 1.02 | 73.32 ns | 80 B |
| StringStronglyTyped | 1.03 | 73.96 ns | 80 B |
| StringVogen | 1.04 | 74.91 ns | 80 B |
| StringVogenNoValidation | 1.05 | 75.76 ns | 80 B |
| StringRawWrite | 1.00 | 31.35 ns | 0 B |
| StringIdsWrite | 1.01 | 31.52 ns | 0 B |
| StringStronglyTypedWrite | 0.97 | 30.45 ns | 0 B |
| StringVogenWrite | 1.00 | 31.38 ns | 0 B |
| StringVogenNoValidationWrite | 0.98 | 30.71 ns | 0 B |

<!-- benchmarks:raw-comparison-json:end -->

#### `ComparisonEfCoreBenchmarks`: one query by key on in-memory SQLite, one operation is one query

<!-- benchmarks:raw-comparison-ef-core:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 17.07 μs | 8.03 KB |
| GuidIds | 1.03 | 17.57 μs | 8.06 KB |
| GuidStronglyTyped | 1.05 | 17.98 μs | 8.38 KB |
| GuidVogen | 1.04 | 17.72 μs | 8.08 KB |
| GuidVogenNoValidation | 1.05 | 17.88 μs | 8.13 KB |
| IntRaw | 1.00 | 16.56 μs | 7.61 KB |
| IntIds | 1.01 | 16.77 μs | 7.76 KB |
| IntStronglyTyped | 1.01 | 16.76 μs | 7.8 KB |
| IntVogen | 1.01 | 16.79 μs | 7.76 KB |
| IntVogenNoValidation | 1.01 | 16.71 μs | 7.82 KB |
| StringRaw | 1.00 | 17.44 μs | 7.91 KB |
| StringIds | 1.00 | 17.37 μs | 7.89 KB |
| StringStronglyTyped | 0.99 | 17.33 μs | 7.95 KB |
| StringVogen | 1.00 | 17.36 μs | 7.93 KB |
| StringVogenNoValidation | 1.00 | 17.49 μs | 7.97 KB |

<!-- benchmarks:raw-comparison-ef-core:end -->

#### `ComparisonBuildCostBenchmarks`: 50 IDs, one operation is one generator run or one emit of the compilation

<!-- benchmarks:raw-comparison-build-cost:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| EmitNone | 1.00 | 1.060 ms | 680.74 KB |
| EmitIds | 283.10 | 300.155 ms | 41032.53 KB |
| EmitStronglyTyped | 219.06 | 232.255 ms | 30967.09 KB |
| EmitVogen | 566.66 | 600.805 ms | 86834.72 KB |
| GeneratorRunIds | 1.00 | 4.565 ms | 5656.9 KB |
| GeneratorRunStronglyTyped | 0.47 | 2.136 ms | 4421.1 KB |
| GeneratorRunVogen | 91.66 | 418.474 ms | 120569.66 KB |

<!-- benchmarks:raw-comparison-build-cost:end -->

</details>

## Sources

- NetEvolve.Ids: [README](../README.md), [package README](../src/NetEvolve.Ids/README.md), [rules](rules/usage) and the code in this repository.
- StronglyTypedId: [README at tag `v1.0.0-beta08`](https://github.com/andrewlock/StronglyTypedId/blob/v1.0.0-beta08/README.md), [templates](https://github.com/andrewlock/StronglyTypedId/tree/v1.0.0-beta08/src/StronglyTypedIds.Templates), [diagnostics](https://github.com/andrewlock/StronglyTypedId/tree/v1.0.0-beta08/src/StronglyTypedIds/Diagnostics) and the [NuGet package](https://www.nuget.org/packages/StronglyTypedId/1.0.0-beta08).
- Vogen: [documentation at tag `8.0.7`](https://github.com/SteveDunn/Vogen/tree/8.0.7/docs/site/Writerside/topics), in particular [FAQ](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/FAQ.md), [Configuration](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Configuration.md), [Overriding methods](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/tutorials/Overriding-methods.md), [`CastOperator`](https://github.com/SteveDunn/Vogen/blob/8.0.7/src/Vogen.SharedTypes/CastOperator.cs), [Integration](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Integration.md), [Analyzer rules](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Analyzer-Rules.md), [Swagger](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/how-to/Use-in-Swagger.md), [logging](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/tutorials/Working-with-logging-frameworks.md), [conversion mechanisms](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/how-to/conversion-mechanisms.md), the generator source at that tag and the [NuGet package](https://www.nuget.org/packages/Vogen/8.0.7).
