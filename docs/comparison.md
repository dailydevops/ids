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
| Equals, `int` | 1.00 | 1.00 | 1.62 | 1.02 |
| Equals, `Guid` | 0.90 | 0.89 | 1.57 | 1.01 |
| Equals, `string` | 0.85 | 0.85 | 0.93 | 0.85 |
| GetHashCode, `int` | 1.00 | 1.00 | 0.95 | 1.02 |
| GetHashCode, `Guid` | 0.98 | 2.41 | 2.51 | 2.35 |
| GetHashCode, `string` | 0.99 | 0.99 | 0.99 | 0.99 |
| Dictionary lookup, `int` | 0.98 | 0.99 | 1.19 | 0.98 |
| Dictionary lookup, `Guid` | 1.00 | 1.01 | 1.35 | 1.01 |
| Dictionary lookup, `string` | 1.77 | 1.79 | 1.81 | 1.77 |

<!-- benchmarks:ratio-equality:end -->

#### Format and parse

<!-- benchmarks:ratio-format-parse:start -->

| Operation, type | NetEvolve.Ids | StronglyTypedId | Vogen | Vogen without validation |
|---|---:|---:|---:|---:|
| TryFormat to UTF-8, `int` | 0.99 | 1.00 | 1.01 | 0.99 |
| TryFormat to UTF-8, `Guid` | 0.88 | 1.03 | 1.22 | 1.02 |
| TryFormat to chars, `int` | 1.00 | 1.00 | 1.01 | 1.00 |
| TryFormat to chars, `Guid` | 0.96 | 1.23 | 1.24 | 1.24 |
| Parse, `int` | 1.01 | 1.01 | 1.00 | 1.01 |
| Parse, `Guid` | 1.18 | 1.18 | 1.41 | 1.18 |

<!-- benchmarks:ratio-format-parse:end -->

#### System.Text.Json and EF Core

<!-- benchmarks:ratio-json-efcore:start -->

| Operation, type | NetEvolve.Ids | StronglyTypedId | Vogen | Vogen without validation |
|---|---:|---:|---:|---:|
| JSON read, `int` | 1.07 | 1.05 | 2.92 | 2.93 |
| JSON write, `int` | 1.03 | 0.99 | 2.00 | 1.97 |
| JSON read, `Guid` | 1.06 | 1.14 | 1.08 | 1.01 |
| JSON write, `Guid` | 1.02 | 0.99 | 1.06 | 1.02 |
| JSON read, `string` | 1.04 | 1.03 | 1.04 | 1.03 |
| JSON write, `string` | 0.97 | 0.98 | 0.97 | 1.00 |
| EF Core query, `int` | 0.99 | 1.01 | 1.01 | 1.03 |
| EF Core query, `Guid` | 1.02 | 1.02 | 1.03 | 1.04 |
| EF Core query, `string` | 0.98 | 0.99 | 0.97 | 1.01 |

<!-- benchmarks:ratio-json-efcore:end -->

† standard deviation above 10 % of the mean: the ratio of a marked cell is not a difference. A group whose raw baseline is noisy is left out of the ratio tables; its figures are in the raw tables below.

#### IDs with `NormalizeInput` and `Validate`

NetEvolve.Ids and Vogen with the same rules, written once in `CheckRules`: an `int` greater than 0, a `Guid` that is not empty, a `string` that is trimmed and has 1 to 64 characters. The raw value applies the same rules by hand. Every row takes a valid, already normalized input. The EF Core raw row does not check the value it reads.

<!-- benchmarks:ratio-hooks:start -->

<!-- benchmarks:ratio-hooks:end -->

### Build cost

50 IDs (`int`, `System.Guid`, `string` in turn). "Generator run" is the first run on a fresh driver; "emit" parses the generated sources and compiles single-threaded. NetEvolve.Ids is set to TypeConverter and System.Text.Json only (`[assembly: IdAutoGeneration(false)]`), the defaults of the other two. The generators ran as incremental generators in the compiler API, not through an IDE or the other analyzers of each package.

<!-- benchmarks:build-cost:start -->

| | NetEvolve.Ids | StronglyTypedId | Vogen | No generator |
|---|---:|---:|---:|---:|
| Generator run, ms | 4.074 | 1.897 | 385.740 | |
| Generator run, MB allocated | 5.52 | 4.32 | 117.71 | |
| Emit, ms | 309.877 | 207.907 | 588.510 | 0.846 |
| Emit, MB allocated | 40.08 | 30.04 | 84.61 | 0.66 |
| Generated files | 53 | 53 | 51 | |
| Generated characters | 494,742 | 518,735 | 1,435,881 | |

<!-- benchmarks:build-cost:end -->

### Environment

On Mondays and Thursdays a workflow reruns the comparison benchmarks on a GitHub-hosted runner, which other jobs share, and rewrites the content between the `benchmarks` markers. The block below names the date, commit and machine of the tables: compare the ratios, not the absolute times.

<!-- benchmarks:environment:start -->

| | |
|---|---|
| Date | 2026-12-23 |
| Benchmark sources | commit `1887d40` |
| Command | `dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*Comparison*"`, the full default job, in-process |
| BenchmarkDotNet | 0.15.8, `InProcessEmitToolchain` |
| Runtime | .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT; SDK 11.0.101 |
| Machine | AMD EPYC 9V74, 1 CPU, 4 logical and 2 physical cores, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon) |
| Load average (1, 5, 15 minutes) | 0.39 0.11 0.04 at the start, 1.09 1.10 1.07 at the end |
| Packages | NetEvolve.Ids from commit `1887d40`, StronglyTypedId 1.0.0-beta08, StronglyTypedId.Templates 1.0.0-beta08, Vogen 8.0.7, Microsoft.EntityFrameworkCore.Sqlite 11.0.1 |
| Not measured | .NET 10 (one runtime is measured), the generators in an IDE or with the other analyzers of the packages |

<!-- benchmarks:environment:end -->

<details>
<summary>Raw tables with Mean and Allocated</summary>

Columns: `Ratio` to the raw value, `Mean` per operation, `Allocated` per operation. † marks a standard deviation above 10 % of the mean.

#### `ComparisonEqualityBenchmarks`: `Equals`, one operation is one comparison (`OperationsPerInvoke = 1024`)

<!-- benchmarks:raw-comparison-equality:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 0.6434 ns | 0 B |
| GuidIds | 0.90 | 0.5787 ns | 0 B |
| GuidStronglyTyped | 0.89 | 0.5712 ns | 0 B |
| GuidVogen | 1.57 | 1.0130 ns | 0 B |
| GuidVogenNoValidation | 1.01 | 0.6526 ns | 0 B |
| IntRaw | 1.00 | 0.6210 ns | 0 B |
| IntIds | 1.00 | 0.6203 ns | 0 B |
| IntStronglyTyped | 1.00 | 0.6206 ns | 0 B |
| IntVogen | 1.62 | 1.0076 ns | 0 B |
| IntVogenNoValidation | 1.02 | 0.6308 ns | 0 B |
| StringRaw | 1.00 | 3.5858 ns | 0 B |
| StringIds | 0.85 | 3.0507 ns | 0 B |
| StringStronglyTyped | 0.85 | 3.0543 ns | 0 B |
| StringVogen | 0.93 | 3.3310 ns | 0 B |
| StringVogenNoValidation | 0.85 | 3.0566 ns | 0 B |

<!-- benchmarks:raw-comparison-equality:end -->

#### `ComparisonHashCodeBenchmarks`: `GetHashCode`, one operation is one hash

<!-- benchmarks:raw-comparison-hash-code:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 0.5629 ns | 0 B |
| GuidIds | 0.98 | 0.5528 ns | 0 B |
| GuidStronglyTyped | 2.41 | 1.3580 ns | 0 B |
| GuidVogen | 2.51 | 1.4141 ns | 0 B |
| GuidVogenNoValidation | 2.35 | 1.3237 ns | 0 B |
| IntRaw | 1.00 | 0.2974 ns | 0 B |
| IntIds | 1.00 | 0.2964 ns | 0 B |
| IntStronglyTyped | 1.00 | 0.2977 ns | 0 B |
| IntVogen | 0.95 | 0.2828 ns | 0 B |
| IntVogenNoValidation | 1.02 | 0.3047 ns | 0 B |
| StringRaw | 1.00 | 18.0446 ns | 0 B |
| StringIds | 0.99 | 17.7812 ns | 0 B |
| StringStronglyTyped | 0.99 | 17.7877 ns | 0 B |
| StringVogen | 0.99 | 17.8069 ns | 0 B |
| StringVogenNoValidation | 0.99 | 17.7902 ns | 0 B |

<!-- benchmarks:raw-comparison-hash-code:end -->

#### `ComparisonDictionaryLookupBenchmarks`: lookup in a `Dictionary<T, int>` of 1024 keys, one operation is one lookup

<!-- benchmarks:raw-comparison-dictionary-lookup:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 3.835 ns | 0 B |
| GuidIds | 1.00 | 3.841 ns | 0 B |
| GuidStronglyTyped | 1.01 | 3.881 ns | 0 B |
| GuidVogen | 1.35 | 5.183 ns | 0 B |
| GuidVogenNoValidation | 1.01 | 3.861 ns | 0 B |
| IntRaw | 1.00 | 2.250 ns | 0 B |
| IntIds | 0.98 | 2.212 ns | 0 B |
| IntStronglyTyped | 0.99 | 2.217 ns | 0 B |
| IntVogen | 1.19 | 2.671 ns | 0 B |
| IntVogenNoValidation | 0.98 | 2.212 ns | 0 B |
| StringRaw | 1.00 | 16.947 ns | 0 B |
| StringIds | 1.77 | 30.027 ns | 0 B |
| StringStronglyTyped | 1.79 | 30.294 ns | 0 B |
| StringVogen | 1.81 | 30.734 ns | 0 B |
| StringVogenNoValidation | 1.77 | 29.989 ns | 0 B |

<!-- benchmarks:raw-comparison-dictionary-lookup:end -->

#### `ComparisonSpanFormatBenchmarks`: `TryFormat` into a `Span<char>` and a `Span<byte>` (UTF-8), one operation is one value

<!-- benchmarks:raw-comparison-span-format:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRawBytes | 1.00 | 2.181 ns | 0 B |
| GuidIdsBytes | 0.88 | 1.910 ns | 0 B |
| GuidStronglyTypedBytes | 1.03 | 2.245 ns | 0 B |
| GuidVogenBytes | 1.22 | 2.658 ns | 0 B |
| GuidVogenNoValidationBytes | 1.02 | 2.227 ns | 0 B |
| GuidRawChars | 1.00 | 2.245 ns | 0 B |
| GuidIdsChars | 0.96 | 2.147 ns | 0 B |
| GuidStronglyTypedChars | 1.23 | 2.762 ns | 0 B |
| GuidVogenChars | 1.24 | 2.785 ns | 0 B |
| GuidVogenNoValidationChars | 1.24 | 2.781 ns | 0 B |
| IntRawBytes | 1.00 | 7.945 ns | 0 B |
| IntIdsBytes | 0.99 | 7.871 ns | 0 B |
| IntStronglyTypedBytes | 1.00 | 7.967 ns | 0 B |
| IntVogenBytes | 1.01 | 8.002 ns | 0 B |
| IntVogenNoValidationBytes | 0.99 | 7.895 ns | 0 B |
| IntRawChars | 1.00 | 7.953 ns | 0 B |
| IntIdsChars | 1.00 | 7.933 ns | 0 B |
| IntStronglyTypedChars | 1.00 | 7.962 ns | 0 B |
| IntVogenChars | 1.01 | 8.005 ns | 0 B |
| IntVogenNoValidationChars | 1.00 | 7.971 ns | 0 B |

<!-- benchmarks:raw-comparison-span-format:end -->

#### `ComparisonParseBenchmarks`: `ISpanParsable<T>.Parse` of a `ReadOnlySpan<char>`, one operation is one value

<!-- benchmarks:raw-comparison-parse:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 29.75 ns | 0 B |
| GuidIds | 1.18 | 35.12 ns | 0 B |
| GuidStronglyTyped | 1.18 | 35.25 ns | 0 B |
| GuidVogen | 1.41 | 42.02 ns | 0 B |
| GuidVogenNoValidation | 1.18 | 35.22 ns | 0 B |
| IntRaw | 1.00 | 11.43 ns | 0 B |
| IntIds | 1.01 | 11.54 ns | 0 B |
| IntStronglyTyped | 1.01 | 11.52 ns | 0 B |
| IntVogen | 1.00 | 11.45 ns | 0 B |
| IntVogenNoValidation | 1.01 | 11.55 ns | 0 B |

<!-- benchmarks:raw-comparison-parse:end -->

#### `ComparisonJsonBenchmarks`: System.Text.Json, the `Write` rows serialize into a reused buffer, the other rows deserialize prepared bytes

<!-- benchmarks:raw-comparison-json:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 67.15 ns | 0 B |
| GuidIds | 1.06 | 71.40 ns | 0 B |
| GuidStronglyTyped | 1.14 | 76.68 ns | 0 B |
| GuidVogen | 1.08 | 72.81 ns | 0 B |
| GuidVogenNoValidation | 1.01 | 67.63 ns | 0 B |
| GuidRawWrite | 1.00 | 23.92 ns | 0 B |
| GuidIdsWrite | 1.02 | 24.50 ns | 0 B |
| GuidStronglyTypedWrite | 0.99 | 23.75 ns | 0 B |
| GuidVogenWrite | 1.06 | 25.40 ns | 0 B |
| GuidVogenNoValidationWrite | 1.02 | 24.29 ns | 0 B |
| IntRaw | 1.00 | 51.40 ns | 0 B |
| IntIds | 1.07 | 55.06 ns | 0 B |
| IntStronglyTyped | 1.05 | 53.76 ns | 0 B |
| IntVogen | 2.92 | 149.92 ns | 0 B |
| IntVogenNoValidation | 2.93 | 150.56 ns | 0 B |
| IntRawWrite | 1.00 | 29.91 ns | 0 B |
| IntIdsWrite | 1.03 | 30.76 ns | 0 B |
| IntStronglyTypedWrite | 0.99 | 29.69 ns | 0 B |
| IntVogenWrite | 2.00 | 59.67 ns | 0 B |
| IntVogenNoValidationWrite | 1.97 | 59.07 ns | 0 B |
| StringRaw | 1.00 | 57.84 ns | 80 B |
| StringIds | 1.04 | 60.29 ns | 80 B |
| StringStronglyTyped | 1.03 | 59.30 ns | 80 B |
| StringVogen | 1.04 | 59.97 ns | 80 B |
| StringVogenNoValidation | 1.03 | 59.47 ns | 80 B |
| StringRawWrite | 1.00 | 33.00 ns | 0 B |
| StringIdsWrite | 0.97 | 31.85 ns | 0 B |
| StringStronglyTypedWrite | 0.98 | 32.46 ns | 0 B |
| StringVogenWrite | 0.97 | 31.85 ns | 0 B |
| StringVogenNoValidationWrite | 1.00 | 33.03 ns | 0 B |

<!-- benchmarks:raw-comparison-json:end -->

#### `ComparisonEfCoreBenchmarks`: one query by key on in-memory SQLite, one operation is one query

<!-- benchmarks:raw-comparison-ef-core:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 14.71 μs | 8.03 KB |
| GuidIds | 1.02 | 14.96 μs | 8.06 KB |
| GuidStronglyTyped | 1.02 | 14.97 μs | 8.1 KB |
| GuidVogen | 1.03 | 15.19 μs | 8.08 KB |
| GuidVogenNoValidation | 1.04 | 15.34 μs | 8.13 KB |
| IntRaw | 1.00 | 13.89 μs | 7.61 KB |
| IntIds | 0.99 | 13.70 μs | 7.76 KB |
| IntStronglyTyped | 1.01 | 13.97 μs | 7.8 KB |
| IntVogen | 1.01 | 14.07 μs | 7.76 KB |
| IntVogenNoValidation | 1.03 | 14.25 μs | 7.82 KB |
| StringRaw | 1.00 | 15.00 μs | 7.91 KB |
| StringIds | 0.98 | 14.71 μs | 7.89 KB |
| StringStronglyTyped | 0.99 | 14.83 μs | 7.95 KB |
| StringVogen | 0.97 | 14.62 μs | 7.93 KB |
| StringVogenNoValidation | 1.01 | 15.08 μs | 8.27 KB |

<!-- benchmarks:raw-comparison-ef-core:end -->

#### `ComparisonHookBenchmarks`: IDs with `NormalizeInput` and `Validate`, one operation is one value

<!-- benchmarks:raw-comparison-hook:start -->

<!-- benchmarks:raw-comparison-hook:end -->

#### `ComparisonHookEfCoreBenchmarks`: one query by key on in-memory SQLite, one operation is one query

<!-- benchmarks:raw-comparison-hook-ef-core:start -->

<!-- benchmarks:raw-comparison-hook-ef-core:end -->

#### `ComparisonBuildCostBenchmarks`: 50 IDs, one operation is one generator run or one emit of the compilation

<!-- benchmarks:raw-comparison-build-cost:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| EmitNone | 1.00 | 845.7 μs | 680.91 KB |
| EmitIds | 366.51 | 309,877.2 μs | 41038.26 KB |
| EmitStronglyTyped | 245.90 | 207,907.0 μs | 30762.95 KB |
| EmitVogen | 696.06 | 588,509.9 μs | 86639.29 KB |
| GeneratorRunIds | 1.00 | 4,073.9 μs | 5648.32 KB |
| GeneratorRunStronglyTyped | 0.47 | 1,897.0 μs | 4421.24 KB |
| GeneratorRunVogen | 94.79 | 385,739.8 μs | 120531.41 KB |

<!-- benchmarks:raw-comparison-build-cost:end -->

</details>

## Sources

- NetEvolve.Ids: [README](../README.md), [package README](../src/NetEvolve.Ids/README.md), [rules](rules/usage) and the code in this repository.
- StronglyTypedId: [README at tag `v1.0.0-beta08`](https://github.com/andrewlock/StronglyTypedId/blob/v1.0.0-beta08/README.md), [templates](https://github.com/andrewlock/StronglyTypedId/tree/v1.0.0-beta08/src/StronglyTypedIds.Templates), [diagnostics](https://github.com/andrewlock/StronglyTypedId/tree/v1.0.0-beta08/src/StronglyTypedIds/Diagnostics) and the [NuGet package](https://www.nuget.org/packages/StronglyTypedId/1.0.0-beta08).
- Vogen: [documentation at tag `8.0.7`](https://github.com/SteveDunn/Vogen/tree/8.0.7/docs/site/Writerside/topics), in particular [FAQ](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/FAQ.md), [Configuration](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Configuration.md), [Overriding methods](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/tutorials/Overriding-methods.md), [`CastOperator`](https://github.com/SteveDunn/Vogen/blob/8.0.7/src/Vogen.SharedTypes/CastOperator.cs), [Integration](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Integration.md), [Analyzer rules](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Analyzer-Rules.md), [Swagger](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/how-to/Use-in-Swagger.md), [logging](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/tutorials/Working-with-logging-frameworks.md), [conversion mechanisms](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/how-to/conversion-mechanisms.md), the generator source at that tag and the [NuGet package](https://www.nuget.org/packages/Vogen/8.0.7).
