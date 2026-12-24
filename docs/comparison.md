# Comparison with StronglyTypedId and Vogen

[StronglyTypedId](https://github.com/andrewlock/StronglyTypedId) (Andrew Lock), [Vogen](https://github.com/SteveDunn/Vogen) (Steve Dunn) and NetEvolve.Ids are source generators that remove primitive obsession in .NET. StronglyTypedId and Vogen were read on 2026-12-08, NetEvolve.Ids on 2026-12-23.

## Summary

- **NetEvolve.Ids**: IDs as structs with 11 backing types and integrations that are detected from the project references.
- **StronglyTypedId**: IDs as structs with user-defined templates for custom code and custom backing types, for any target framework.
- **Vogen**: general value objects (struct, class, record) with validation, normalization, pre-set instances and any wrapped type.

| Library | Version | Released | Note |
|---------|---------|----------|------|
| NetEvolve.Ids | 0.44.22 | 2026-12-23 | code and READMEs of this repository at commit `837efaf` |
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
| Validation | ✅ `Validate` method | 🟡 `string` rejects `null` | ✅ `Validate` method |
| Normalization | ✅ `NormalizeInput` method | ❌ | ✅ |
| Pre-set instances | ✅ `[IdInstance]` | ❌ | ✅ |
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
| Creation that reports instead of throwing | 🟡 `TryCreate`, with `NormalizeInput` or `Validate` | ❌ | ✅ `TryFrom` |
| `IsEmpty` | ✅ | ❌ | ❌ |
| `IFormattable`, `ISpanFormattable`, `IUtf8SpanFormattable` | ✅ | ✅ | ✅ |
| `IParsable<T>`, `ISpanParsable<T>`, `IUtf8SpanParsable<T>` | ✅ | ✅ | ✅ |
| `IConvertible` | ❌ | ❌ | ✅ |
| Explicit conversions to and from the raw value | ✅ | ❌ | ✅ default |
| Implicit conversions to and from the raw value | ❌ | ❌ | 🟡 opt-in `CastOperator.Implicit` |
| `New()` for `Guid` | ✅ `CreateVersion7()`, `NewGuid()` on .NET 8 | ✅ `NewGuid()` | 🟡 opt-in `FromNewGuid()` |
| `New()` for `Ulid` | ✅ | ❌ | ❌ |

### Validation and normalization

For an ID and a value object that declare `NormalizeInput` and `Validate`[^vogen-read]:

| Case | NetEvolve.Ids | Vogen |
|---|---|---|
| Entity Framework Core read | neither method runs, the stored value is returned | both run: an invalid stored value throws `ValueObjectValidationException`, another form is normalized |
| Invalid value in the constructor or `From` | `ArgumentException` | `ValueObjectValidationException` |
| Invalid value in `Parse` | `FormatException` | `ValueObjectValidationException` |
| Invalid value in `TryParse`, `TryCreate` / `TryFrom` | `false` | `false` |
| Invalid value in a JSON read | `JsonException` with the message of `Validate` | `JsonException` with the validation exception inside |

[^vogen-read]: Vogen as read in the source that 8.0.7 generates for a struct with `Conversions.Default | Conversions.EfCoreValueConverter`.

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
| Analyzer rules | 16 | 4 | 35 |
| Code fixes | ✅ | ✅ | ✅ |
| Consuming project | .NET 8+, C# 11+ | any target | any target, C# 6+ |
| Minimum SDK | .NET SDK 8, full feature support with .NET 10 | .NET SDK 7 | not verified |
| Roslyn builds in the package | 4.4 to 4.12, 5.0, 5.6 | not verified | 4.4 to 4.12 |
| Run-time assembly | none | optional, can be excluded | `Vogen.SharedTypes.dll`, 18 KB |
| NativeAOT | 🟡 tested: System.Text.Json, MessagePack | not verified | 🟡 documented, not tested here |

## When to choose which

- **NetEvolve.Ids**: IDs of the supported backing types in .NET 8+ projects that use several integrations, picked up from the references.
- **StronglyTypedId**: IDs that need custom generated code or custom backing types, or projects older than .NET 8.
- **Vogen**: class or record types, or wrapped types other than IDs.

## Benchmarks

<!--
Generated tables: every table of this section sits between a marker pair named
benchmarks:KEY:start and benchmarks:KEY:end (written as HTML comments). The tables
between the markers are generated and must not be edited by hand. Headings and
text outside the markers are maintained by hand. Keys:
ratio-equality, ratio-format-parse, ratio-json-efcore, ratio-hooks, build-cost, environment,
raw-comparison-equality, raw-comparison-hash-code, raw-comparison-dictionary-lookup,
raw-comparison-span-format, raw-comparison-parse, raw-comparison-json,
raw-comparison-ef-core, raw-comparison-hook, raw-comparison-hook-ef-core,
raw-comparison-build-cost.
-->

Each library is declared as its documentation recommends: `[Id<T>]`; `[StronglyTypedId(Template.Int)]` with the `int-efcore`, `guid-efcore` and `string-efcore` templates for EF Core; `[ValueObject<T>(conversions: Conversions.Default | Conversions.EfCoreValueConverter)]` created with `From`. "Vogen without validation" is the same declaration compiled with the documented switch `VOGEN_NO_VALIDATION`, which removes the initialization check Vogen includes by default; it lives in `benchmarks/NetEvolve.Ids.Benchmarks.VogenNoValidation`. Types are `int`, `System.Guid` and `string` where the operation applies. The classes are the `Comparison*` classes of `benchmarks/NetEvolve.Ids.Benchmarks`, listed in [benchmarks.md](benchmarks.md#comparison-with-stronglytypedid-and-vogen).

### Ratio to the raw value

Raw = 1.00 in every row; lower is faster. Compare ratios inside a table, not times across tables.

#### Equality, hash code, dictionary lookup

<!-- benchmarks:ratio-equality:start -->

| Operation, type | NetEvolve.Ids | StronglyTypedId | Vogen | Vogen without validation |
|---|---:|---:|---:|---:|
| Equals, `int` | 1.08 | 1.06 | 1.87 | 1.07 |
| Equals, `Guid` | 0.97 | 0.94 | 1.84 | 0.93 |
| Equals, `string` | 0.84 | 0.85 | 0.95 | 0.82 |
| GetHashCode, `int` | 1.01 | 1.00 | 1.04 | 1.00 |
| GetHashCode, `Guid` | 0.99 | 1.61 | 1.91 | 1.56 |
| GetHashCode, `string` | 0.97 | 0.96 | 0.98 | 0.96 |
| Dictionary lookup, `int` | 1.05 | 1.04 | 1.14 | 0.99 |
| Dictionary lookup, `Guid` | 1.04 | 1.00 | 1.36 | 0.97 |
| Dictionary lookup, `string` | 1.69 | 1.68 | 1.78 | 1.72 |

<!-- benchmarks:ratio-equality:end -->

#### Format and parse

<!-- benchmarks:ratio-format-parse:start -->

| Operation, type | NetEvolve.Ids | StronglyTypedId | Vogen | Vogen without validation |
|---|---:|---:|---:|---:|
| TryFormat to UTF-8, `int` | 1.00 | 0.97 | 0.96 | 0.96 |
| TryFormat to UTF-8, `Guid` | 1.06 | 1.15 | 1.22 | 1.15 |
| TryFormat to chars, `int` | 1.00 | 1.00 | 1.05 | 1.05 |
| TryFormat to chars, `Guid` | 1.00 | 1.16 | 1.14 | 1.13 |
| Parse, `int` | 1.00 | 0.99 | 1.01 | 1.00 |
| Parse, `Guid` | 1.22 | 1.23 | 1.35 | 1.22 |

<!-- benchmarks:ratio-format-parse:end -->

#### System.Text.Json and EF Core

<!-- benchmarks:ratio-json-efcore:start -->

| Operation, type | NetEvolve.Ids | StronglyTypedId | Vogen | Vogen without validation |
|---|---:|---:|---:|---:|
| JSON read, `int` | 1.08 | 1.05 | 2.93 | 2.98 |
| JSON write, `int` | 1.08 | 0.98 | 2.07 | 1.99 |
| JSON read, `Guid` | 1.13 | 1.04 | 1.12 | 1.04 |
| JSON write, `Guid` | 1.04 | 1.01 | 1.09 | 1.03 |
| JSON read, `string` | 1.02 | 1.00 | 0.99 | 1.04 |
| JSON write, `string` | 1.00 | 0.99 | 1.00 | 0.98 |
| EF Core query, `int` | 1.06 | 1.10 | 1.09 | 1.13 |
| EF Core query, `Guid` | 1.03 | 1.05 | 1.05 | 1.04 |
| EF Core query, `string` | 1.00 | 1.01 | 1.00 | 0.99 |

<!-- benchmarks:ratio-json-efcore:end -->

† standard deviation above 10 % of the mean: the ratio of a marked cell is not a difference. A group whose raw baseline is noisy is left out of the ratio tables; its figures are in the raw tables below.

#### IDs with `NormalizeInput` and `Validate`

NetEvolve.Ids and Vogen with the same rules, written once in `CheckRules`: an `int` greater than 0, a `Guid` that is not empty, a `string` that is trimmed and has 1 to 64 characters. The raw value applies the same rules by hand. Every row takes a valid, already normalized input. The EF Core raw row does not check the value it reads.

<!-- benchmarks:ratio-hooks:start -->

| Operation, type | NetEvolve.Ids | Vogen |
|---|---:|---:|
| Create, `Guid` | 0.98 | 0.97 |
| Create, `string` | 0.64 | 0.70 |
| TryCreate, `Guid` | 1.08 | 1.15 |
| TryCreate, `string` | 1.02 | 0.94 |
| Parse, `int` | 0.92 | 1.01 |
| Parse, `Guid` | 1.55 | 1.61 |
| Parse, `string` | 1.10 | 1.00 |
| JSON read, `int` | 1.11 | 3.06 |
| JSON read, `Guid` | 1.01 | 1.12 |
| JSON read, `string` | 1.05 | 1.08 |
| EF Core query, `int` | 0.98 | 0.99 |
| EF Core query, `Guid` | 1.09 | 1.09 |
| EF Core query, `string` | 1.00 | 0.99 |

<!-- benchmarks:ratio-hooks:end -->

### Build cost

50 IDs (`int`, `System.Guid`, `string` in turn). "Generator run" is the first run on a fresh driver; "emit" parses the generated sources and compiles single-threaded. NetEvolve.Ids is set to TypeConverter and System.Text.Json only (`[assembly: IdAutoGeneration(false)]`), the defaults of the other two. The generators ran as incremental generators in the compiler API, not through an IDE or the other analyzers of each package.

<!-- benchmarks:build-cost:start -->

| | NetEvolve.Ids | StronglyTypedId | Vogen | No generator |
|---|---:|---:|---:|---:|
| Generator run, ms | 3.527 | 1.315 | 323.389 | |
| Generator run, MB allocated | 5.55 | 4.32 | 117.70 | |
| Emit, ms | 241.364 | 161.399 | 425.255 | 0.588 |
| Emit, MB allocated | 40.17 | 30.08 | 84.90 | 0.66 |
| Generated files | 53 | 53 | 51 | |
| Generated characters | 496,033 | 518,735 | 1,435,881 | |

<!-- benchmarks:build-cost:end -->

### Environment

On Mondays and Thursdays a workflow reruns the comparison benchmarks on a GitHub-hosted runner, which other jobs share, and rewrites the content between the `benchmarks` markers. The block below names the date, commit and machine of the tables: compare the ratios, not the absolute times.

<!-- benchmarks:environment:start -->

| | |
|---|---|
| Date | 2026-12-24 |
| Benchmark sources | commit `1849327` |
| Command | `dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*Comparison*"`, the full default job, in-process |
| BenchmarkDotNet | 0.15.8, `InProcessEmitToolchain` |
| Runtime | .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT; SDK 11.0.101 |
| Machine | AMD EPYC 9V45, 1 CPU, 4 logical and 2 physical cores, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon) |
| Load average (1, 5, 15 minutes) | 1.81 0.46 0.15 at the start, 1.06 1.12 1.09 at the end |
| Packages | NetEvolve.Ids from commit `1849327`, StronglyTypedId 1.0.0-beta08, StronglyTypedId.Templates 1.0.0-beta08, Vogen 8.0.7, Microsoft.EntityFrameworkCore.Sqlite 11.0.1 |
| Not measured | .NET 10 (one runtime is measured), the generators in an IDE or with the other analyzers of the packages |

<!-- benchmarks:environment:end -->

<details>
<summary>Raw tables with Mean and Allocated</summary>

Columns: `Ratio` to the raw value, `Mean` per operation, `Allocated` per operation. † marks a standard deviation above 10 % of the mean.

#### `ComparisonEqualityBenchmarks`: `Equals`, one operation is one comparison (`OperationsPerInvoke = 1024`)

<!-- benchmarks:raw-comparison-equality:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 0.4114 ns | 0 B |
| GuidIds | 0.97 | 0.3985 ns | 0 B |
| GuidStronglyTyped | 0.94 | 0.3864 ns | 0 B |
| GuidVogen | 1.84 | 0.7577 ns | 0 B |
| GuidVogenNoValidation | 0.93 | 0.3828 ns | 0 B |
| IntRaw | 1.00 | 0.3439 ns | 0 B |
| IntIds | 1.08 | 0.3698 ns | 0 B |
| IntStronglyTyped | 1.06 | 0.3631 ns | 0 B |
| IntVogen | 1.87 | 0.6442 ns | 0 B |
| IntVogenNoValidation | 1.07 | 0.3663 ns | 0 B |
| StringRaw | 1.00 | 2.5367 ns | 0 B |
| StringIds | 0.84 | 2.1384 ns | 0 B |
| StringStronglyTyped | 0.85 | 2.1565 ns | 0 B |
| StringVogen | 0.95 | 2.4019 ns | 0 B |
| StringVogenNoValidation | 0.82 | 2.0805 ns | 0 B |

<!-- benchmarks:raw-comparison-equality:end -->

#### `ComparisonHashCodeBenchmarks`: `GetHashCode`, one operation is one hash

<!-- benchmarks:raw-comparison-hash-code:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 0.3254 ns | 0 B |
| GuidIds | 0.99 | 0.3220 ns | 0 B |
| GuidStronglyTyped | 1.61 | 0.5226 ns | 0 B |
| GuidVogen | 1.91 | 0.6212 ns | 0 B |
| GuidVogenNoValidation | 1.56 | 0.5059 ns | 0 B |
| IntRaw | 1.00 | 0.2387 ns | 0 B |
| IntIds | 1.01 | 0.2415 ns | 0 B |
| IntStronglyTyped | 1.00 | 0.2395 ns | 0 B |
| IntVogen | 1.04 | 0.2493 ns | 0 B |
| IntVogenNoValidation | 1.00 | 0.2385 ns | 0 B |
| StringRaw | 1.00 | 13.8793 ns | 0 B |
| StringIds | 0.97 | 13.5073 ns | 0 B |
| StringStronglyTyped | 0.96 | 13.2544 ns | 0 B |
| StringVogen | 0.98 | 13.5581 ns | 0 B |
| StringVogenNoValidation | 0.96 | 13.2676 ns | 0 B |

<!-- benchmarks:raw-comparison-hash-code:end -->

#### `ComparisonDictionaryLookupBenchmarks`: lookup in a `Dictionary<T, int>` of 1024 keys, one operation is one lookup

<!-- benchmarks:raw-comparison-dictionary-lookup:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 2.307 ns | 0 B |
| GuidIds | 1.04 | 2.400 ns | 0 B |
| GuidStronglyTyped | 1.00 | 2.296 ns | 0 B |
| GuidVogen | 1.36 | 3.141 ns | 0 B |
| GuidVogenNoValidation | 0.97 | 2.244 ns | 0 B |
| IntRaw | 1.00 | 1.491 ns | 0 B |
| IntIds | 1.05 | 1.566 ns | 0 B |
| IntStronglyTyped | 1.04 | 1.543 ns | 0 B |
| IntVogen | 1.14 | 1.697 ns | 0 B |
| IntVogenNoValidation | 0.99 | 1.479 ns | 0 B |
| StringRaw | 1.00 | 14.959 ns | 0 B |
| StringIds | 1.69 | 25.327 ns | 0 B |
| StringStronglyTyped | 1.68 | 25.165 ns | 0 B |
| StringVogen | 1.78 | 26.542 ns | 0 B |
| StringVogenNoValidation | 1.72 | 25.645 ns | 0 B |

<!-- benchmarks:raw-comparison-dictionary-lookup:end -->

#### `ComparisonSpanFormatBenchmarks`: `TryFormat` into a `Span<char>` and a `Span<byte>` (UTF-8), one operation is one value

<!-- benchmarks:raw-comparison-span-format:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRawBytes | 1.00 | 1.478 ns | 0 B |
| GuidIdsBytes | 1.06 | 1.563 ns | 0 B |
| GuidStronglyTypedBytes | 1.15 | 1.704 ns | 0 B |
| GuidVogenBytes | 1.22 | 1.805 ns | 0 B |
| GuidVogenNoValidationBytes | 1.15 | 1.700 ns | 0 B |
| GuidRawChars | 1.00 | 1.724 ns | 0 B |
| GuidIdsChars | 1.00 | 1.726 ns | 0 B |
| GuidStronglyTypedChars | 1.16 | 1.991 ns | 0 B |
| GuidVogenChars | 1.14 | 1.973 ns | 0 B |
| GuidVogenNoValidationChars | 1.13 | 1.944 ns | 0 B |
| IntRawBytes | 1.00 | 5.803 ns | 0 B |
| IntIdsBytes | 1.00 | 5.807 ns | 0 B |
| IntStronglyTypedBytes | 0.97 | 5.631 ns | 0 B |
| IntVogenBytes | 0.96 | 5.562 ns | 0 B |
| IntVogenNoValidationBytes | 0.96 | 5.581 ns | 0 B |
| IntRawChars | 1.00 | 5.699 ns | 0 B |
| IntIdsChars | 1.00 | 5.723 ns | 0 B |
| IntStronglyTypedChars | 1.00 | 5.723 ns | 0 B |
| IntVogenChars | 1.05 | 5.965 ns | 0 B |
| IntVogenNoValidationChars | 1.05 | 5.988 ns | 0 B |

<!-- benchmarks:raw-comparison-span-format:end -->

#### `ComparisonParseBenchmarks`: `ISpanParsable<T>.Parse` of a `ReadOnlySpan<char>`, one operation is one value

<!-- benchmarks:raw-comparison-parse:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 23.641 ns | 0 B |
| GuidIds | 1.22 | 28.925 ns | 0 B |
| GuidStronglyTyped | 1.23 | 29.040 ns | 0 B |
| GuidVogen | 1.35 | 31.922 ns | 0 B |
| GuidVogenNoValidation | 1.22 | 28.829 ns | 0 B |
| IntRaw | 1.00 | 7.787 ns | 0 B |
| IntIds | 1.00 | 7.801 ns | 0 B |
| IntStronglyTyped | 0.99 | 7.740 ns | 0 B |
| IntVogen | 1.01 | 7.878 ns | 0 B |
| IntVogenNoValidation | 1.00 | 7.768 ns | 0 B |

<!-- benchmarks:raw-comparison-parse:end -->

#### `ComparisonJsonBenchmarks`: System.Text.Json, the `Write` rows serialize into a reused buffer, the other rows deserialize prepared bytes

<!-- benchmarks:raw-comparison-json:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 43.87 ns | 0 B |
| GuidIds | 1.13 | 49.69 ns | 0 B |
| GuidStronglyTyped | 1.04 | 45.80 ns | 0 B |
| GuidVogen | 1.12 | 48.90 ns | 0 B |
| GuidVogenNoValidation | 1.04 | 45.62 ns | 0 B |
| GuidRawWrite | 1.00 | 15.79 ns | 0 B |
| GuidIdsWrite | 1.04 | 16.35 ns | 0 B |
| GuidStronglyTypedWrite | 1.01 | 15.97 ns | 0 B |
| GuidVogenWrite | 1.09 | 17.29 ns | 0 B |
| GuidVogenNoValidationWrite | 1.03 | 16.25 ns | 0 B |
| IntRaw | 1.00 | 35.62 ns | 0 B |
| IntIds | 1.08 | 38.35 ns | 0 B |
| IntStronglyTyped | 1.05 | 37.30 ns | 0 B |
| IntVogen | 2.93 | 104.43 ns | 0 B |
| IntVogenNoValidation | 2.98 | 106.24 ns | 0 B |
| IntRawWrite | 1.00 | 18.58 ns | 0 B |
| IntIdsWrite | 1.08 | 20.01 ns | 0 B |
| IntStronglyTypedWrite | 0.98 | 18.12 ns | 0 B |
| IntVogenWrite | 2.07 | 38.51 ns | 0 B |
| IntVogenNoValidationWrite | 1.99 | 36.98 ns | 0 B |
| StringRaw | 1.00 | 39.14 ns | 80 B |
| StringIds | 1.02 | 39.76 ns | 80 B |
| StringStronglyTyped | 1.00 | 39.32 ns | 80 B |
| StringVogen | 0.99 | 38.88 ns | 80 B |
| StringVogenNoValidation | 1.04 | 40.78 ns | 80 B |
| StringRawWrite | 1.00 | 19.81 ns | 0 B |
| StringIdsWrite | 1.00 | 19.85 ns | 0 B |
| StringStronglyTypedWrite | 0.99 | 19.61 ns | 0 B |
| StringVogenWrite | 1.00 | 19.76 ns | 0 B |
| StringVogenNoValidationWrite | 0.98 | 19.44 ns | 0 B |

<!-- benchmarks:raw-comparison-json:end -->

#### `ComparisonEfCoreBenchmarks`: one query by key on in-memory SQLite, one operation is one query

<!-- benchmarks:raw-comparison-ef-core:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 8.898 μs | 8.03 KB |
| GuidIds | 1.03 | 9.208 μs | 8.06 KB |
| GuidStronglyTyped | 1.05 | 9.358 μs | 8.1 KB |
| GuidVogen | 1.05 | 9.328 μs | 8.08 KB |
| GuidVogenNoValidation | 1.04 | 9.281 μs | 8.13 KB |
| IntRaw | 1.00 | 8.470 μs | 7.61 KB |
| IntIds | 1.06 | 8.977 μs | 7.76 KB |
| IntStronglyTyped | 1.10 | 9.275 μs | 7.8 KB |
| IntVogen | 1.09 | 9.246 μs | 7.76 KB |
| IntVogenNoValidation | 1.13 | 9.569 μs | 7.82 KB |
| StringRaw | 1.00 | 9.752 μs | 7.91 KB |
| StringIds | 1.00 | 9.779 μs | 7.89 KB |
| StringStronglyTyped | 1.01 | 9.865 μs | 7.95 KB |
| StringVogen | 1.00 | 9.755 μs | 7.93 KB |
| StringVogenNoValidation | 0.99 | 9.646 μs | 7.97 KB |

<!-- benchmarks:raw-comparison-ef-core:end -->

#### `ComparisonHookBenchmarks`: IDs with `NormalizeInput` and `Validate`, one operation is one value

<!-- benchmarks:raw-comparison-hook:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRawCreate | 1.00 | 5.6549 ns | 0 B |
| GuidIdsCreate | 0.98 | 5.5385 ns | 0 B |
| GuidVogenCreate | 0.97 | 5.4946 ns | 0 B |
| GuidRawJson | 1.00 | 50.4547 ns | 0 B |
| GuidIdsJson | 1.01 | 51.1464 ns | 0 B |
| GuidVogenJson | 1.12 | 56.3394 ns | 0 B |
| GuidRawParse | 1.00 | 19.8686 ns | 0 B |
| GuidIdsParse | 1.55 | 30.7980 ns | 0 B |
| GuidVogenParse | 1.61 | 31.9927 ns | 0 B |
| GuidRawTryCreate | 1.00 | 4.7196 ns | 0 B |
| GuidIdsTryCreate | 1.08 | 5.1161 ns | 0 B |
| GuidVogenTryCreate | 1.15 | 5.4343 ns | 0 B |
| IntRawCreate † | ? | 0.0172 ns | 0 B |
| IntIdsCreate † | ? | 0.0072 ns | 0 B |
| IntVogenCreate † | ? | 0.0005 ns | 0 B |
| IntRawJson | 1.00 | 31.4161 ns | 0 B |
| IntIdsJson | 1.11 | 34.7874 ns | 0 B |
| IntVogenJson | 3.06 | 96.0129 ns | 0 B |
| IntRawParse | 1.00 | 5.2863 ns | 0 B |
| IntIdsParse | 0.92 | 4.8801 ns | 0 B |
| IntVogenParse | 1.01 | 5.3183 ns | 0 B |
| IntRawTryCreate † | ? | 0.0030 ns | 0 B |
| IntIdsTryCreate † | ? | 0.0004 ns | 0 B |
| IntVogenTryCreate † | ? | 0.0084 ns | 0 B |
| StringRawCreate | 1.00 | 0.6877 ns | 0 B |
| StringIdsCreate | 0.64 | 0.4407 ns | 0 B |
| StringVogenCreate | 0.70 | 0.4816 ns | 0 B |
| StringRawJson | 1.00 | 39.0052 ns | 80 B |
| StringIdsJson | 1.05 | 40.7668 ns | 80 B |
| StringVogenJson | 1.08 | 42.0955 ns | 80 B |
| StringRawParse | 1.00 | 0.6878 ns | 0 B |
| StringIdsParse | 1.10 | 0.7569 ns | 0 B |
| StringVogenParse | 1.00 | 0.6832 ns | 0 B |
| StringRawTryCreate | 1.01 | 0.7241 ns | 0 B |
| StringIdsTryCreate | 1.02 | 0.7369 ns | 0 B |
| StringVogenTryCreate | 0.94 | 0.6761 ns | 0 B |

<!-- benchmarks:raw-comparison-hook:end -->

#### `ComparisonHookEfCoreBenchmarks`: one query by key on in-memory SQLite, one operation is one query

<!-- benchmarks:raw-comparison-hook-ef-core:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 8.902 μs | 8.03 KB |
| GuidIds | 1.09 | 9.671 μs | 8.36 KB |
| GuidVogen | 1.09 | 9.695 μs | 8.08 KB |
| IntRaw | 1.00 | 9.025 μs | 7.61 KB |
| IntIds | 0.98 | 8.856 μs | 7.76 KB |
| IntVogen | 0.99 | 8.969 μs | 7.76 KB |
| StringRaw | 1.00 | 9.253 μs | 7.91 KB |
| StringIds | 1.00 | 9.292 μs | 7.89 KB |
| StringVogen | 0.99 | 9.159 μs | 7.93 KB |

<!-- benchmarks:raw-comparison-hook-ef-core:end -->

#### `ComparisonBuildCostBenchmarks`: 50 IDs, one operation is one generator run or one emit of the compilation

<!-- benchmarks:raw-comparison-build-cost:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| EmitNone | 1.00 | 588.4 μs | 680.88 KB |
| EmitIds | 410.64 | 241,363.9 μs | 41129.9 KB |
| EmitStronglyTyped | 274.59 | 161,399.3 μs | 30805.43 KB |
| EmitVogen | 723.49 | 425,254.6 μs | 86933.45 KB |
| GeneratorRunIds | 1.00 | 3,526.6 μs | 5681.2 KB |
| GeneratorRunStronglyTyped | 0.37 | 1,314.6 μs | 4421.85 KB |
| GeneratorRunVogen | 91.76 | 323,389.2 μs | 120520.36 KB |

<!-- benchmarks:raw-comparison-build-cost:end -->

</details>

## Sources

- NetEvolve.Ids: [README](../README.md), [package README](../src/NetEvolve.Ids/README.md), [rules](rules/usage) and the code in this repository.
- StronglyTypedId: [README at tag `v1.0.0-beta08`](https://github.com/andrewlock/StronglyTypedId/blob/v1.0.0-beta08/README.md), [templates](https://github.com/andrewlock/StronglyTypedId/tree/v1.0.0-beta08/src/StronglyTypedIds.Templates), [diagnostics](https://github.com/andrewlock/StronglyTypedId/tree/v1.0.0-beta08/src/StronglyTypedIds/Diagnostics) and the [NuGet package](https://www.nuget.org/packages/StronglyTypedId/1.0.0-beta08).
- Vogen: [documentation at tag `8.0.7`](https://github.com/SteveDunn/Vogen/tree/8.0.7/docs/site/Writerside/topics), in particular [FAQ](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/FAQ.md), [Configuration](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Configuration.md), [Overriding methods](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/tutorials/Overriding-methods.md), [`CastOperator`](https://github.com/SteveDunn/Vogen/blob/8.0.7/src/Vogen.SharedTypes/CastOperator.cs), [Integration](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Integration.md), [Analyzer rules](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Analyzer-Rules.md), [Swagger](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/how-to/Use-in-Swagger.md), [logging](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/tutorials/Working-with-logging-frameworks.md), [conversion mechanisms](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/how-to/conversion-mechanisms.md), the generator source at that tag and the [NuGet package](https://www.nuget.org/packages/Vogen/8.0.7).
