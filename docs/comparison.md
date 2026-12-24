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
| Equals, `int` | 0.97 | 1.07 | 1.74 | 1.13 |
| Equals, `Guid` | 0.99 | 1.07 | 1.60 | 0.99 |
| Equals, `string` | 0.86 | 0.90 | 0.91 | 0.88 |
| GetHashCode, `int` | 1.00 | 1.00 | 0.91 | 1.00 |
| GetHashCode, `Guid` | 1.00 | 2.15 | 2.35 | 2.20 |
| GetHashCode, `string` | 1.00 | 1.00 | 1.00 | 1.00 |
| Dictionary lookup, `int` | 1.00 | 1.00 | 1.19 | 1.00 |
| Dictionary lookup, `Guid` | 0.98 | 0.95 | 1.26 | 0.99 |
| Dictionary lookup, `string` | 1.59 | 1.58 | 1.62 | 1.60 |

<!-- benchmarks:ratio-equality:end -->

#### Format and parse

<!-- benchmarks:ratio-format-parse:start -->

| Operation, type | NetEvolve.Ids | StronglyTypedId | Vogen | Vogen without validation |
|---|---:|---:|---:|---:|
| TryFormat to UTF-8, `int` | 1.00 | 1.00 | 1.01 | 1.01 |
| TryFormat to UTF-8, `Guid` | 1.02 | 1.25 | 1.44 | 1.25 |
| TryFormat to chars, `int` | 1.16 | 1.00 | 1.00 | 0.99 |
| TryFormat to chars, `Guid` | 1.00 | 1.23 | 1.19 | 1.20 |
| Parse, `int` | 0.98 | 1.00 | 1.00 | 1.00 |
| Parse, `Guid` | 1.00 | 1.00 | 1.06 | 1.00 |

<!-- benchmarks:ratio-format-parse:end -->

#### System.Text.Json and EF Core

<!-- benchmarks:ratio-json-efcore:start -->

| Operation, type | NetEvolve.Ids | StronglyTypedId | Vogen | Vogen without validation |
|---|---:|---:|---:|---:|
| JSON read, `int` | 1.06 | 1.04 | 2.71 | 2.72 |
| JSON write, `int` | 1.00 | 0.89 | 2.11 | 2.08 |
| JSON read, `Guid` | 1.08 | 1.03 | 1.05 | 1.08 |
| JSON write, `Guid` | 1.03 | 1.04 | 1.04 | 1.01 |
| JSON read, `string` | 1.07 | 1.01 | 1.02 | 1.00 |
| JSON write, `string` | 0.98 | 0.97 | 1.08 | 0.98 |
| EF Core query, `int` | 1.02 | 1.02 | 0.99 | 1.01 |
| EF Core query, `Guid` | 1.05 | 1.06 | 1.06 | 1.06 |
| EF Core query, `string` | 0.99 | 0.99 | 1.03 | 0.98 |

<!-- benchmarks:ratio-json-efcore:end -->

† standard deviation above 10 % of the mean: the ratio of a marked cell is not a difference. A group whose raw baseline is noisy is left out of the ratio tables; its figures are in the raw tables below.

#### IDs with `NormalizeInput` and `Validate`

NetEvolve.Ids and Vogen with the same rules, written once in `CheckRules`: an `int` greater than 0, a `Guid` that is not empty, a `string` that is trimmed and has 1 to 64 characters. The raw value applies the same rules by hand. Every row takes a valid, already normalized input. The EF Core raw row does not check the value it reads.

<!-- benchmarks:ratio-hooks:start -->

| Operation, type | NetEvolve.Ids | Vogen |
|---|---:|---:|
| Create, `Guid` | 0.96 | 1.07 |
| Create, `string` | 1.41 | 1.41 |
| TryCreate, `Guid` | 0.96 | 1.09 |
| TryCreate, `string` | 1.00 | 1.05 |
| Parse, `int` | 1.00 | 1.00 |
| Parse, `Guid` | 1.94 | 1.96 |
| Parse, `string` | 1.61 | 1.56 |
| JSON read, `int` | 1.07 | 2.87 |
| JSON read, `Guid` | 0.97 | 1.00 |
| JSON read, `string` | 1.05 | 1.05 |
| EF Core query, `int` | 1.02 | 1.03 |
| EF Core query, `Guid` | 1.06 | 1.09 |
| EF Core query, `string` | 0.99 | 0.97 |

<!-- benchmarks:ratio-hooks:end -->

### Build cost

50 IDs (`int`, `System.Guid`, `string` in turn). "Generator run" is the first run on a fresh driver; "emit" parses the generated sources and compiles single-threaded. NetEvolve.Ids is set to TypeConverter and System.Text.Json only (`[assembly: IdAutoGeneration(false)]`), the defaults of the other two. The generators ran as incremental generators in the compiler API, not through an IDE or the other analyzers of each package.

<!-- benchmarks:build-cost:start -->

| | NetEvolve.Ids | StronglyTypedId | Vogen | No generator |
|---|---:|---:|---:|---:|
| Generator run, ms | 5.707 | 2.600 | 508.288 | |
| Generator run, MB allocated | 5.55 | 4.32 | 117.62 | |
| Emit, ms | 413.673 | 274.286 | 778.379 | 1.121 |
| Emit, MB allocated | 39.97 | 29.99 | 84.86 | 0.66 |
| Generated files | 53 | 53 | 51 | |
| Generated characters | 496,033 | 518,735 | 1,435,881 | |

<!-- benchmarks:build-cost:end -->

### Environment

On Mondays and Thursdays a workflow reruns the comparison benchmarks on a GitHub-hosted runner, which other jobs share, and rewrites the content between the `benchmarks` markers. The block below names the date, commit and machine of the tables: compare the ratios, not the absolute times.

<!-- benchmarks:environment:start -->

| | |
|---|---|
| Date | 2026-12-24 |
| Benchmark sources | commit `dafb865` |
| Command | `dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*Comparison*"`, the full default job, in-process |
| BenchmarkDotNet | 0.15.8, `InProcessEmitToolchain` |
| Runtime | .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT; SDK 11.0.101 |
| Machine | AMD EPYC 7763, 1 CPU, 4 logical and 2 physical cores, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon) |
| Load average (1, 5, 15 minutes) | 0.66 0.39 0.17 at the start, 1.08 1.13 1.12 at the end |
| Packages | NetEvolve.Ids from commit `dafb865`, StronglyTypedId 1.0.0-beta08, StronglyTypedId.Templates 1.0.0-beta08, Vogen 8.0.7, Microsoft.EntityFrameworkCore.Sqlite 11.0.1 |
| Not measured | .NET 10 (one runtime is measured), the generators in an IDE or with the other analyzers of the packages |

<!-- benchmarks:environment:end -->

<details>
<summary>Raw tables with Mean and Allocated</summary>

Columns: `Ratio` to the raw value, `Mean` per operation, `Allocated` per operation. † marks a standard deviation above 10 % of the mean.

#### `ComparisonEqualityBenchmarks`: `Equals`, one operation is one comparison (`OperationsPerInvoke = 1024`)

<!-- benchmarks:raw-comparison-equality:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 0.8184 ns | 0 B |
| GuidIds | 0.99 | 0.8119 ns | 0 B |
| GuidStronglyTyped | 1.07 | 0.8731 ns | 0 B |
| GuidVogen | 1.60 | 1.3072 ns | 0 B |
| GuidVogenNoValidation | 0.99 | 0.8096 ns | 0 B |
| IntRaw | 1.00 | 0.6605 ns | 0 B |
| IntIds | 0.97 | 0.6403 ns | 0 B |
| IntStronglyTyped | 1.07 | 0.7063 ns | 0 B |
| IntVogen | 1.74 | 1.1479 ns | 0 B |
| IntVogenNoValidation | 1.13 | 0.7438 ns | 0 B |
| StringRaw | 1.00 | 4.1730 ns | 0 B |
| StringIds | 0.86 | 3.5994 ns | 0 B |
| StringStronglyTyped | 0.90 | 3.7756 ns | 0 B |
| StringVogen | 0.91 | 3.7992 ns | 0 B |
| StringVogenNoValidation | 0.88 | 3.6730 ns | 0 B |

<!-- benchmarks:raw-comparison-equality:end -->

#### `ComparisonHashCodeBenchmarks`: `GetHashCode`, one operation is one hash

<!-- benchmarks:raw-comparison-hash-code:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 0.7083 ns | 0 B |
| GuidIds | 1.00 | 0.7082 ns | 0 B |
| GuidStronglyTyped | 2.15 | 1.5239 ns | 0 B |
| GuidVogen | 2.35 | 1.6644 ns | 0 B |
| GuidVogenNoValidation | 2.20 | 1.5581 ns | 0 B |
| IntRaw | 1.00 | 0.3574 ns | 0 B |
| IntIds | 1.00 | 0.3584 ns | 0 B |
| IntStronglyTyped | 1.00 | 0.3574 ns | 0 B |
| IntVogen | 0.91 | 0.3237 ns | 0 B |
| IntVogenNoValidation | 1.00 | 0.3587 ns | 0 B |
| StringRaw | 1.00 | 20.3093 ns | 0 B |
| StringIds | 1.00 | 20.2804 ns | 0 B |
| StringStronglyTyped | 1.00 | 20.2904 ns | 0 B |
| StringVogen | 1.00 | 20.3540 ns | 0 B |
| StringVogenNoValidation | 1.00 | 20.3023 ns | 0 B |

<!-- benchmarks:raw-comparison-hash-code:end -->

#### `ComparisonDictionaryLookupBenchmarks`: lookup in a `Dictionary<T, int>` of 1024 keys, one operation is one lookup

<!-- benchmarks:raw-comparison-dictionary-lookup:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 5.287 ns | 0 B |
| GuidIds | 0.98 | 5.194 ns | 0 B |
| GuidStronglyTyped | 0.95 | 5.041 ns | 0 B |
| GuidVogen | 1.26 | 6.643 ns | 0 B |
| GuidVogenNoValidation | 0.99 | 5.241 ns | 0 B |
| IntRaw | 1.00 | 2.606 ns | 0 B |
| IntIds | 1.00 | 2.604 ns | 0 B |
| IntStronglyTyped | 1.00 | 2.595 ns | 0 B |
| IntVogen | 1.19 | 3.099 ns | 0 B |
| IntVogenNoValidation | 1.00 | 2.594 ns | 0 B |
| StringRaw | 1.00 | 24.014 ns | 0 B |
| StringIds | 1.59 | 38.175 ns | 0 B |
| StringStronglyTyped | 1.58 | 37.938 ns | 0 B |
| StringVogen | 1.62 | 39.011 ns | 0 B |
| StringVogenNoValidation | 1.60 | 38.306 ns | 0 B |

<!-- benchmarks:raw-comparison-dictionary-lookup:end -->

#### `ComparisonSpanFormatBenchmarks`: `TryFormat` into a `Span<char>` and a `Span<byte>` (UTF-8), one operation is one value

<!-- benchmarks:raw-comparison-span-format:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRawBytes | 1.00 | 2.223 ns | 0 B |
| GuidIdsBytes | 1.02 | 2.259 ns | 0 B |
| GuidStronglyTypedBytes | 1.25 | 2.780 ns | 0 B |
| GuidVogenBytes | 1.44 | 3.209 ns | 0 B |
| GuidVogenNoValidationBytes | 1.25 | 2.772 ns | 0 B |
| GuidRawChars | 1.00 | 2.865 ns | 0 B |
| GuidIdsChars | 1.00 | 2.856 ns | 0 B |
| GuidStronglyTypedChars | 1.23 | 3.528 ns | 0 B |
| GuidVogenChars | 1.19 | 3.424 ns | 0 B |
| GuidVogenNoValidationChars | 1.20 | 3.449 ns | 0 B |
| IntRawBytes | 1.00 | 9.639 ns | 0 B |
| IntIdsBytes | 1.00 | 9.647 ns | 0 B |
| IntStronglyTypedBytes | 1.00 | 9.623 ns | 0 B |
| IntVogenBytes | 1.01 | 9.745 ns | 0 B |
| IntVogenNoValidationBytes | 1.01 | 9.729 ns | 0 B |
| IntRawChars | 1.00 | 10.270 ns | 0 B |
| IntIdsChars | 1.16 | 11.925 ns | 0 B |
| IntStronglyTypedChars | 1.00 | 10.263 ns | 0 B |
| IntVogenChars | 1.00 | 10.287 ns | 0 B |
| IntVogenNoValidationChars | 0.99 | 10.129 ns | 0 B |

<!-- benchmarks:raw-comparison-span-format:end -->

#### `ComparisonParseBenchmarks`: `ISpanParsable<T>.Parse` of a `ReadOnlySpan<char>`, one operation is one value

<!-- benchmarks:raw-comparison-parse:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 20.23 ns | 0 B |
| GuidIds | 1.00 | 20.30 ns | 0 B |
| GuidStronglyTyped | 1.00 | 20.26 ns | 0 B |
| GuidVogen | 1.06 | 21.45 ns | 0 B |
| GuidVogenNoValidation | 1.00 | 20.21 ns | 0 B |
| IntRaw | 1.00 | 14.31 ns | 0 B |
| IntIds | 0.98 | 14.01 ns | 0 B |
| IntStronglyTyped | 1.00 | 14.33 ns | 0 B |
| IntVogen | 1.00 | 14.31 ns | 0 B |
| IntVogenNoValidation | 1.00 | 14.33 ns | 0 B |

<!-- benchmarks:raw-comparison-parse:end -->

#### `ComparisonJsonBenchmarks`: System.Text.Json, the `Write` rows serialize into a reused buffer, the other rows deserialize prepared bytes

<!-- benchmarks:raw-comparison-json:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 81.14 ns | 0 B |
| GuidIds | 1.08 | 87.26 ns | 0 B |
| GuidStronglyTyped | 1.03 | 83.27 ns | 0 B |
| GuidVogen | 1.05 | 85.60 ns | 0 B |
| GuidVogenNoValidation | 1.08 | 87.54 ns | 0 B |
| GuidRawWrite | 1.00 | 30.12 ns | 0 B |
| GuidIdsWrite | 1.03 | 31.02 ns | 0 B |
| GuidStronglyTypedWrite | 1.04 | 31.36 ns | 0 B |
| GuidVogenWrite | 1.04 | 31.39 ns | 0 B |
| GuidVogenNoValidationWrite | 1.01 | 30.50 ns | 0 B |
| IntRaw | 1.00 | 76.08 ns | 0 B |
| IntIds | 1.06 | 80.65 ns | 0 B |
| IntStronglyTyped | 1.04 | 78.82 ns | 0 B |
| IntVogen | 2.71 | 206.29 ns | 0 B |
| IntVogenNoValidation | 2.72 | 207.10 ns | 0 B |
| IntRawWrite | 1.00 | 41.43 ns | 0 B |
| IntIdsWrite | 1.00 | 41.52 ns | 0 B |
| IntStronglyTypedWrite | 0.89 | 36.79 ns | 0 B |
| IntVogenWrite | 2.11 | 87.36 ns | 0 B |
| IntVogenNoValidationWrite | 2.08 | 86.34 ns | 0 B |
| StringRaw | 1.00 | 72.23 ns | 80 B |
| StringIds | 1.07 | 77.03 ns | 80 B |
| StringStronglyTyped | 1.01 | 72.70 ns | 80 B |
| StringVogen | 1.02 | 73.74 ns | 80 B |
| StringVogenNoValidation | 1.00 | 72.14 ns | 80 B |
| StringRawWrite | 1.00 | 41.96 ns | 0 B |
| StringIdsWrite | 0.98 | 41.21 ns | 0 B |
| StringStronglyTypedWrite | 0.97 | 40.59 ns | 0 B |
| StringVogenWrite | 1.08 | 45.26 ns | 0 B |
| StringVogenNoValidationWrite | 0.98 | 41.24 ns | 0 B |

<!-- benchmarks:raw-comparison-json:end -->

#### `ComparisonEfCoreBenchmarks`: one query by key on in-memory SQLite, one operation is one query

<!-- benchmarks:raw-comparison-ef-core:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 34.02 μs | 8 KB |
| GuidIds | 1.05 | 35.79 μs | 8.03 KB |
| GuidStronglyTyped | 1.06 | 36.19 μs | 8.07 KB |
| GuidVogen | 1.06 | 36.13 μs | 8.05 KB |
| GuidVogenNoValidation | 1.06 | 36.05 μs | 8.09 KB |
| IntRaw | 1.00 | 32.69 μs | 7.58 KB |
| IntIds | 1.02 | 33.38 μs | 7.73 KB |
| IntStronglyTyped | 1.02 | 33.41 μs | 7.77 KB |
| IntVogen | 0.99 | 32.43 μs | 7.73 KB |
| IntVogenNoValidation | 1.01 | 32.85 μs | 7.79 KB |
| StringRaw | 1.00 | 36.27 μs | 7.88 KB |
| StringIds | 0.99 | 35.88 μs | 7.86 KB |
| StringStronglyTyped | 0.99 | 35.95 μs | 7.92 KB |
| StringVogen | 1.03 | 37.47 μs | 8.01 KB |
| StringVogenNoValidation | 0.98 | 35.58 μs | 7.94 KB |

<!-- benchmarks:raw-comparison-ef-core:end -->

#### `ComparisonHookBenchmarks`: IDs with `NormalizeInput` and `Validate`, one operation is one value

<!-- benchmarks:raw-comparison-hook:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRawCreate | 1.00 | 8.7043 ns | 0 B |
| GuidIdsCreate | 0.96 | 8.3396 ns | 0 B |
| GuidVogenCreate | 1.07 | 9.3148 ns | 0 B |
| GuidRawJson | 1.00 | 94.7030 ns | 0 B |
| GuidIdsJson | 0.97 | 91.4273 ns | 0 B |
| GuidVogenJson | 1.00 | 94.3632 ns | 0 B |
| GuidRawParse | 1.00 | 27.4280 ns | 0 B |
| GuidIdsParse | 1.94 | 53.1783 ns | 0 B |
| GuidVogenParse | 1.96 | 53.7968 ns | 0 B |
| GuidRawTryCreate | 1.00 | 8.6772 ns | 0 B |
| GuidIdsTryCreate | 0.96 | 8.3599 ns | 0 B |
| GuidVogenTryCreate | 1.09 | 9.4501 ns | 0 B |
| IntRawCreate † | ? | 0.0042 ns | 0 B |
| IntIdsCreate † | ? | 0.0203 ns | 0 B |
| IntVogenCreate | ? | 0.2352 ns | 0 B |
| IntRawJson | 1.00 | 65.0084 ns | 0 B |
| IntIdsJson | 1.07 | 69.3151 ns | 0 B |
| IntVogenJson | 2.87 | 186.6883 ns | 0 B |
| IntRawParse | 1.00 | 8.6842 ns | 0 B |
| IntIdsParse | 1.00 | 8.6417 ns | 0 B |
| IntVogenParse | 1.00 | 8.6925 ns | 0 B |
| IntRawTryCreate † | ? | 0.0024 ns | 0 B |
| IntIdsTryCreate † | ? | 0.0034 ns | 0 B |
| IntVogenTryCreate | ? | 0.1957 ns | 0 B |
| StringRawCreate | 1.00 | 1.3868 ns | 0 B |
| StringIdsCreate | 1.41 | 1.9582 ns | 0 B |
| StringVogenCreate | 1.41 | 1.9554 ns | 0 B |
| StringRawJson | 1.00 | 72.6054 ns | 80 B |
| StringIdsJson | 1.05 | 76.1210 ns | 80 B |
| StringVogenJson | 1.05 | 76.5398 ns | 80 B |
| StringRawParse | 1.00 | 1.1867 ns | 0 B |
| StringIdsParse | 1.61 | 1.9151 ns | 0 B |
| StringVogenParse | 1.56 | 1.8523 ns | 0 B |
| StringRawTryCreate | 1.00 | 1.8735 ns | 0 B |
| StringIdsTryCreate | 1.00 | 1.8749 ns | 0 B |
| StringVogenTryCreate | 1.05 | 1.9583 ns | 0 B |

<!-- benchmarks:raw-comparison-hook:end -->

#### `ComparisonHookEfCoreBenchmarks`: one query by key on in-memory SQLite, one operation is one query

<!-- benchmarks:raw-comparison-hook-ef-core:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 34.13 μs | 8 KB |
| GuidIds | 1.06 | 36.28 μs | 8.03 KB |
| GuidVogen | 1.09 | 37.15 μs | 8.05 KB |
| IntRaw | 1.00 | 32.57 μs | 7.58 KB |
| IntIds | 1.02 | 33.27 μs | 7.73 KB |
| IntVogen | 1.03 | 33.66 μs | 7.73 KB |
| StringRaw | 1.00 | 37.22 μs | 7.88 KB |
| StringIds | 0.99 | 36.76 μs | 7.86 KB |
| StringVogen | 0.97 | 36.16 μs | 7.9 KB |

<!-- benchmarks:raw-comparison-hook-ef-core:end -->

#### `ComparisonBuildCostBenchmarks`: 50 IDs, one operation is one generator run or one emit of the compilation

<!-- benchmarks:raw-comparison-build-cost:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| EmitNone | 1.00 | 1.121 ms | 680.88 KB |
| EmitIds | 369.19 | 413.673 ms | 40931.75 KB |
| EmitStronglyTyped | 244.79 | 274.286 ms | 30710.71 KB |
| EmitVogen | 694.68 | 778.379 ms | 86899.24 KB |
| GeneratorRunIds | 1.00 | 5.707 ms | 5680.1 KB |
| GeneratorRunStronglyTyped | 0.46 | 2.600 ms | 4420.95 KB |
| GeneratorRunVogen | 89.08 | 508.288 ms | 120440.4 KB |

<!-- benchmarks:raw-comparison-build-cost:end -->

</details>

## Sources

- NetEvolve.Ids: [README](../README.md), [package README](../src/NetEvolve.Ids/README.md), [rules](rules/usage) and the code in this repository.
- StronglyTypedId: [README at tag `v1.0.0-beta08`](https://github.com/andrewlock/StronglyTypedId/blob/v1.0.0-beta08/README.md), [templates](https://github.com/andrewlock/StronglyTypedId/tree/v1.0.0-beta08/src/StronglyTypedIds.Templates), [diagnostics](https://github.com/andrewlock/StronglyTypedId/tree/v1.0.0-beta08/src/StronglyTypedIds/Diagnostics) and the [NuGet package](https://www.nuget.org/packages/StronglyTypedId/1.0.0-beta08).
- Vogen: [documentation at tag `8.0.7`](https://github.com/SteveDunn/Vogen/tree/8.0.7/docs/site/Writerside/topics), in particular [FAQ](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/FAQ.md), [Configuration](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Configuration.md), [Overriding methods](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/tutorials/Overriding-methods.md), [`CastOperator`](https://github.com/SteveDunn/Vogen/blob/8.0.7/src/Vogen.SharedTypes/CastOperator.cs), [Integration](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Integration.md), [Analyzer rules](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Analyzer-Rules.md), [Swagger](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/how-to/Use-in-Swagger.md), [logging](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/tutorials/Working-with-logging-frameworks.md), [conversion mechanisms](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/how-to/conversion-mechanisms.md), the generator source at that tag and the [NuGet package](https://www.nuget.org/packages/Vogen/8.0.7).
