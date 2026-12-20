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
| Equals, `int` | 1.11 | 1.09 | 2.06 | 1.42 |
| Equals, `Guid` | 1.00 | 0.91 | 1.87 | 0.91 |
| Equals, `string` | 1.00 | 1.11 | 1.20 | 1.05 |
| GetHashCode, `int` | 1.00 | 1.00 | 1.39 | 1.00 |
| GetHashCode, `Guid` | 0.99 | 2.08 | 2.45 | 1.96 |
| GetHashCode, `string` | 1.00 | 1.01 | 1.01 | 1.00 |
| Dictionary lookup, `int` | 1.10 | 1.07 | 1.14 | 1.42 † |
| Dictionary lookup, `Guid` | 0.97 | 1.00 | 1.34 | 0.99 |
| Dictionary lookup, `string` | 1.34 | 1.37 | 1.45 | 1.47 |

<!-- benchmarks:ratio-equality:end -->

#### Format and parse

<!-- benchmarks:ratio-format-parse:start -->

| Operation, type | NetEvolve.Ids | StronglyTypedId | Vogen | Vogen without validation |
|---|---:|---:|---:|---:|
| TryFormat to UTF-8, `int` | 1.00 | 1.00 | 0.97 | 0.89 |
| TryFormat to UTF-8, `Guid` | 0.59 | 0.66 | 0.92 | 0.67 |
| TryFormat to chars, `int` | 1.00 | 1.00 | 1.01 | 1.02 |
| TryFormat to chars, `Guid` | 1.00 | 1.00 | 1.12 | 1.07 |
| Parse, `int` | 1.01 | 1.01 | 1.02 | 1.00 |
| Parse, `Guid` | 1.21 | 1.21 | 1.36 | 1.21 |

<!-- benchmarks:ratio-format-parse:end -->

#### System.Text.Json and EF Core

<!-- benchmarks:ratio-json-efcore:start -->

| Operation, type | NetEvolve.Ids | StronglyTypedId | Vogen | Vogen without validation |
|---|---:|---:|---:|---:|
| JSON read, `int` | 1.06 | 1.05 | 2.89 | 2.89 |
| JSON write, `int` | 1.03 | 0.94 | 2.02 | 1.99 |
| JSON read, `Guid` | 1.05 | 0.99 | 1.04 | 0.99 |
| JSON write, `Guid` | 0.99 | 0.99 | 0.99 | 0.99 |
| JSON read, `string` | 1.08 | 1.05 | 1.03 | 1.05 |
| JSON write, `string` | 1.02 | 0.96 | 0.98 | 0.99 |
| EF Core query, `int` | 1.01 | 1.32 † | 1.19 † | 1.03 |
| EF Core query, `string` | 0.98 | 0.99 | 0.98 | 0.99 |

<!-- benchmarks:ratio-json-efcore:end -->

† standard deviation above 10 % of the mean: the ratio of a marked cell is not a difference. A group whose raw baseline is noisy is left out of the ratio tables; its figures are in the raw tables below.

### Build cost

50 IDs (`int`, `System.Guid`, `string` in turn). "Generator run" is the first run on a fresh driver; "emit" parses the generated sources and compiles single-threaded. NetEvolve.Ids is set to TypeConverter and System.Text.Json only (`[assembly: IdAutoGeneration(false)]`), the defaults of the other two. The generators ran as incremental generators in the compiler API, not through an IDE or the other analyzers of each package.

<!-- benchmarks:build-cost:start -->

| | NetEvolve.Ids | StronglyTypedId | Vogen | No generator |
|---|---:|---:|---:|---:|
| Generator run, ms | 5.055 | 3.259 | 530.102 | |
| Generator run, MB allocated | 4.55 | 4.32 | 117.70 | |
| Emit, ms | 375.131 | 265.023 | 749.603 | 1.294 |
| Emit, MB allocated | 39.55 | 30.09 | 84.55 | 0.67 |
| Generated files | 153 | 53 | 51 | |
| Generated characters | 499,163 | 518,735 | 1,435,881 | |

<!-- benchmarks:build-cost:end -->

### Environment

The tables and the environment block below currently come from one manual run on the shared benchmark machine. On Mondays and Thursdays a workflow rewrites the content between the `benchmarks` markers, the environment block included, from a run on a GitHub-hosted runner, which other jobs share. After such a refresh the machine row names that runner: compare the ratios, not the absolute times.

<!-- benchmarks:environment:start -->

| | |
|---|---|
| Date | 2026-12-08 |
| Benchmark sources | commit `f7d7644` (branch `docs/246-comparison`, base `073ca01`) |
| Command | `dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*Comparison*"`, the full default job, in-process, one process, nothing else benchmarking at the same time |
| BenchmarkDotNet | 0.15.8, `InProcessEmitToolchain` |
| Runtime | .NET 11.0.0 (11.0.0-rc.2.26504.105, 11.0.26.50505), X64 RyuJIT x86-64-v3; SDK 11.0.100-rc.2.26504.105 |
| Machine | Intel Core i7-7567U (Kaby Lake), 1 CPU, 4 logical and 2 physical cores, Linux Debian GNU/Linux 13 (trixie) |
| Load average (1, 5, 15 minutes) | 1.05 1.07 1.18 at the start, 0.99 0.87 0.74 at the end |
| Packages | NetEvolve.Ids from commit `f7d7644`, StronglyTypedId 1.0.0-beta08, StronglyTypedId.Templates 1.0.0-beta08, Vogen 8.0.7, Microsoft.EntityFrameworkCore.Sqlite 11.0.0 |
| Not measured | .NET 10 (one runtime was measured; the full job takes about 53 minutes per runtime), the generators in an IDE or with the other analyzers of the packages |

<!-- benchmarks:environment:end -->

<details>
<summary>Raw tables with Mean and Allocated</summary>

Columns: `Ratio` to the raw value, `Mean` per operation, `Allocated` per operation. † marks a standard deviation above 10 % of the mean.

#### `ComparisonEqualityBenchmarks`: `Equals`, one operation is one comparison (`OperationsPerInvoke = 1024`)

<!-- benchmarks:raw-comparison-equality:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 0.8269 ns | 0 B |
| GuidIds | 1.00 | 0.8234 ns | 0 B |
| GuidStronglyTyped | 0.91 | 0.7485 ns | 0 B |
| GuidVogen | 1.87 | 1.5471 ns | 0 B |
| GuidVogenNoValidation | 0.91 | 0.7560 ns | 0 B |
| IntRaw | 1.00 | 0.5404 ns | 0 B |
| IntIds | 1.11 | 0.5976 ns | 0 B |
| IntStronglyTyped | 1.09 | 0.5882 ns | 0 B |
| IntVogen | 2.06 | 1.1151 ns | 0 B |
| IntVogenNoValidation | 1.42 | 0.7662 ns | 0 B |
| StringRaw | 1.00 | 4.9418 ns | 0 B |
| StringIds | 1.00 | 4.9575 ns | 0 B |
| StringStronglyTyped | 1.11 | 5.4926 ns | 0 B |
| StringVogen | 1.20 | 5.9210 ns | 0 B |
| StringVogenNoValidation | 1.05 | 5.1702 ns | 0 B |

<!-- benchmarks:raw-comparison-equality:end -->

#### `ComparisonHashCodeBenchmarks`: `GetHashCode`, one operation is one hash

<!-- benchmarks:raw-comparison-hash-code:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 0.5410 ns | 0 B |
| GuidIds | 0.99 | 0.5371 ns | 0 B |
| GuidStronglyTyped | 2.08 | 1.1236 ns | 0 B |
| GuidVogen | 2.45 | 1.3236 ns | 0 B |
| GuidVogenNoValidation | 1.96 | 1.0599 ns | 0 B |
| IntRaw | 1.00 | 0.3154 ns | 0 B |
| IntIds | 1.00 | 0.3154 ns | 0 B |
| IntStronglyTyped | 1.00 | 0.3157 ns | 0 B |
| IntVogen | 1.39 | 0.4400 ns | 0 B |
| IntVogenNoValidation | 1.00 | 0.3166 ns | 0 B |
| StringRaw | 1.00 | 20.5135 ns | 0 B |
| StringIds | 1.00 | 20.5073 ns | 0 B |
| StringStronglyTyped | 1.01 | 20.6805 ns | 0 B |
| StringVogen | 1.01 | 20.7541 ns | 0 B |
| StringVogenNoValidation | 1.00 | 20.4738 ns | 0 B |

<!-- benchmarks:raw-comparison-hash-code:end -->

#### `ComparisonDictionaryLookupBenchmarks`: lookup in a `Dictionary<T, int>` of 1024 keys, one operation is one lookup

<!-- benchmarks:raw-comparison-dictionary-lookup:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 4.374 ns | 0 B |
| GuidIds | 0.97 | 4.243 ns | 0 B |
| GuidStronglyTyped | 1.00 | 4.355 ns | 0 B |
| GuidVogen | 1.34 | 5.880 ns | 0 B |
| GuidVogenNoValidation | 0.99 | 4.315 ns | 0 B |
| IntRaw | 1.00 | 3.218 ns | 0 B |
| IntIds | 1.10 | 3.551 ns | 0 B |
| IntStronglyTyped | 1.07 | 3.434 ns | 0 B |
| IntVogen | 1.14 | 3.659 ns | 0 B |
| IntVogenNoValidation † | 1.42 | 4.558 ns | 0 B |
| StringRaw | 1.00 | 27.895 ns | 0 B |
| StringIds | 1.34 | 37.467 ns | 0 B |
| StringStronglyTyped | 1.37 | 38.195 ns | 0 B |
| StringVogen | 1.45 | 40.354 ns | 0 B |
| StringVogenNoValidation | 1.47 | 41.097 ns | 0 B |

<!-- benchmarks:raw-comparison-dictionary-lookup:end -->

#### `ComparisonSpanFormatBenchmarks`: `TryFormat` into a `Span<char>` and a `Span<byte>` (UTF-8), one operation is one value

<!-- benchmarks:raw-comparison-span-format:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRawBytes | 1.00 | 4.135 ns | 0 B |
| GuidIdsBytes | 0.59 | 2.434 ns | 0 B |
| GuidStronglyTypedBytes | 0.66 | 2.748 ns | 0 B |
| GuidVogenBytes | 0.92 | 3.806 ns | 0 B |
| GuidVogenNoValidationBytes | 0.67 | 2.780 ns | 0 B |
| GuidRawChars | 1.00 | 4.065 ns | 0 B |
| GuidIdsChars | 1.00 | 4.065 ns | 0 B |
| GuidStronglyTypedChars | 1.00 | 4.077 ns | 0 B |
| GuidVogenChars | 1.12 | 4.567 ns | 0 B |
| GuidVogenNoValidationChars | 1.07 | 4.348 ns | 0 B |
| IntRawBytes | 1.00 | 10.953 ns | 0 B |
| IntIdsBytes | 1.00 | 10.947 ns | 0 B |
| IntStronglyTypedBytes | 1.00 | 10.941 ns | 0 B |
| IntVogenBytes | 0.97 | 10.658 ns | 0 B |
| IntVogenNoValidationBytes | 0.89 | 9.709 ns | 0 B |
| IntRawChars | 1.00 | 9.368 ns | 0 B |
| IntIdsChars | 1.00 | 9.322 ns | 0 B |
| IntStronglyTypedChars | 1.00 | 9.334 ns | 0 B |
| IntVogenChars | 1.01 | 9.483 ns | 0 B |
| IntVogenNoValidationChars | 1.02 | 9.553 ns | 0 B |

<!-- benchmarks:raw-comparison-span-format:end -->

#### `ComparisonParseBenchmarks`: `ISpanParsable<T>.Parse` of a `ReadOnlySpan<char>`, one operation is one value

<!-- benchmarks:raw-comparison-parse:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 35.87 ns | 0 B |
| GuidIds | 1.21 | 43.56 ns | 0 B |
| GuidStronglyTyped | 1.21 | 43.45 ns | 0 B |
| GuidVogen | 1.36 | 48.75 ns | 0 B |
| GuidVogenNoValidation | 1.21 | 43.23 ns | 0 B |
| IntRaw | 1.00 | 20.70 ns | 0 B |
| IntIds | 1.01 | 20.81 ns | 0 B |
| IntStronglyTyped | 1.01 | 20.81 ns | 0 B |
| IntVogen | 1.02 | 21.16 ns | 0 B |
| IntVogenNoValidation | 1.00 | 20.74 ns | 0 B |

<!-- benchmarks:raw-comparison-parse:end -->

#### `ComparisonJsonBenchmarks`: System.Text.Json, the `Write` rows serialize into a reused buffer, the other rows deserialize prepared bytes

<!-- benchmarks:raw-comparison-json:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 83.27 ns | 0 B |
| GuidIds | 1.05 | 87.20 ns | 0 B |
| GuidStronglyTyped | 0.99 | 82.14 ns | 0 B |
| GuidVogen | 1.04 | 86.47 ns | 0 B |
| GuidVogenNoValidation | 0.99 | 82.75 ns | 0 B |
| GuidRawWrite | 1.00 | 31.56 ns | 0 B |
| GuidIdsWrite | 0.99 | 31.33 ns | 0 B |
| GuidStronglyTypedWrite | 0.99 | 31.26 ns | 0 B |
| GuidVogenWrite | 0.99 | 31.23 ns | 0 B |
| GuidVogenNoValidationWrite | 0.99 | 31.09 ns | 0 B |
| IntRaw | 1.00 | 69.48 ns | 0 B |
| IntIds | 1.06 | 73.54 ns | 0 B |
| IntStronglyTyped | 1.05 | 73.07 ns | 0 B |
| IntVogen | 2.89 | 200.92 ns | 0 B |
| IntVogenNoValidation | 2.89 | 200.95 ns | 0 B |
| IntRawWrite | 1.00 | 39.17 ns | 0 B |
| IntIdsWrite | 1.03 | 40.41 ns | 0 B |
| IntStronglyTypedWrite | 0.94 | 36.64 ns | 0 B |
| IntVogenWrite | 2.02 | 79.26 ns | 0 B |
| IntVogenNoValidationWrite | 1.99 | 78.01 ns | 0 B |
| StringRaw | 1.00 | 81.08 ns | 80 B |
| StringIds | 1.08 | 87.49 ns | 80 B |
| StringStronglyTyped | 1.05 | 84.92 ns | 80 B |
| StringVogen | 1.03 | 83.19 ns | 80 B |
| StringVogenNoValidation | 1.05 | 84.84 ns | 80 B |
| StringRawWrite | 1.00 | 44.92 ns | 0 B |
| StringIdsWrite | 1.02 | 46.03 ns | 0 B |
| StringStronglyTypedWrite | 0.96 | 43.17 ns | 0 B |
| StringVogenWrite | 0.98 | 44.03 ns | 0 B |
| StringVogenNoValidationWrite | 0.99 | 44.60 ns | 0 B |

<!-- benchmarks:raw-comparison-json:end -->

#### `ComparisonEfCoreBenchmarks`: one query by key on in-memory SQLite, one operation is one query

<!-- benchmarks:raw-comparison-ef-core:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw † | 1.10 | 48.11 us | 8.03 KB |
| GuidIds | 0.77 | 33.59 us | 8.06 KB |
| GuidStronglyTyped † | 1.14 | 49.87 us | 8.1 KB |
| GuidVogen | 0.79 | 34.37 us | 8.08 KB |
| GuidVogenNoValidation | 0.77 | 33.49 us | 8.13 KB |
| IntRaw | 1.00 | 31.51 us | 7.61 KB |
| IntIds | 1.01 | 31.95 us | 7.76 KB |
| IntStronglyTyped † | 1.32 | 41.46 us | 7.8 KB |
| IntVogen † | 1.19 | 37.43 us | 7.76 KB |
| IntVogenNoValidation | 1.03 | 32.36 us | 8.12 KB |
| StringRaw | 1.00 | 33.95 us | 7.92 KB |
| StringIds | 0.98 | 33.36 us | 7.89 KB |
| StringStronglyTyped | 0.99 | 33.57 us | 7.95 KB |
| StringVogen | 0.98 | 33.44 us | 7.93 KB |
| StringVogenNoValidation | 0.99 | 33.53 us | 7.97 KB |

<!-- benchmarks:raw-comparison-ef-core:end -->

#### `ComparisonBuildCostBenchmarks`: 50 IDs, one operation is one generator run or one emit of the compilation

<!-- benchmarks:raw-comparison-build-cost:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| EmitNone | 1.00 | 1.294 ms | 681.03 KB |
| EmitIds | 290.50 | 375.131 ms | 40500.31 KB |
| EmitStronglyTyped | 205.23 | 265.023 ms | 30807.96 KB |
| EmitVogen | 580.48 | 749.603 ms | 86583.08 KB |
| GeneratorRunIds | 1.00 | 5.055 ms | 4655.67 KB |
| GeneratorRunStronglyTyped | 0.64 | 3.259 ms | 4421.54 KB |
| GeneratorRunVogen | 104.90 | 530.102 ms | 120524.36 KB |

<!-- benchmarks:raw-comparison-build-cost:end -->

</details>

## Sources

- NetEvolve.Ids: [README](../README.md), [package README](../src/NetEvolve.Ids/README.md), [rules](rules/usage) and the code in this repository.
- StronglyTypedId: [README at tag `v1.0.0-beta08`](https://github.com/andrewlock/StronglyTypedId/blob/v1.0.0-beta08/README.md), [templates](https://github.com/andrewlock/StronglyTypedId/tree/v1.0.0-beta08/src/StronglyTypedIds.Templates), [diagnostics](https://github.com/andrewlock/StronglyTypedId/tree/v1.0.0-beta08/src/StronglyTypedIds/Diagnostics) and the [NuGet package](https://www.nuget.org/packages/StronglyTypedId/1.0.0-beta08).
- Vogen: [documentation at tag `8.0.7`](https://github.com/SteveDunn/Vogen/tree/8.0.7/docs/site/Writerside/topics), in particular [FAQ](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/FAQ.md), [Configuration](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Configuration.md), [Overriding methods](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/tutorials/Overriding-methods.md), [`CastOperator`](https://github.com/SteveDunn/Vogen/blob/8.0.7/src/Vogen.SharedTypes/CastOperator.cs), [Integration](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Integration.md), [Analyzer rules](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Analyzer-Rules.md), [Swagger](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/how-to/Use-in-Swagger.md), [logging](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/tutorials/Working-with-logging-frameworks.md), [conversion mechanisms](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/how-to/conversion-mechanisms.md), the generator source at that tag and the [NuGet package](https://www.nuget.org/packages/Vogen/8.0.7).
