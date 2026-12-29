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
| Analyzer rules | 17 | 4 | 35 |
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
| Equals, `int` | 1.00 | 0.99 | 1.78 | 1.12 |
| Equals, `Guid` | 0.98 | 0.98 | 1.69 | 1.09 |
| Equals, `string` | 0.85 | 0.85 | 0.92 | 0.85 |
| GetHashCode, `int` | 1.00 | 1.00 | 0.96 | 1.07 |
| GetHashCode, `Guid` | 1.00 | 2.45 | 2.55 | 2.39 |
| GetHashCode, `string` | 0.99 | 0.99 | 0.98 | 0.98 |
| Dictionary lookup, `int` | 0.99 | 0.98 | 1.19 | 0.98 |
| Dictionary lookup, `Guid` | 1.00 | 1.01 | 1.34 | 1.02 |
| Dictionary lookup, `string` | 1.74 | 1.75 | 1.78 | 1.74 |

<!-- benchmarks:ratio-equality:end -->

#### Format and parse

<!-- benchmarks:ratio-format-parse:start -->

| Operation, type | NetEvolve.Ids | StronglyTypedId | Vogen | Vogen without validation |
|---|---:|---:|---:|---:|
| TryFormat to UTF-8, `int` | 1.00 | 1.00 | 1.01 | 1.00 |
| TryFormat to UTF-8, `Guid` | 1.14 | 1.42 | 1.21 | 1.15 |
| TryFormat to chars, `int` | 1.00 | 1.01 | 1.00 | 0.99 |
| TryFormat to chars, `Guid` | 0.97 | 1.23 | 1.25 | 1.21 |
| Parse, `int` | 1.00 | 1.00 | 1.00 | 1.00 |
| Parse, `Guid` | 1.18 | 1.18 | 1.41 | 1.18 |

<!-- benchmarks:ratio-format-parse:end -->

#### System.Text.Json and EF Core

<!-- benchmarks:ratio-json-efcore:start -->

| Operation, type | NetEvolve.Ids | StronglyTypedId | Vogen | Vogen without validation |
|---|---:|---:|---:|---:|
| JSON read, `int` | 1.06 | 1.03 | 2.91 | 2.91 |
| JSON write, `int` | 1.05 | 1.01 | 1.99 | 1.99 |
| JSON read, `Guid` | 1.07 | 1.02 | 1.10 | 1.01 |
| JSON write, `Guid` | 1.03 | 0.99 | 1.05 | 1.00 |
| JSON read, `string` | 1.35 | 1.09 | 1.03 | 1.03 |
| JSON write, `string` | 0.96 | 0.96 | 0.97 | 0.97 |
| EF Core query, `int` | 1.02 | 1.02 | 1.03 | 1.02 |
| EF Core query, `Guid` | 1.00 | 1.01 | 1.02 | 1.02 |
| EF Core query, `string` | 0.97 | 0.97 | 0.98 | 0.99 |

<!-- benchmarks:ratio-json-efcore:end -->

† standard deviation above 10 % of the mean: the ratio of a marked cell is not a difference. A group whose raw baseline is noisy is left out of the ratio tables; its figures are in the raw tables below.

#### IDs with `NormalizeInput` and `Validate`

NetEvolve.Ids and Vogen with the same rules, written once in `CheckRules`: an `int` greater than 0, a `Guid` that is not empty, a `string` that is trimmed and has 1 to 64 characters. The raw value applies the same rules by hand. Every row takes a valid, already normalized input. The EF Core raw row does not check the value it reads.

<!-- benchmarks:ratio-hooks:start -->

| Operation, type | NetEvolve.Ids | Vogen |
|---|---:|---:|
| Create, `int` | ? † | ? † |
| Create, `Guid` | 1.00 | 1.23 |
| Create, `string` | 1.71 | 0.98 |
| TryCreate, `Guid` | 1.08 | 1.15 |
| TryCreate, `string` | 0.94 | 0.99 |
| Parse, `int` | 1.04 | 1.05 |
| Parse, `Guid` | 1.48 | 1.50 |
| Parse, `string` | 0.78 | 1.28 |
| JSON read, `int` | 1.08 | 3.07 |
| JSON read, `Guid` | 1.02 | 1.03 |
| JSON read, `string` | 0.98 | 0.98 |
| EF Core query, `int` | 1.02 | 1.01 |
| EF Core query, `Guid` | 1.03 | 1.05 |
| EF Core query, `string` | 0.97 | 0.96 |

<!-- benchmarks:ratio-hooks:end -->

### Build cost

50 IDs (`int`, `System.Guid`, `string` in turn). "Generator run" is the first run on a fresh driver; "emit" parses the generated sources and compiles single-threaded. NetEvolve.Ids is set to TypeConverter and System.Text.Json only (`[assembly: IdAutoGeneration(false)]`), the defaults of the other two. The generators ran as incremental generators in the compiler API, not through an IDE or the other analyzers of each package.

<!-- benchmarks:build-cost:start -->

| | NetEvolve.Ids | StronglyTypedId | Vogen | No generator |
|---|---:|---:|---:|---:|
| Generator run, ms | 4.441 | 1.852 | 395.033 | |
| Generator run, MB allocated | 4.59 | 4.32 | 117.71 | |
| Emit, ms | 322.223 | 215.036 | 597.013 | 0.859 |
| Emit, MB allocated | 40.31 | 30.27 | 84.84 | 0.67 |
| Generated files | 53 | 53 | 51 | |
| Generated characters | 496,033 | 518,735 | 1,435,881 | |

<!-- benchmarks:build-cost:end -->

### Environment

On Mondays and Thursdays a workflow reruns the comparison benchmarks on a GitHub-hosted runner, which other jobs share, and rewrites the content between the `benchmarks` markers. The block below names the date, commit and machine of the tables: compare the ratios, not the absolute times.

<!-- benchmarks:environment:start -->

| | |
|---|---|
| Date | 2026-12-29 |
| Benchmark sources | commit `7a021a9` |
| Command | `dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*Comparison*"`, the full default job, in-process |
| BenchmarkDotNet | 0.15.8, `InProcessEmitToolchain` |
| Runtime | .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT; SDK 11.0.101 |
| Machine | AMD EPYC 9V74, 1 CPU, 4 logical and 2 physical cores, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon) |
| Load average (1, 5, 15 minutes) | 2.09 0.63 0.22 at the start, 1.11 1.11 1.09 at the end |
| Packages | NetEvolve.Ids from commit `7a021a9`, StronglyTypedId 1.0.0-beta08, StronglyTypedId.Templates 1.0.0-beta08, Vogen 8.0.7, Microsoft.EntityFrameworkCore.Sqlite 11.0.1 |
| Not measured | .NET 10 (one runtime is measured), the generators in an IDE or with the other analyzers of the packages |

<!-- benchmarks:environment:end -->

<details>
<summary>Raw tables with Mean and Allocated</summary>

Columns: `Ratio` to the raw value, `Mean` per operation, `Allocated` per operation. † marks a standard deviation above 10 % of the mean.

#### `ComparisonEqualityBenchmarks`: `Equals`, one operation is one comparison (`OperationsPerInvoke = 1024`)

<!-- benchmarks:raw-comparison-equality:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 0.5900 ns | 0 B |
| GuidIds | 0.98 | 0.5770 ns | 0 B |
| GuidStronglyTyped | 0.98 | 0.5774 ns | 0 B |
| GuidVogen | 1.69 | 0.9950 ns | 0 B |
| GuidVogenNoValidation | 1.09 | 0.6459 ns | 0 B |
| IntRaw | 1.00 | 0.5646 ns | 0 B |
| IntIds | 1.00 | 0.5626 ns | 0 B |
| IntStronglyTyped | 0.99 | 0.5604 ns | 0 B |
| IntVogen | 1.78 | 1.0074 ns | 0 B |
| IntVogenNoValidation | 1.12 | 0.6303 ns | 0 B |
| StringRaw | 1.00 | 3.5841 ns | 0 B |
| StringIds | 0.85 | 3.0350 ns | 0 B |
| StringStronglyTyped | 0.85 | 3.0541 ns | 0 B |
| StringVogen | 0.92 | 3.3138 ns | 0 B |
| StringVogenNoValidation | 0.85 | 3.0459 ns | 0 B |

<!-- benchmarks:raw-comparison-equality:end -->

#### `ComparisonHashCodeBenchmarks`: `GetHashCode`, one operation is one hash

<!-- benchmarks:raw-comparison-hash-code:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 0.5538 ns | 0 B |
| GuidIds | 1.00 | 0.5526 ns | 0 B |
| GuidStronglyTyped | 2.45 | 1.3577 ns | 0 B |
| GuidVogen | 2.55 | 1.4148 ns | 0 B |
| GuidVogenNoValidation | 2.39 | 1.3252 ns | 0 B |
| IntRaw | 1.00 | 0.2972 ns | 0 B |
| IntIds | 1.00 | 0.2979 ns | 0 B |
| IntStronglyTyped | 1.00 | 0.2980 ns | 0 B |
| IntVogen | 0.96 | 0.2839 ns | 0 B |
| IntVogenNoValidation | 1.07 | 0.3170 ns | 0 B |
| StringRaw | 1.00 | 18.1106 ns | 0 B |
| StringIds | 0.99 | 17.8502 ns | 0 B |
| StringStronglyTyped | 0.99 | 17.8567 ns | 0 B |
| StringVogen | 0.98 | 17.8284 ns | 0 B |
| StringVogenNoValidation | 0.98 | 17.8010 ns | 0 B |

<!-- benchmarks:raw-comparison-hash-code:end -->

#### `ComparisonDictionaryLookupBenchmarks`: lookup in a `Dictionary<T, int>` of 1024 keys, one operation is one lookup

<!-- benchmarks:raw-comparison-dictionary-lookup:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 3.854 ns | 0 B |
| GuidIds | 1.00 | 3.864 ns | 0 B |
| GuidStronglyTyped | 1.01 | 3.900 ns | 0 B |
| GuidVogen | 1.34 | 5.183 ns | 0 B |
| GuidVogenNoValidation | 1.02 | 3.919 ns | 0 B |
| IntRaw | 1.00 | 2.254 ns | 0 B |
| IntIds | 0.99 | 2.225 ns | 0 B |
| IntStronglyTyped | 0.98 | 2.209 ns | 0 B |
| IntVogen | 1.19 | 2.676 ns | 0 B |
| IntVogenNoValidation | 0.98 | 2.209 ns | 0 B |
| StringRaw | 1.00 | 17.290 ns | 0 B |
| StringIds | 1.74 | 30.033 ns | 0 B |
| StringStronglyTyped | 1.75 | 30.197 ns | 0 B |
| StringVogen | 1.78 | 30.846 ns | 0 B |
| StringVogenNoValidation | 1.74 | 30.111 ns | 0 B |

<!-- benchmarks:raw-comparison-dictionary-lookup:end -->

#### `ComparisonSpanFormatBenchmarks`: `TryFormat` into a `Span<char>` and a `Span<byte>` (UTF-8), one operation is one value

<!-- benchmarks:raw-comparison-span-format:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRawBytes | 1.00 | 1.910 ns | 0 B |
| GuidIdsBytes | 1.14 | 2.177 ns | 0 B |
| GuidStronglyTypedBytes | 1.42 | 2.720 ns | 0 B |
| GuidVogenBytes | 1.21 | 2.306 ns | 0 B |
| GuidVogenNoValidationBytes | 1.15 | 2.194 ns | 0 B |
| GuidRawChars | 1.00 | 2.203 ns | 0 B |
| GuidIdsChars | 0.97 | 2.145 ns | 0 B |
| GuidStronglyTypedChars | 1.23 | 2.717 ns | 0 B |
| GuidVogenChars | 1.25 | 2.762 ns | 0 B |
| GuidVogenNoValidationChars | 1.21 | 2.666 ns | 0 B |
| IntRawBytes | 1.00 | 7.860 ns | 0 B |
| IntIdsBytes | 1.00 | 7.863 ns | 0 B |
| IntStronglyTypedBytes | 1.00 | 7.839 ns | 0 B |
| IntVogenBytes | 1.01 | 7.949 ns | 0 B |
| IntVogenNoValidationBytes | 1.00 | 7.826 ns | 0 B |
| IntRawChars | 1.00 | 8.098 ns | 0 B |
| IntIdsChars | 1.00 | 8.109 ns | 0 B |
| IntStronglyTypedChars | 1.01 | 8.172 ns | 0 B |
| IntVogenChars | 1.00 | 8.067 ns | 0 B |
| IntVogenNoValidationChars | 0.99 | 8.048 ns | 0 B |

<!-- benchmarks:raw-comparison-span-format:end -->

#### `ComparisonParseBenchmarks`: `ISpanParsable<T>.Parse` of a `ReadOnlySpan<char>`, one operation is one value

<!-- benchmarks:raw-comparison-parse:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 29.75 ns | 0 B |
| GuidIds | 1.18 | 35.00 ns | 0 B |
| GuidStronglyTyped | 1.18 | 35.07 ns | 0 B |
| GuidVogen | 1.41 | 41.89 ns | 0 B |
| GuidVogenNoValidation | 1.18 | 35.02 ns | 0 B |
| IntRaw | 1.00 | 11.45 ns | 0 B |
| IntIds | 1.00 | 11.41 ns | 0 B |
| IntStronglyTyped | 1.00 | 11.43 ns | 0 B |
| IntVogen | 1.00 | 11.50 ns | 0 B |
| IntVogenNoValidation | 1.00 | 11.44 ns | 0 B |

<!-- benchmarks:raw-comparison-parse:end -->

#### `ComparisonJsonBenchmarks`: System.Text.Json, the `Write` rows serialize into a reused buffer, the other rows deserialize prepared bytes

<!-- benchmarks:raw-comparison-json:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 67.62 ns | 0 B |
| GuidIds | 1.07 | 72.68 ns | 0 B |
| GuidStronglyTyped | 1.02 | 69.06 ns | 0 B |
| GuidVogen | 1.10 | 74.23 ns | 0 B |
| GuidVogenNoValidation | 1.01 | 68.32 ns | 0 B |
| GuidRawWrite | 1.00 | 24.53 ns | 0 B |
| GuidIdsWrite | 1.03 | 25.21 ns | 0 B |
| GuidStronglyTypedWrite | 0.99 | 24.29 ns | 0 B |
| GuidVogenWrite | 1.05 | 25.79 ns | 0 B |
| GuidVogenNoValidationWrite | 1.00 | 24.43 ns | 0 B |
| IntRaw | 1.00 | 51.19 ns | 0 B |
| IntIds | 1.06 | 54.46 ns | 0 B |
| IntStronglyTyped | 1.03 | 52.80 ns | 0 B |
| IntVogen | 2.91 | 148.83 ns | 0 B |
| IntVogenNoValidation | 2.91 | 148.83 ns | 0 B |
| IntRawWrite | 1.00 | 29.29 ns | 0 B |
| IntIdsWrite | 1.05 | 30.76 ns | 0 B |
| IntStronglyTypedWrite | 1.01 | 29.56 ns | 0 B |
| IntVogenWrite | 1.99 | 58.23 ns | 0 B |
| IntVogenNoValidationWrite | 1.99 | 58.29 ns | 0 B |
| StringRaw | 1.00 | 57.21 ns | 80 B |
| StringIds | 1.35 | 77.00 ns | 80 B |
| StringStronglyTyped | 1.09 | 62.47 ns | 80 B |
| StringVogen | 1.03 | 59.21 ns | 80 B |
| StringVogenNoValidation | 1.03 | 59.16 ns | 80 B |
| StringRawWrite | 1.00 | 32.72 ns | 0 B |
| StringIdsWrite | 0.96 | 31.48 ns | 0 B |
| StringStronglyTypedWrite | 0.96 | 31.54 ns | 0 B |
| StringVogenWrite | 0.97 | 31.59 ns | 0 B |
| StringVogenNoValidationWrite | 0.97 | 31.84 ns | 0 B |

<!-- benchmarks:raw-comparison-json:end -->

#### `ComparisonEfCoreBenchmarks`: one query by key on in-memory SQLite, one operation is one query

<!-- benchmarks:raw-comparison-ef-core:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 14.88 μs | 8 KB |
| GuidIds | 1.00 | 14.82 μs | 8.03 KB |
| GuidStronglyTyped | 1.01 | 15.07 μs | 8.07 KB |
| GuidVogen | 1.02 | 15.19 μs | 8.05 KB |
| GuidVogenNoValidation | 1.02 | 15.16 μs | 8.09 KB |
| IntRaw | 1.00 | 13.81 μs | 7.58 KB |
| IntIds | 1.02 | 14.14 μs | 7.73 KB |
| IntStronglyTyped | 1.02 | 14.08 μs | 7.77 KB |
| IntVogen | 1.03 | 14.18 μs | 7.73 KB |
| IntVogenNoValidation | 1.02 | 14.11 μs | 7.79 KB |
| StringRaw | 1.00 | 15.29 μs | 7.88 KB |
| StringIds | 0.97 | 14.87 μs | 7.86 KB |
| StringStronglyTyped | 0.97 | 14.81 μs | 7.92 KB |
| StringVogen | 0.98 | 15.01 μs | 7.9 KB |
| StringVogenNoValidation | 0.99 | 15.20 μs | 7.94 KB |

<!-- benchmarks:raw-comparison-ef-core:end -->

#### `ComparisonHookBenchmarks`: IDs with `NormalizeInput` and `Validate`, one operation is one value

<!-- benchmarks:raw-comparison-hook:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRawCreate | 1.00 | 7.8715 ns | 0 B |
| GuidIdsCreate | 1.00 | 7.8747 ns | 0 B |
| GuidVogenCreate | 1.23 | 9.6737 ns | 0 B |
| GuidRawJson | 1.00 | 76.7774 ns | 0 B |
| GuidIdsJson | 1.02 | 78.2265 ns | 0 B |
| GuidVogenJson | 1.03 | 79.1938 ns | 0 B |
| GuidRawParse | 1.00 | 23.3471 ns | 0 B |
| GuidIdsParse | 1.48 | 34.6388 ns | 0 B |
| GuidVogenParse | 1.50 | 34.9503 ns | 0 B |
| GuidRawTryCreate | 1.00 | 7.3327 ns | 0 B |
| GuidIdsTryCreate | 1.08 | 7.8903 ns | 0 B |
| GuidVogenTryCreate | 1.15 | 8.4630 ns | 0 B |
| IntRawCreate | ? | 0.0000 ns | 0 B |
| IntIdsCreate † | ? | 0.0031 ns | 0 B |
| IntVogenCreate † | ? | 0.0017 ns | 0 B |
| IntRawJson | 1.00 | 46.1609 ns | 0 B |
| IntIdsJson | 1.08 | 49.9743 ns | 0 B |
| IntVogenJson | 3.07 | 141.5085 ns | 0 B |
| IntRawParse | 1.00 | 6.4809 ns | 0 B |
| IntIdsParse | 1.04 | 6.7363 ns | 0 B |
| IntVogenParse | 1.05 | 6.8047 ns | 0 B |
| IntRawTryCreate † | ? | 0.0019 ns | 0 B |
| IntIdsTryCreate † | ? | 0.0022 ns | 0 B |
| IntVogenTryCreate † | ? | 0.0001 ns | 0 B |
| StringRawCreate | 1.00 | 0.8167 ns | 0 B |
| StringIdsCreate | 1.71 | 1.3956 ns | 0 B |
| StringVogenCreate | 0.98 | 0.7998 ns | 0 B |
| StringRawJson | 1.00 | 59.9318 ns | 80 B |
| StringIdsJson | 0.98 | 59.0185 ns | 80 B |
| StringVogenJson | 0.98 | 58.9645 ns | 80 B |
| StringRawParse | 1.00 | 1.0746 ns | 0 B |
| StringIdsParse | 0.78 | 0.8316 ns | 0 B |
| StringVogenParse | 1.28 | 1.3655 ns | 0 B |
| StringRawTryCreate | 1.00 | 0.8325 ns | 0 B |
| StringIdsTryCreate | 0.94 | 0.7847 ns | 0 B |
| StringVogenTryCreate | 0.99 | 0.8229 ns | 0 B |

<!-- benchmarks:raw-comparison-hook:end -->

#### `ComparisonHookEfCoreBenchmarks`: one query by key on in-memory SQLite, one operation is one query

<!-- benchmarks:raw-comparison-hook-ef-core:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 14.86 μs | 8 KB |
| GuidIds | 1.03 | 15.24 μs | 8.03 KB |
| GuidVogen | 1.05 | 15.59 μs | 8.05 KB |
| IntRaw | 1.00 | 14.13 μs | 7.58 KB |
| IntIds | 1.02 | 14.47 μs | 7.73 KB |
| IntVogen | 1.01 | 14.23 μs | 7.73 KB |
| StringRaw | 1.00 | 15.50 μs | 7.88 KB |
| StringIds | 0.97 | 15.01 μs | 7.86 KB |
| StringVogen | 0.96 | 14.87 μs | 7.9 KB |

<!-- benchmarks:raw-comparison-hook-ef-core:end -->

#### `ComparisonBuildCostBenchmarks`: 50 IDs, one operation is one generator run or one emit of the compilation

<!-- benchmarks:raw-comparison-build-cost:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| EmitNone | 1.00 | 858.6 μs | 681.12 KB |
| EmitIds | 375.29 | 322,223.1 μs | 41277.94 KB |
| EmitStronglyTyped | 250.45 | 215,035.8 μs | 30993.4 KB |
| EmitVogen | 695.33 | 597,012.7 μs | 86874.68 KB |
| GeneratorRunIds | 1.00 | 4,440.5 μs | 4704.16 KB |
| GeneratorRunStronglyTyped | 0.42 | 1,852.3 μs | 4421 KB |
| GeneratorRunVogen | 88.98 | 395,033.4 μs | 120540.13 KB |

<!-- benchmarks:raw-comparison-build-cost:end -->

</details>

## Sources

- NetEvolve.Ids: [README](../README.md), [package README](../src/NetEvolve.Ids/README.md), [rules](rules/usage) and the code in this repository.
- StronglyTypedId: [README at tag `v1.0.0-beta08`](https://github.com/andrewlock/StronglyTypedId/blob/v1.0.0-beta08/README.md), [templates](https://github.com/andrewlock/StronglyTypedId/tree/v1.0.0-beta08/src/StronglyTypedIds.Templates), [diagnostics](https://github.com/andrewlock/StronglyTypedId/tree/v1.0.0-beta08/src/StronglyTypedIds/Diagnostics) and the [NuGet package](https://www.nuget.org/packages/StronglyTypedId/1.0.0-beta08).
- Vogen: [documentation at tag `8.0.7`](https://github.com/SteveDunn/Vogen/tree/8.0.7/docs/site/Writerside/topics), in particular [FAQ](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/FAQ.md), [Configuration](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Configuration.md), [Overriding methods](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/tutorials/Overriding-methods.md), [`CastOperator`](https://github.com/SteveDunn/Vogen/blob/8.0.7/src/Vogen.SharedTypes/CastOperator.cs), [Integration](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Integration.md), [Analyzer rules](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Analyzer-Rules.md), [Swagger](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/how-to/Use-in-Swagger.md), [logging](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/tutorials/Working-with-logging-frameworks.md), [conversion mechanisms](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/how-to/conversion-mechanisms.md), the generator source at that tag and the [NuGet package](https://www.nuget.org/packages/Vogen/8.0.7).
