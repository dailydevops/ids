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
| Equals, `int` | 0.95 | 0.99 | 1.76 | 0.97 |
| Equals, `Guid` | 0.99 | 0.98 | 1.82 | 0.96 |
| Equals, `string` | 0.90 | 0.89 | 0.96 | 0.91 |
| GetHashCode, `int` | 1.03 | 1.02 | 1.04 | 1.02 |
| GetHashCode, `Guid` | 1.04 | 1.67 | 2.02 | 1.64 |
| GetHashCode, `string` | 1.00 | 1.00 | 1.00 | 1.01 |
| Dictionary lookup, `int` | 1.01 | 1.01 | 1.14 | 1.01 |
| Dictionary lookup, `Guid` | 1.01 | 1.01 | 1.34 | 0.98 |
| Dictionary lookup, `string` | 1.73 | 1.71 | 1.74 | 1.69 |

<!-- benchmarks:ratio-equality:end -->

#### Format and parse

<!-- benchmarks:ratio-format-parse:start -->

| Operation, type | NetEvolve.Ids | StronglyTypedId | Vogen | Vogen without validation |
|---|---:|---:|---:|---:|
| TryFormat to UTF-8, `int` | 1.00 | 1.00 | 1.01 | 1.02 |
| TryFormat to UTF-8, `Guid` | 0.99 | 1.08 | 1.17 | 1.11 |
| TryFormat to chars, `int` | 0.98 | 1.00 | 1.02 | 1.00 |
| TryFormat to chars, `Guid` | 0.98 | 1.13 | 1.12 | 1.06 |
| Parse, `int` | 0.98 | 0.99 | 0.99 | 0.97 |
| Parse, `Guid` | 1.21 | 1.22 | 1.35 | 1.18 |

<!-- benchmarks:ratio-format-parse:end -->

#### System.Text.Json and EF Core

<!-- benchmarks:ratio-json-efcore:start -->

| Operation, type | NetEvolve.Ids | StronglyTypedId | Vogen | Vogen without validation |
|---|---:|---:|---:|---:|
| JSON read, `int` | 1.10 | 1.08 | 2.95 | 2.79 |
| JSON write, `int` | 1.08 | 1.02 | 2.05 | 2.06 |
| JSON read, `Guid` | 1.08 | 0.98 | 1.01 | 0.96 |
| JSON write, `Guid` | 1.01 | 1.02 | 1.09 | 1.00 |
| JSON read, `string` | 1.11 | 1.07 | 1.07 | 1.11 |
| JSON write, `string` | 0.90 | 0.88 | 0.91 | 0.89 |
| EF Core query, `int` | 1.02 | 1.03 | 0.99 | 0.98 |
| EF Core query, `Guid` | 1.03 | 1.05 | 1.05 | 1.04 |
| EF Core query, `string` | 1.03 | 1.04 | 1.04 | 1.03 |

<!-- benchmarks:ratio-json-efcore:end -->

† standard deviation above 10 % of the mean: the ratio of a marked cell is not a difference. A group whose raw baseline is noisy is left out of the ratio tables; its figures are in the raw tables below.

### Build cost

50 IDs (`int`, `System.Guid`, `string` in turn). "Generator run" is the first run on a fresh driver; "emit" parses the generated sources and compiles single-threaded. NetEvolve.Ids is set to TypeConverter and System.Text.Json only (`[assembly: IdAutoGeneration(false)]`), the defaults of the other two. The generators ran as incremental generators in the compiler API, not through an IDE or the other analyzers of each package.

<!-- benchmarks:build-cost:start -->

| | NetEvolve.Ids | StronglyTypedId | Vogen | No generator |
|---|---:|---:|---:|---:|
| Generator run, ms | 3.408 | 1.226 | 315.518 | |
| Generator run, MB allocated | 5.52 | 4.32 | 117.71 | |
| Emit, ms | 221.798 | 152.078 | 401.074 | 0.571 |
| Emit, MB allocated | 40.02 | 30.05 | 84.92 | 0.66 |
| Generated files | 53 | 53 | 51 | |
| Generated characters | 494,742 | 518,735 | 1,435,881 | |

<!-- benchmarks:build-cost:end -->

### Environment

The tables and the environment block below currently come from one manual run on the shared benchmark machine. On Mondays and Thursdays a workflow rewrites the content between the `benchmarks` markers, the environment block included, from a run on a GitHub-hosted runner, which other jobs share. After such a refresh the machine row names that runner: compare the ratios, not the absolute times.

<!-- benchmarks:environment:start -->

| | |
|---|---|
| Date | 2026-12-21 |
| Benchmark sources | commit `bf16f3d` |
| Command | `dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*Comparison*"`, the full default job, in-process |
| BenchmarkDotNet | 0.15.8, `InProcessEmitToolchain` |
| Runtime | .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT; SDK 11.0.101 |
| Machine | AMD EPYC 9V45, 1 CPU, 4 logical and 2 physical cores, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon) |
| Load average (1, 5, 15 minutes) | 0.40 0.10 0.03 at the start, 1.08 1.14 1.09 at the end |
| Packages | NetEvolve.Ids from commit `bf16f3d`, StronglyTypedId 1.0.0-beta08, StronglyTypedId.Templates 1.0.0-beta08, Vogen 8.0.7, Microsoft.EntityFrameworkCore.Sqlite 11.0.1 |
| Not measured | .NET 10 (one runtime is measured), the generators in an IDE or with the other analyzers of the packages |

<!-- benchmarks:environment:end -->

<details>
<summary>Raw tables with Mean and Allocated</summary>

Columns: `Ratio` to the raw value, `Mean` per operation, `Allocated` per operation. † marks a standard deviation above 10 % of the mean.

#### `ComparisonEqualityBenchmarks`: `Equals`, one operation is one comparison (`OperationsPerInvoke = 1024`)

<!-- benchmarks:raw-comparison-equality:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 0.4156 ns | 0 B |
| GuidIds | 0.99 | 0.4118 ns | 0 B |
| GuidStronglyTyped | 0.98 | 0.4073 ns | 0 B |
| GuidVogen | 1.82 | 0.7554 ns | 0 B |
| GuidVogenNoValidation | 0.96 | 0.3972 ns | 0 B |
| IntRaw | 1.00 | 0.3741 ns | 0 B |
| IntIds | 0.95 | 0.3564 ns | 0 B |
| IntStronglyTyped | 0.99 | 0.3714 ns | 0 B |
| IntVogen | 1.76 | 0.6569 ns | 0 B |
| IntVogenNoValidation | 0.97 | 0.3617 ns | 0 B |
| StringRaw | 1.00 | 2.3586 ns | 0 B |
| StringIds | 0.90 | 2.1284 ns | 0 B |
| StringStronglyTyped | 0.89 | 2.0911 ns | 0 B |
| StringVogen | 0.96 | 2.2752 ns | 0 B |
| StringVogenNoValidation | 0.91 | 2.1399 ns | 0 B |

<!-- benchmarks:raw-comparison-equality:end -->

#### `ComparisonHashCodeBenchmarks`: `GetHashCode`, one operation is one hash

<!-- benchmarks:raw-comparison-hash-code:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 0.3249 ns | 0 B |
| GuidIds | 1.04 | 0.3377 ns | 0 B |
| GuidStronglyTyped | 1.67 | 0.5422 ns | 0 B |
| GuidVogen | 2.02 | 0.6547 ns | 0 B |
| GuidVogenNoValidation | 1.64 | 0.5314 ns | 0 B |
| IntRaw | 1.00 | 0.2447 ns | 0 B |
| IntIds | 1.03 | 0.2513 ns | 0 B |
| IntStronglyTyped | 1.02 | 0.2501 ns | 0 B |
| IntVogen | 1.04 | 0.2544 ns | 0 B |
| IntVogenNoValidation | 1.02 | 0.2491 ns | 0 B |
| StringRaw | 1.00 | 14.0619 ns | 0 B |
| StringIds | 1.00 | 14.0884 ns | 0 B |
| StringStronglyTyped | 1.00 | 14.1304 ns | 0 B |
| StringVogen | 1.00 | 14.1051 ns | 0 B |
| StringVogenNoValidation | 1.01 | 14.1328 ns | 0 B |

<!-- benchmarks:raw-comparison-hash-code:end -->

#### `ComparisonDictionaryLookupBenchmarks`: lookup in a `Dictionary<T, int>` of 1024 keys, one operation is one lookup

<!-- benchmarks:raw-comparison-dictionary-lookup:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 2.331 ns | 0 B |
| GuidIds | 1.01 | 2.345 ns | 0 B |
| GuidStronglyTyped | 1.01 | 2.351 ns | 0 B |
| GuidVogen | 1.34 | 3.128 ns | 0 B |
| GuidVogenNoValidation | 0.98 | 2.292 ns | 0 B |
| IntRaw | 1.00 | 1.493 ns | 0 B |
| IntIds | 1.01 | 1.502 ns | 0 B |
| IntStronglyTyped | 1.01 | 1.514 ns | 0 B |
| IntVogen | 1.14 | 1.706 ns | 0 B |
| IntVogenNoValidation | 1.01 | 1.504 ns | 0 B |
| StringRaw | 1.00 | 15.378 ns | 0 B |
| StringIds | 1.73 | 26.581 ns | 0 B |
| StringStronglyTyped | 1.71 | 26.273 ns | 0 B |
| StringVogen | 1.74 | 26.774 ns | 0 B |
| StringVogenNoValidation | 1.69 | 25.904 ns | 0 B |

<!-- benchmarks:raw-comparison-dictionary-lookup:end -->

#### `ComparisonSpanFormatBenchmarks`: `TryFormat` into a `Span<char>` and a `Span<byte>` (UTF-8), one operation is one value

<!-- benchmarks:raw-comparison-span-format:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRawBytes | 1.00 | 1.488 ns | 0 B |
| GuidIdsBytes | 0.99 | 1.480 ns | 0 B |
| GuidStronglyTypedBytes | 1.08 | 1.606 ns | 0 B |
| GuidVogenBytes | 1.17 | 1.739 ns | 0 B |
| GuidVogenNoValidationBytes | 1.11 | 1.651 ns | 0 B |
| GuidRawChars | 1.00 | 1.743 ns | 0 B |
| GuidIdsChars | 0.98 | 1.713 ns | 0 B |
| GuidStronglyTypedChars | 1.13 | 1.964 ns | 0 B |
| GuidVogenChars | 1.12 | 1.956 ns | 0 B |
| GuidVogenNoValidationChars | 1.06 | 1.854 ns | 0 B |
| IntRawBytes | 1.00 | 5.526 ns | 0 B |
| IntIdsBytes | 1.00 | 5.499 ns | 0 B |
| IntStronglyTypedBytes | 1.00 | 5.514 ns | 0 B |
| IntVogenBytes | 1.01 | 5.592 ns | 0 B |
| IntVogenNoValidationBytes | 1.02 | 5.662 ns | 0 B |
| IntRawChars | 1.00 | 5.716 ns | 0 B |
| IntIdsChars | 0.98 | 5.630 ns | 0 B |
| IntStronglyTypedChars | 1.00 | 5.719 ns | 0 B |
| IntVogenChars | 1.02 | 5.840 ns | 0 B |
| IntVogenNoValidationChars | 1.00 | 5.703 ns | 0 B |

<!-- benchmarks:raw-comparison-span-format:end -->

#### `ComparisonParseBenchmarks`: `ISpanParsable<T>.Parse` of a `ReadOnlySpan<char>`, one operation is one value

<!-- benchmarks:raw-comparison-parse:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 24.745 ns | 0 B |
| GuidIds | 1.21 | 29.959 ns | 0 B |
| GuidStronglyTyped | 1.22 | 30.142 ns | 0 B |
| GuidVogen | 1.35 | 33.483 ns | 0 B |
| GuidVogenNoValidation | 1.18 | 29.158 ns | 0 B |
| IntRaw | 1.00 | 7.874 ns | 0 B |
| IntIds | 0.98 | 7.728 ns | 0 B |
| IntStronglyTyped | 0.99 | 7.801 ns | 0 B |
| IntVogen | 0.99 | 7.826 ns | 0 B |
| IntVogenNoValidation | 0.97 | 7.667 ns | 0 B |

<!-- benchmarks:raw-comparison-parse:end -->

#### `ComparisonJsonBenchmarks`: System.Text.Json, the `Write` rows serialize into a reused buffer, the other rows deserialize prepared bytes

<!-- benchmarks:raw-comparison-json:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 49.07 ns | 0 B |
| GuidIds | 1.08 | 53.06 ns | 0 B |
| GuidStronglyTyped | 0.98 | 47.92 ns | 0 B |
| GuidVogen | 1.01 | 49.70 ns | 0 B |
| GuidVogenNoValidation | 0.96 | 47.16 ns | 0 B |
| GuidRawWrite | 1.00 | 15.04 ns | 0 B |
| GuidIdsWrite | 1.01 | 15.11 ns | 0 B |
| GuidStronglyTypedWrite | 1.02 | 15.31 ns | 0 B |
| GuidVogenWrite | 1.09 | 16.32 ns | 0 B |
| GuidVogenNoValidationWrite | 1.00 | 15.04 ns | 0 B |
| IntRaw | 1.00 | 34.58 ns | 0 B |
| IntIds | 1.10 | 37.91 ns | 0 B |
| IntStronglyTyped | 1.08 | 37.24 ns | 0 B |
| IntVogen | 2.95 | 102.03 ns | 0 B |
| IntVogenNoValidation | 2.79 | 96.32 ns | 0 B |
| IntRawWrite | 1.00 | 18.38 ns | 0 B |
| IntIdsWrite | 1.08 | 19.89 ns | 0 B |
| IntStronglyTypedWrite | 1.02 | 18.70 ns | 0 B |
| IntVogenWrite | 2.05 | 37.59 ns | 0 B |
| IntVogenNoValidationWrite | 2.06 | 37.83 ns | 0 B |
| StringRaw | 1.00 | 39.24 ns | 80 B |
| StringIds | 1.11 | 43.41 ns | 80 B |
| StringStronglyTyped | 1.07 | 41.82 ns | 80 B |
| StringVogen | 1.07 | 42.02 ns | 80 B |
| StringVogenNoValidation | 1.11 | 43.52 ns | 80 B |
| StringRawWrite | 1.00 | 23.28 ns | 0 B |
| StringIdsWrite | 0.90 | 20.93 ns | 0 B |
| StringStronglyTypedWrite | 0.88 | 20.41 ns | 0 B |
| StringVogenWrite | 0.91 | 21.28 ns | 0 B |
| StringVogenNoValidationWrite | 0.89 | 20.78 ns | 0 B |

<!-- benchmarks:raw-comparison-json:end -->

#### `ComparisonEfCoreBenchmarks`: one query by key on in-memory SQLite, one operation is one query

<!-- benchmarks:raw-comparison-ef-core:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 9.228 μs | 8.03 KB |
| GuidIds | 1.03 | 9.521 μs | 8.06 KB |
| GuidStronglyTyped | 1.05 | 9.703 μs | 8.4 KB |
| GuidVogen | 1.05 | 9.674 μs | 8.39 KB |
| GuidVogenNoValidation | 1.04 | 9.574 μs | 8.13 KB |
| IntRaw | 1.00 | 8.869 μs | 7.61 KB |
| IntIds | 1.02 | 9.025 μs | 7.76 KB |
| IntStronglyTyped | 1.03 | 9.085 μs | 7.8 KB |
| IntVogen | 0.99 | 8.767 μs | 7.76 KB |
| IntVogenNoValidation | 0.98 | 8.647 μs | 7.82 KB |
| StringRaw | 1.00 | 8.839 μs | 7.91 KB |
| StringIds | 1.03 | 9.121 μs | 7.89 KB |
| StringStronglyTyped | 1.04 | 9.178 μs | 7.95 KB |
| StringVogen | 1.04 | 9.147 μs | 8.05 KB |
| StringVogenNoValidation | 1.03 | 9.064 μs | 7.97 KB |

<!-- benchmarks:raw-comparison-ef-core:end -->

#### `ComparisonBuildCostBenchmarks`: 50 IDs, one operation is one generator run or one emit of the compilation

<!-- benchmarks:raw-comparison-build-cost:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| EmitNone | 1.00 | 571.2 μs | 680.81 KB |
| EmitIds | 388.79 | 221,797.9 μs | 40983.32 KB |
| EmitStronglyTyped | 266.58 | 152,078.0 μs | 30767.78 KB |
| EmitVogen | 703.05 | 401,074.2 μs | 86957.91 KB |
| GeneratorRunIds | 1.00 | 3,408.3 μs | 5647.43 KB |
| GeneratorRunStronglyTyped | 0.36 | 1,225.7 μs | 4422.56 KB |
| GeneratorRunVogen | 93.01 | 315,517.6 μs | 120533.44 KB |

<!-- benchmarks:raw-comparison-build-cost:end -->

</details>

## Sources

- NetEvolve.Ids: [README](../README.md), [package README](../src/NetEvolve.Ids/README.md), [rules](rules/usage) and the code in this repository.
- StronglyTypedId: [README at tag `v1.0.0-beta08`](https://github.com/andrewlock/StronglyTypedId/blob/v1.0.0-beta08/README.md), [templates](https://github.com/andrewlock/StronglyTypedId/tree/v1.0.0-beta08/src/StronglyTypedIds.Templates), [diagnostics](https://github.com/andrewlock/StronglyTypedId/tree/v1.0.0-beta08/src/StronglyTypedIds/Diagnostics) and the [NuGet package](https://www.nuget.org/packages/StronglyTypedId/1.0.0-beta08).
- Vogen: [documentation at tag `8.0.7`](https://github.com/SteveDunn/Vogen/tree/8.0.7/docs/site/Writerside/topics), in particular [FAQ](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/FAQ.md), [Configuration](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Configuration.md), [Overriding methods](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/tutorials/Overriding-methods.md), [`CastOperator`](https://github.com/SteveDunn/Vogen/blob/8.0.7/src/Vogen.SharedTypes/CastOperator.cs), [Integration](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Integration.md), [Analyzer rules](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Analyzer-Rules.md), [Swagger](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/how-to/Use-in-Swagger.md), [logging](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/tutorials/Working-with-logging-frameworks.md), [conversion mechanisms](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/how-to/conversion-mechanisms.md), the generator source at that tag and the [NuGet package](https://www.nuget.org/packages/Vogen/8.0.7).
