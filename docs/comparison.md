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
| Equals, `int` | 1.00 | 0.94 | 1.95 | 1.30 |
| Equals, `Guid` | 1.00 | 1.00 | 1.69 | 1.00 |
| Equals, `string` | 0.88 | 0.90 | 0.96 | 0.88 |
| GetHashCode, `int` | 1.00 | 1.00 | 1.01 | 1.02 |
| GetHashCode, `Guid` | 0.99 | 2.16 | 2.17 | 2.07 |
| GetHashCode, `string` | 0.99 | 0.99 | 1.00 | 0.99 |
| Dictionary lookup, `int` | 1.04 | 1.04 | 1.27 | 1.04 |
| Dictionary lookup, `Guid` | 1.02 | 1.01 | 1.32 | 1.00 |
| Dictionary lookup, `string` | 1.58 | 1.59 | 1.64 | 1.60 |

<!-- benchmarks:ratio-equality:end -->

#### Format and parse

<!-- benchmarks:ratio-format-parse:start -->

| Operation, type | NetEvolve.Ids | StronglyTypedId | Vogen | Vogen without validation |
|---|---:|---:|---:|---:|
| TryFormat to UTF-8, `int` | 1.01 | 0.98 | 0.96 | 1.00 |
| TryFormat to UTF-8, `Guid` | 1.01 | 1.16 | 1.21 | 1.14 |
| TryFormat to chars, `int` | 0.98 | 1.00 | 0.99 | 0.99 |
| TryFormat to chars, `Guid` | 1.05 | 1.08 | 1.18 | 1.10 |
| Parse, `int` | 1.04 | 0.99 | 1.01 | 1.04 |
| Parse, `Guid` | 1.09 | 1.09 | 1.30 | 1.09 |

<!-- benchmarks:ratio-format-parse:end -->

#### System.Text.Json and EF Core

<!-- benchmarks:ratio-json-efcore:start -->

| Operation, type | NetEvolve.Ids | StronglyTypedId | Vogen | Vogen without validation |
|---|---:|---:|---:|---:|
| JSON read, `int` | 1.03 | 1.05 | 2.76 | 2.76 |
| JSON write, `int` | 1.06 | 0.99 | 2.12 | 2.11 |
| JSON read, `Guid` | 1.06 | 1.03 | 1.08 | 1.02 |
| JSON write, `Guid` | 1.01 | 1.00 | 1.25 | 1.01 |
| JSON read, `string` | 1.01 | 1.03 | 1.03 | 1.01 |
| JSON write, `string` | 1.01 | 0.97 | 0.98 | 0.98 |
| EF Core query, `int` | 1.00 | 1.01 | 1.00 | 1.00 |
| EF Core query, `Guid` | 1.02 | 1.03 | 1.02 | 1.03 |
| EF Core query, `string` | 0.99 | 1.01 | 0.99 | 1.01 |

<!-- benchmarks:ratio-json-efcore:end -->

† standard deviation above 10 % of the mean: the ratio of a marked cell is not a difference. A group whose raw baseline is noisy is left out of the ratio tables; its figures are in the raw tables below.

#### IDs with `NormalizeInput` and `Validate`

NetEvolve.Ids and Vogen with the same rules, written once in `CheckRules`: an `int` greater than 0, a `Guid` that is not empty, a `string` that is trimmed and has 1 to 64 characters. The raw value applies the same rules by hand. Every row takes a valid, already normalized input. The EF Core raw row does not check the value it reads.

<!-- benchmarks:ratio-hooks:start -->

| Operation, type | NetEvolve.Ids | Vogen |
|---|---:|---:|
| Create, `Guid` | 0.90 | 1.00 |
| Create, `string` | 1.39 | 1.52 |
| TryCreate, `Guid` | 0.96 | 1.06 |
| TryCreate, `string` | 0.83 | 0.79 |
| Parse, `int` | 1.05 | 1.05 |
| Parse, `Guid` | 1.51 | 1.52 |
| Parse, `string` | 1.41 | 1.05 |
| JSON read, `int` | 1.06 | 3.06 |
| JSON read, `Guid` | 1.01 | 1.02 |
| JSON read, `string` | 1.05 | 1.03 |
| EF Core query, `int` | 1.03 | 1.01 |
| EF Core query, `Guid` | 1.00 | 1.01 |
| EF Core query, `string` | 1.00 | 0.99 |

<!-- benchmarks:ratio-hooks:end -->

### Build cost

50 IDs (`int`, `System.Guid`, `string` in turn). "Generator run" is the first run on a fresh driver; "emit" parses the generated sources and compiles single-threaded. NetEvolve.Ids is set to TypeConverter and System.Text.Json only (`[assembly: IdAutoGeneration(false)]`), the defaults of the other two. The generators ran as incremental generators in the compiler API, not through an IDE or the other analyzers of each package.

<!-- benchmarks:build-cost:start -->

| | NetEvolve.Ids | StronglyTypedId | Vogen | No generator |
|---|---:|---:|---:|---:|
| Generator run, ms | 4.898 | 2.209 | 426.796 | |
| Generator run, MB allocated | 4.63 | 4.32 | 117.76 | |
| Emit, ms | 304.275 | 235.059 | 601.094 | 1.098 |
| Emit, MB allocated | 40.64 | 30.21 | 84.59 | 0.67 |
| Generated files | 53 | 53 | 51 | |
| Generated characters | 501,033 | 518,735 | 1,435,881 | |

<!-- benchmarks:build-cost:end -->

### Environment

On Mondays and Thursdays a workflow reruns the comparison benchmarks on a GitHub-hosted runner, which other jobs share, and rewrites the content between the `benchmarks` markers. The block below names the date, commit and machine of the tables: compare the ratios, not the absolute times.

<!-- benchmarks:environment:start -->

| | |
|---|---|
| Date | 2026-12-31 |
| Benchmark sources | commit `63093d6` |
| Command | `dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*Comparison*"`, the full default job, in-process |
| BenchmarkDotNet | 0.15.8, `InProcessEmitToolchain` |
| Runtime | .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT; SDK 11.0.101 |
| Machine | INTEL XEON PLATINUM 8573C, 1 CPU, 4 logical and 2 physical cores, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon) |
| Load average (1, 5, 15 minutes) | 0.46 0.11 0.04 at the start, 1.22 1.15 1.10 at the end |
| Packages | NetEvolve.Ids from commit `63093d6`, StronglyTypedId 1.0.0-beta08, StronglyTypedId.Templates 1.0.0-beta08, Vogen 8.0.7, Microsoft.EntityFrameworkCore.Sqlite 11.0.1 |
| Not measured | .NET 10 (one runtime is measured), the generators in an IDE or with the other analyzers of the packages |

<!-- benchmarks:environment:end -->

<details>
<summary>Raw tables with Mean and Allocated</summary>

Columns: `Ratio` to the raw value, `Mean` per operation, `Allocated` per operation. † marks a standard deviation above 10 % of the mean.

#### `ComparisonEqualityBenchmarks`: `Equals`, one operation is one comparison (`OperationsPerInvoke = 1024`)

<!-- benchmarks:raw-comparison-equality:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 0.6879 ns | 0 B |
| GuidIds | 1.00 | 0.6881 ns | 0 B |
| GuidStronglyTyped | 1.00 | 0.6901 ns | 0 B |
| GuidVogen | 1.69 | 1.1645 ns | 0 B |
| GuidVogenNoValidation | 1.00 | 0.6897 ns | 0 B |
| IntRaw | 1.00 | 0.5294 ns | 0 B |
| IntIds | 1.00 | 0.5281 ns | 0 B |
| IntStronglyTyped | 0.94 | 0.4962 ns | 0 B |
| IntVogen | 1.95 | 1.0335 ns | 0 B |
| IntVogenNoValidation | 1.30 | 0.6869 ns | 0 B |
| StringRaw | 1.00 | 4.0804 ns | 0 B |
| StringIds | 0.88 | 3.6003 ns | 0 B |
| StringStronglyTyped | 0.90 | 3.6787 ns | 0 B |
| StringVogen | 0.96 | 3.9243 ns | 0 B |
| StringVogenNoValidation | 0.88 | 3.5799 ns | 0 B |

<!-- benchmarks:raw-comparison-equality:end -->

#### `ComparisonHashCodeBenchmarks`: `GetHashCode`, one operation is one hash

<!-- benchmarks:raw-comparison-hash-code:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 0.5051 ns | 0 B |
| GuidIds | 0.99 | 0.5020 ns | 0 B |
| GuidStronglyTyped | 2.16 | 1.0888 ns | 0 B |
| GuidVogen | 2.17 | 1.0942 ns | 0 B |
| GuidVogenNoValidation | 2.07 | 1.0480 ns | 0 B |
| IntRaw | 1.00 | 0.3541 ns | 0 B |
| IntIds | 1.00 | 0.3532 ns | 0 B |
| IntStronglyTyped | 1.00 | 0.3535 ns | 0 B |
| IntVogen | 1.01 | 0.3593 ns | 0 B |
| IntVogenNoValidation | 1.02 | 0.3605 ns | 0 B |
| StringRaw | 1.00 | 20.6179 ns | 0 B |
| StringIds | 0.99 | 20.4681 ns | 0 B |
| StringStronglyTyped | 0.99 | 20.4612 ns | 0 B |
| StringVogen | 1.00 | 20.6466 ns | 0 B |
| StringVogenNoValidation | 0.99 | 20.4197 ns | 0 B |

<!-- benchmarks:raw-comparison-hash-code:end -->

#### `ComparisonDictionaryLookupBenchmarks`: lookup in a `Dictionary<T, int>` of 1024 keys, one operation is one lookup

<!-- benchmarks:raw-comparison-dictionary-lookup:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 3.451 ns | 0 B |
| GuidIds | 1.02 | 3.526 ns | 0 B |
| GuidStronglyTyped | 1.01 | 3.494 ns | 0 B |
| GuidVogen | 1.32 | 4.540 ns | 0 B |
| GuidVogenNoValidation | 1.00 | 3.451 ns | 0 B |
| IntRaw | 1.00 | 2.203 ns | 0 B |
| IntIds | 1.04 | 2.290 ns | 0 B |
| IntStronglyTyped | 1.04 | 2.292 ns | 0 B |
| IntVogen | 1.27 | 2.794 ns | 0 B |
| IntVogenNoValidation | 1.04 | 2.301 ns | 0 B |
| StringRaw | 1.00 | 24.658 ns | 0 B |
| StringIds | 1.58 | 38.910 ns | 0 B |
| StringStronglyTyped | 1.59 | 39.263 ns | 0 B |
| StringVogen | 1.64 | 40.498 ns | 0 B |
| StringVogenNoValidation | 1.60 | 39.528 ns | 0 B |

<!-- benchmarks:raw-comparison-dictionary-lookup:end -->

#### `ComparisonSpanFormatBenchmarks`: `TryFormat` into a `Span<char>` and a `Span<byte>` (UTF-8), one operation is one value

<!-- benchmarks:raw-comparison-span-format:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRawBytes | 1.00 | 2.238 ns | 0 B |
| GuidIdsBytes | 1.01 | 2.255 ns | 0 B |
| GuidStronglyTypedBytes | 1.16 | 2.603 ns | 0 B |
| GuidVogenBytes | 1.21 | 2.710 ns | 0 B |
| GuidVogenNoValidationBytes | 1.14 | 2.562 ns | 0 B |
| GuidRawChars | 1.00 | 2.758 ns | 0 B |
| GuidIdsChars | 1.05 | 2.902 ns | 0 B |
| GuidStronglyTypedChars | 1.08 | 2.991 ns | 0 B |
| GuidVogenChars | 1.18 | 3.260 ns | 0 B |
| GuidVogenNoValidationChars | 1.10 | 3.029 ns | 0 B |
| IntRawBytes | 1.00 | 8.317 ns | 0 B |
| IntIdsBytes | 1.01 | 8.417 ns | 0 B |
| IntStronglyTypedBytes | 0.98 | 8.148 ns | 0 B |
| IntVogenBytes | 0.96 | 7.997 ns | 0 B |
| IntVogenNoValidationBytes | 1.00 | 8.291 ns | 0 B |
| IntRawChars | 1.00 | 8.695 ns | 0 B |
| IntIdsChars | 0.98 | 8.558 ns | 0 B |
| IntStronglyTypedChars | 1.00 | 8.703 ns | 0 B |
| IntVogenChars | 0.99 | 8.569 ns | 0 B |
| IntVogenNoValidationChars | 0.99 | 8.631 ns | 0 B |

<!-- benchmarks:raw-comparison-span-format:end -->

#### `ComparisonParseBenchmarks`: `ISpanParsable<T>.Parse` of a `ReadOnlySpan<char>`, one operation is one value

<!-- benchmarks:raw-comparison-parse:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 35.77 ns | 0 B |
| GuidIds | 1.09 | 39.04 ns | 0 B |
| GuidStronglyTyped | 1.09 | 39.05 ns | 0 B |
| GuidVogen | 1.30 | 46.45 ns | 0 B |
| GuidVogenNoValidation | 1.09 | 39.10 ns | 0 B |
| IntRaw | 1.00 | 13.98 ns | 0 B |
| IntIds | 1.04 | 14.52 ns | 0 B |
| IntStronglyTyped | 0.99 | 13.81 ns | 0 B |
| IntVogen | 1.01 | 14.12 ns | 0 B |
| IntVogenNoValidation | 1.04 | 14.47 ns | 0 B |

<!-- benchmarks:raw-comparison-parse:end -->

#### `ComparisonJsonBenchmarks`: System.Text.Json, the `Write` rows serialize into a reused buffer, the other rows deserialize prepared bytes

<!-- benchmarks:raw-comparison-json:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 71.12 ns | 0 B |
| GuidIds | 1.06 | 75.26 ns | 0 B |
| GuidStronglyTyped | 1.03 | 72.95 ns | 0 B |
| GuidVogen | 1.08 | 77.10 ns | 0 B |
| GuidVogenNoValidation | 1.02 | 72.75 ns | 0 B |
| GuidRawWrite | 1.00 | 21.77 ns | 0 B |
| GuidIdsWrite | 1.01 | 22.08 ns | 0 B |
| GuidStronglyTypedWrite | 1.00 | 21.86 ns | 0 B |
| GuidVogenWrite | 1.25 | 27.25 ns | 0 B |
| GuidVogenNoValidationWrite | 1.01 | 21.99 ns | 0 B |
| IntRaw | 1.00 | 65.77 ns | 0 B |
| IntIds | 1.03 | 67.69 ns | 0 B |
| IntStronglyTyped | 1.05 | 69.19 ns | 0 B |
| IntVogen | 2.76 | 181.50 ns | 0 B |
| IntVogenNoValidation | 2.76 | 181.38 ns | 0 B |
| IntRawWrite | 1.00 | 27.92 ns | 0 B |
| IntIdsWrite | 1.06 | 29.56 ns | 0 B |
| IntStronglyTypedWrite | 0.99 | 27.53 ns | 0 B |
| IntVogenWrite | 2.12 | 59.16 ns | 0 B |
| IntVogenNoValidationWrite | 2.11 | 58.98 ns | 0 B |
| StringRaw | 1.00 | 71.04 ns | 80 B |
| StringIds | 1.01 | 71.63 ns | 80 B |
| StringStronglyTyped | 1.03 | 73.17 ns | 80 B |
| StringVogen | 1.03 | 73.40 ns | 80 B |
| StringVogenNoValidation | 1.01 | 71.63 ns | 80 B |
| StringRawWrite | 1.00 | 31.51 ns | 0 B |
| StringIdsWrite | 1.01 | 31.91 ns | 0 B |
| StringStronglyTypedWrite | 0.97 | 30.66 ns | 0 B |
| StringVogenWrite | 0.98 | 30.84 ns | 0 B |
| StringVogenNoValidationWrite | 0.98 | 30.82 ns | 0 B |

<!-- benchmarks:raw-comparison-json:end -->

#### `ComparisonEfCoreBenchmarks`: one query by key on in-memory SQLite, one operation is one query

<!-- benchmarks:raw-comparison-ef-core:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 16.82 μs | 8 KB |
| GuidIds | 1.02 | 17.22 μs | 8.03 KB |
| GuidStronglyTyped | 1.03 | 17.28 μs | 8.07 KB |
| GuidVogen | 1.02 | 17.20 μs | 8.05 KB |
| GuidVogenNoValidation | 1.03 | 17.27 μs | 8.09 KB |
| IntRaw | 1.00 | 16.51 μs | 7.58 KB |
| IntIds | 1.00 | 16.47 μs | 7.73 KB |
| IntStronglyTyped | 1.01 | 16.66 μs | 7.77 KB |
| IntVogen | 1.00 | 16.45 μs | 7.73 KB |
| IntVogenNoValidation | 1.00 | 16.58 μs | 7.79 KB |
| StringRaw | 1.00 | 17.28 μs | 7.88 KB |
| StringIds | 0.99 | 17.11 μs | 7.86 KB |
| StringStronglyTyped | 1.01 | 17.43 μs | 7.92 KB |
| StringVogen | 0.99 | 17.14 μs | 7.9 KB |
| StringVogenNoValidation | 1.01 | 17.52 μs | 7.94 KB |

<!-- benchmarks:raw-comparison-ef-core:end -->

#### `ComparisonHookBenchmarks`: IDs with `NormalizeInput` and `Validate`, one operation is one value

<!-- benchmarks:raw-comparison-hook:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRawCreate | 1.00 | 6.9830 ns | 0 B |
| GuidIdsCreate | 0.90 | 6.3111 ns | 0 B |
| GuidVogenCreate | 1.00 | 7.0012 ns | 0 B |
| GuidRawJson | 1.00 | 80.7791 ns | 0 B |
| GuidIdsJson | 1.01 | 81.5273 ns | 0 B |
| GuidVogenJson | 1.02 | 82.2347 ns | 0 B |
| GuidRawParse | 1.00 | 25.5862 ns | 0 B |
| GuidIdsParse | 1.51 | 38.6431 ns | 0 B |
| GuidVogenParse | 1.52 | 38.9673 ns | 0 B |
| GuidRawTryCreate | 1.00 | 6.6203 ns | 0 B |
| GuidIdsTryCreate | 0.96 | 6.3545 ns | 0 B |
| GuidVogenTryCreate | 1.06 | 7.0034 ns | 0 B |
| IntRawCreate † | ? | 0.0012 ns | 0 B |
| IntIdsCreate † | ? | 0.0029 ns | 0 B |
| IntVogenCreate † | ? | 0.0034 ns | 0 B |
| IntRawJson | 1.00 | 51.7016 ns | 0 B |
| IntIdsJson | 1.06 | 54.8572 ns | 0 B |
| IntVogenJson | 3.06 | 158.4074 ns | 0 B |
| IntRawParse | 1.00 | 7.7777 ns | 0 B |
| IntIdsParse | 1.05 | 8.1668 ns | 0 B |
| IntVogenParse | 1.05 | 8.1469 ns | 0 B |
| IntRawTryCreate † | ? | 0.0001 ns | 0 B |
| IntIdsTryCreate † | ? | 0.0036 ns | 0 B |
| IntVogenTryCreate † | ? | 0.0040 ns | 0 B |
| StringRawCreate | 1.00 | 1.0621 ns | 0 B |
| StringIdsCreate | 1.39 | 1.4757 ns | 0 B |
| StringVogenCreate | 1.52 | 1.6183 ns | 0 B |
| StringRawJson | 1.00 | 70.5189 ns | 80 B |
| StringIdsJson | 1.05 | 74.2965 ns | 80 B |
| StringVogenJson | 1.03 | 72.6991 ns | 80 B |
| StringRawParse | 1.00 | 1.3685 ns | 0 B |
| StringIdsParse | 1.41 | 1.9237 ns | 0 B |
| StringVogenParse | 1.05 | 1.4340 ns | 0 B |
| StringRawTryCreate | 1.00 | 1.2939 ns | 0 B |
| StringIdsTryCreate | 0.83 | 1.0741 ns | 0 B |
| StringVogenTryCreate | 0.79 | 1.0184 ns | 0 B |

<!-- benchmarks:raw-comparison-hook:end -->

#### `ComparisonHookEfCoreBenchmarks`: one query by key on in-memory SQLite, one operation is one query

<!-- benchmarks:raw-comparison-hook-ef-core:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 17.30 μs | 8 KB |
| GuidIds | 1.00 | 17.30 μs | 8.03 KB |
| GuidVogen | 1.01 | 17.45 μs | 8.05 KB |
| IntRaw | 1.00 | 16.28 μs | 7.58 KB |
| IntIds | 1.03 | 16.77 μs | 7.73 KB |
| IntVogen | 1.01 | 16.45 μs | 7.73 KB |
| StringRaw | 1.00 | 17.26 μs | 7.88 KB |
| StringIds | 1.00 | 17.18 μs | 7.86 KB |
| StringVogen | 0.99 | 17.13 μs | 7.9 KB |

<!-- benchmarks:raw-comparison-hook-ef-core:end -->

#### `ComparisonBuildCostBenchmarks`: 50 IDs, one operation is one generator run or one emit of the compilation

<!-- benchmarks:raw-comparison-build-cost:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| EmitNone | 1.00 | 1.098 ms | 681.05 KB |
| EmitIds | 277.25 | 304.275 ms | 41620.16 KB |
| EmitStronglyTyped | 214.18 | 235.059 ms | 30930.69 KB |
| EmitVogen | 547.71 | 601.094 ms | 86617.39 KB |
| GeneratorRunIds | 1.00 | 4.898 ms | 4739.55 KB |
| GeneratorRunStronglyTyped | 0.45 | 2.209 ms | 4421.41 KB |
| GeneratorRunVogen | 87.13 | 426.796 ms | 120583.46 KB |

<!-- benchmarks:raw-comparison-build-cost:end -->

</details>

## Sources

- NetEvolve.Ids: [README](../README.md), [package README](../src/NetEvolve.Ids/README.md), [rules](rules/usage) and the code in this repository.
- StronglyTypedId: [README at tag `v1.0.0-beta08`](https://github.com/andrewlock/StronglyTypedId/blob/v1.0.0-beta08/README.md), [templates](https://github.com/andrewlock/StronglyTypedId/tree/v1.0.0-beta08/src/StronglyTypedIds.Templates), [diagnostics](https://github.com/andrewlock/StronglyTypedId/tree/v1.0.0-beta08/src/StronglyTypedIds/Diagnostics) and the [NuGet package](https://www.nuget.org/packages/StronglyTypedId/1.0.0-beta08).
- Vogen: [documentation at tag `8.0.7`](https://github.com/SteveDunn/Vogen/tree/8.0.7/docs/site/Writerside/topics), in particular [FAQ](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/FAQ.md), [Configuration](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Configuration.md), [Overriding methods](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/tutorials/Overriding-methods.md), [`CastOperator`](https://github.com/SteveDunn/Vogen/blob/8.0.7/src/Vogen.SharedTypes/CastOperator.cs), [Integration](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Integration.md), [Analyzer rules](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Analyzer-Rules.md), [Swagger](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/how-to/Use-in-Swagger.md), [logging](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/tutorials/Working-with-logging-frameworks.md), [conversion mechanisms](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/how-to/conversion-mechanisms.md), the generator source at that tag and the [NuGet package](https://www.nuget.org/packages/Vogen/8.0.7).
