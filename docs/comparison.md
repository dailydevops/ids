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
| Equals, `int` | 1.01 | 1.00 | 2.09 | 1.05 |
| Equals, `Guid` | 1.00 | 1.04 | 1.93 | 1.00 |
| Equals, `string` | 0.95 | 0.95 | 1.04 | 0.95 |
| GetHashCode, `int` | 1.00 | 1.00 | 1.02 | 1.01 |
| GetHashCode, `Guid` | 1.00 | 1.98 | 2.07 | 1.98 |
| GetHashCode, `string` | 1.00 | 0.99 | 1.01 | 1.00 |
| Dictionary lookup, `int` | 1.05 | 1.08 | 1.23 | 1.08 |
| Dictionary lookup, `Guid` | 1.02 | 0.98 | 1.31 | 1.02 |
| Dictionary lookup, `string` | 1.65 | 1.67 | 1.73 | 1.70 |

<!-- benchmarks:ratio-equality:end -->

#### Format and parse

<!-- benchmarks:ratio-format-parse:start -->

| Operation, type | NetEvolve.Ids | StronglyTypedId | Vogen | Vogen without validation |
|---|---:|---:|---:|---:|
| TryFormat to UTF-8, `int` | 0.96 | 1.00 | 1.01 | 0.97 |
| TryFormat to UTF-8, `Guid` | 1.00 | 1.08 | 1.16 | 1.09 |
| TryFormat to chars, `int` | 0.98 | 0.99 | 1.02 | 0.97 |
| TryFormat to chars, `Guid` | 1.00 | 1.08 | 1.13 | 1.10 |
| Parse, `int` | 1.01 | 1.00 | 1.01 | 1.01 |
| Parse, `Guid` | 1.29 | 1.29 | 1.55 | 1.29 |

<!-- benchmarks:ratio-format-parse:end -->

#### System.Text.Json and EF Core

<!-- benchmarks:ratio-json-efcore:start -->

| Operation, type | NetEvolve.Ids | StronglyTypedId | Vogen | Vogen without validation |
|---|---:|---:|---:|---:|
| JSON read, `int` | 1.05 | 1.02 | 2.74 | 2.70 |
| JSON write, `int` | 1.03 | 0.98 | 1.87 | 1.85 |
| JSON read, `Guid` | 1.06 | 1.03 | 1.09 | 1.02 |
| JSON write, `Guid` | 1.02 | 1.00 | 1.21 | 1.00 |
| JSON read, `string` | 1.01 | 1.00 | 1.00 | 0.96 |
| JSON write, `string` | 1.01 | 0.98 | 0.97 | 0.98 |
| EF Core query, `int` | 1.00 | 1.01 | 1.00 | 1.02 |
| EF Core query, `Guid` | 1.02 | 1.02 | 1.04 | 1.06 |
| EF Core query, `string` | 1.00 | 1.01 | 1.01 | 1.01 |

<!-- benchmarks:ratio-json-efcore:end -->

† standard deviation above 10 % of the mean: the ratio of a marked cell is not a difference. A group whose raw baseline is noisy is left out of the ratio tables; its figures are in the raw tables below.

#### IDs with `NormalizeInput` and `Validate`

NetEvolve.Ids and Vogen with the same rules, written once in `CheckRules`: an `int` greater than 0, a `Guid` that is not empty, a `string` that is trimmed and has 1 to 64 characters. The raw value applies the same rules by hand. Every row takes a valid, already normalized input. The EF Core raw row does not check the value it reads.

<!-- benchmarks:ratio-hooks:start -->

| Operation, type | NetEvolve.Ids | Vogen |
|---|---:|---:|
| Create, `Guid` | 0.92 | 1.01 |
| Create, `string` | 1.17 | 1.42 |
| TryCreate, `Guid` | 0.96 | 1.05 |
| TryCreate, `string` | 0.91 | 0.74 |
| Parse, `int` | 0.98 | 0.98 |
| Parse, `Guid` | 1.52 | 1.51 |
| Parse, `string` | 0.56 | 0.57 |
| JSON read, `int` | 1.06 | 3.03 |
| JSON read, `Guid` | 1.01 | 1.01 |
| JSON read, `string` | 1.03 | 1.03 |
| EF Core query, `int` | 1.03 | 1.00 |
| EF Core query, `Guid` | 1.02 | 1.03 |
| EF Core query, `string` | 0.98 | 0.98 |

<!-- benchmarks:ratio-hooks:end -->

### Build cost

50 IDs (`int`, `System.Guid`, `string` in turn). "Generator run" is the first run on a fresh driver; "emit" parses the generated sources and compiles single-threaded. NetEvolve.Ids is set to TypeConverter and System.Text.Json only (`[assembly: IdAutoGeneration(false)]`), the defaults of the other two. The generators ran as incremental generators in the compiler API, not through an IDE or the other analyzers of each package.

<!-- benchmarks:build-cost:start -->

| | NetEvolve.Ids | StronglyTypedId | Vogen | No generator |
|---|---:|---:|---:|---:|
| Generator run, ms | 3.709 | 1.612 | 312.677 | |
| Generator run, MB allocated | 4.75 | 4.32 | 117.66 | |
| Emit, ms | 220.183 | 172.421 | 432.907 | 0.811 |
| Emit, MB allocated | 39.82 | 29.99 | 84.32 | 0.66 |
| Generated files | 53 | 53 | 51 | |
| Generated characters | 496,033 | 518,735 | 1,435,881 | |

<!-- benchmarks:build-cost:end -->

### Environment

On Mondays and Thursdays a workflow reruns the comparison benchmarks on a GitHub-hosted runner, which other jobs share, and rewrites the content between the `benchmarks` markers. The block below names the date, commit and machine of the tables: compare the ratios, not the absolute times.

<!-- benchmarks:environment:start -->

| | |
|---|---|
| Date | 2026-12-28 |
| Benchmark sources | commit `b371f65` |
| Command | `dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*Comparison*"`, the full default job, in-process |
| BenchmarkDotNet | 0.15.8, `InProcessEmitToolchain` |
| Runtime | .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT; SDK 11.0.101 |
| Machine | Intel Xeon 6975P-C, 1 CPU, 4 logical and 2 physical cores, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon) |
| Load average (1, 5, 15 minutes) | 0.35 0.17 0.06 at the start, 1.02 1.01 1.00 at the end |
| Packages | NetEvolve.Ids from commit `b371f65`, StronglyTypedId 1.0.0-beta08, StronglyTypedId.Templates 1.0.0-beta08, Vogen 8.0.7, Microsoft.EntityFrameworkCore.Sqlite 11.0.1 |
| Not measured | .NET 10 (one runtime is measured), the generators in an IDE or with the other analyzers of the packages |

<!-- benchmarks:environment:end -->

<details>
<summary>Raw tables with Mean and Allocated</summary>

Columns: `Ratio` to the raw value, `Mean` per operation, `Allocated` per operation. † marks a standard deviation above 10 % of the mean.

#### `ComparisonEqualityBenchmarks`: `Equals`, one operation is one comparison (`OperationsPerInvoke = 1024`)

<!-- benchmarks:raw-comparison-equality:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 0.4708 ns | 0 B |
| GuidIds | 1.00 | 0.4714 ns | 0 B |
| GuidStronglyTyped | 1.04 | 0.4894 ns | 0 B |
| GuidVogen | 1.93 | 0.9089 ns | 0 B |
| GuidVogenNoValidation | 1.00 | 0.4704 ns | 0 B |
| IntRaw | 1.00 | 0.3821 ns | 0 B |
| IntIds | 1.01 | 0.3842 ns | 0 B |
| IntStronglyTyped | 1.00 | 0.3825 ns | 0 B |
| IntVogen | 2.09 | 0.7986 ns | 0 B |
| IntVogenNoValidation | 1.05 | 0.4030 ns | 0 B |
| StringRaw | 1.00 | 2.9718 ns | 0 B |
| StringIds | 0.95 | 2.8232 ns | 0 B |
| StringStronglyTyped | 0.95 | 2.8095 ns | 0 B |
| StringVogen | 1.04 | 3.0918 ns | 0 B |
| StringVogenNoValidation | 0.95 | 2.8156 ns | 0 B |

<!-- benchmarks:raw-comparison-equality:end -->

#### `ComparisonHashCodeBenchmarks`: `GetHashCode`, one operation is one hash

<!-- benchmarks:raw-comparison-hash-code:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 0.4054 ns | 0 B |
| GuidIds | 1.00 | 0.4052 ns | 0 B |
| GuidStronglyTyped | 1.98 | 0.8019 ns | 0 B |
| GuidVogen | 2.07 | 0.8387 ns | 0 B |
| GuidVogenNoValidation | 1.98 | 0.8022 ns | 0 B |
| IntRaw | 1.00 | 0.2697 ns | 0 B |
| IntIds | 1.00 | 0.2696 ns | 0 B |
| IntStronglyTyped | 1.00 | 0.2697 ns | 0 B |
| IntVogen | 1.02 | 0.2759 ns | 0 B |
| IntVogenNoValidation | 1.01 | 0.2729 ns | 0 B |
| StringRaw | 1.00 | 15.9070 ns | 0 B |
| StringIds | 1.00 | 15.9459 ns | 0 B |
| StringStronglyTyped | 0.99 | 15.7733 ns | 0 B |
| StringVogen | 1.01 | 16.1404 ns | 0 B |
| StringVogenNoValidation | 1.00 | 15.9342 ns | 0 B |

<!-- benchmarks:raw-comparison-hash-code:end -->

#### `ComparisonDictionaryLookupBenchmarks`: lookup in a `Dictionary<T, int>` of 1024 keys, one operation is one lookup

<!-- benchmarks:raw-comparison-dictionary-lookup:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 2.587 ns | 0 B |
| GuidIds | 1.02 | 2.633 ns | 0 B |
| GuidStronglyTyped | 0.98 | 2.527 ns | 0 B |
| GuidVogen | 1.31 | 3.390 ns | 0 B |
| GuidVogenNoValidation | 1.02 | 2.631 ns | 0 B |
| IntRaw | 1.00 | 1.793 ns | 0 B |
| IntIds | 1.05 | 1.880 ns | 0 B |
| IntStronglyTyped | 1.08 | 1.933 ns | 0 B |
| IntVogen | 1.23 | 2.214 ns | 0 B |
| IntVogenNoValidation | 1.08 | 1.942 ns | 0 B |
| StringRaw | 1.00 | 17.414 ns | 0 B |
| StringIds | 1.65 | 28.681 ns | 0 B |
| StringStronglyTyped | 1.67 | 29.151 ns | 0 B |
| StringVogen | 1.73 | 30.091 ns | 0 B |
| StringVogenNoValidation | 1.70 | 29.631 ns | 0 B |

<!-- benchmarks:raw-comparison-dictionary-lookup:end -->

#### `ComparisonSpanFormatBenchmarks`: `TryFormat` into a `Span<char>` and a `Span<byte>` (UTF-8), one operation is one value

<!-- benchmarks:raw-comparison-span-format:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRawBytes | 1.00 | 1.693 ns | 0 B |
| GuidIdsBytes | 1.00 | 1.690 ns | 0 B |
| GuidStronglyTypedBytes | 1.08 | 1.824 ns | 0 B |
| GuidVogenBytes | 1.16 | 1.968 ns | 0 B |
| GuidVogenNoValidationBytes | 1.09 | 1.837 ns | 0 B |
| GuidRawChars | 1.00 | 2.089 ns | 0 B |
| GuidIdsChars | 1.00 | 2.087 ns | 0 B |
| GuidStronglyTypedChars | 1.08 | 2.253 ns | 0 B |
| GuidVogenChars | 1.13 | 2.365 ns | 0 B |
| GuidVogenNoValidationChars | 1.10 | 2.288 ns | 0 B |
| IntRawBytes | 1.00 | 6.105 ns | 0 B |
| IntIdsBytes | 0.96 | 5.865 ns | 0 B |
| IntStronglyTypedBytes | 1.00 | 6.108 ns | 0 B |
| IntVogenBytes | 1.01 | 6.189 ns | 0 B |
| IntVogenNoValidationBytes | 0.97 | 5.940 ns | 0 B |
| IntRawChars | 1.00 | 6.602 ns | 0 B |
| IntIdsChars | 0.98 | 6.440 ns | 0 B |
| IntStronglyTypedChars | 0.99 | 6.553 ns | 0 B |
| IntVogenChars | 1.02 | 6.738 ns | 0 B |
| IntVogenNoValidationChars | 0.97 | 6.407 ns | 0 B |

<!-- benchmarks:raw-comparison-span-format:end -->

#### `ComparisonParseBenchmarks`: `ISpanParsable<T>.Parse` of a `ReadOnlySpan<char>`, one operation is one value

<!-- benchmarks:raw-comparison-parse:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 23.43 ns | 0 B |
| GuidIds | 1.29 | 30.17 ns | 0 B |
| GuidStronglyTyped | 1.29 | 30.29 ns | 0 B |
| GuidVogen | 1.55 | 36.41 ns | 0 B |
| GuidVogenNoValidation | 1.29 | 30.31 ns | 0 B |
| IntRaw | 1.00 | 10.19 ns | 0 B |
| IntIds | 1.01 | 10.26 ns | 0 B |
| IntStronglyTyped | 1.00 | 10.21 ns | 0 B |
| IntVogen | 1.01 | 10.28 ns | 0 B |
| IntVogenNoValidation | 1.01 | 10.26 ns | 0 B |

<!-- benchmarks:raw-comparison-parse:end -->

#### `ComparisonJsonBenchmarks`: System.Text.Json, the `Write` rows serialize into a reused buffer, the other rows deserialize prepared bytes

<!-- benchmarks:raw-comparison-json:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 55.73 ns | 0 B |
| GuidIds | 1.06 | 59.00 ns | 0 B |
| GuidStronglyTyped | 1.03 | 57.22 ns | 0 B |
| GuidVogen | 1.09 | 60.67 ns | 0 B |
| GuidVogenNoValidation | 1.02 | 57.06 ns | 0 B |
| GuidRawWrite | 1.00 | 17.11 ns | 0 B |
| GuidIdsWrite | 1.02 | 17.49 ns | 0 B |
| GuidStronglyTypedWrite | 1.00 | 17.11 ns | 0 B |
| GuidVogenWrite | 1.21 | 20.63 ns | 0 B |
| GuidVogenNoValidationWrite | 1.00 | 17.10 ns | 0 B |
| IntRaw | 1.00 | 52.13 ns | 0 B |
| IntIds | 1.05 | 54.91 ns | 0 B |
| IntStronglyTyped | 1.02 | 53.24 ns | 0 B |
| IntVogen | 2.74 | 142.78 ns | 0 B |
| IntVogenNoValidation | 2.70 | 140.99 ns | 0 B |
| IntRawWrite | 1.00 | 22.04 ns | 0 B |
| IntIdsWrite | 1.03 | 22.68 ns | 0 B |
| IntStronglyTypedWrite | 0.98 | 21.58 ns | 0 B |
| IntVogenWrite | 1.87 | 41.19 ns | 0 B |
| IntVogenNoValidationWrite | 1.85 | 40.84 ns | 0 B |
| StringRaw | 1.00 | 56.44 ns | 80 B |
| StringIds | 1.01 | 57.07 ns | 80 B |
| StringStronglyTyped | 1.00 | 56.49 ns | 80 B |
| StringVogen | 1.00 | 56.64 ns | 80 B |
| StringVogenNoValidation | 0.96 | 54.01 ns | 80 B |
| StringRawWrite | 1.00 | 24.56 ns | 0 B |
| StringIdsWrite | 1.01 | 24.81 ns | 0 B |
| StringStronglyTypedWrite | 0.98 | 24.08 ns | 0 B |
| StringVogenWrite | 0.97 | 23.74 ns | 0 B |
| StringVogenNoValidationWrite | 0.98 | 24.13 ns | 0 B |

<!-- benchmarks:raw-comparison-json:end -->

#### `ComparisonEfCoreBenchmarks`: one query by key on in-memory SQLite, one operation is one query

<!-- benchmarks:raw-comparison-ef-core:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 12.94 μs | 8 KB |
| GuidIds | 1.02 | 13.19 μs | 8.03 KB |
| GuidStronglyTyped | 1.02 | 13.24 μs | 8.07 KB |
| GuidVogen | 1.04 | 13.49 μs | 8.05 KB |
| GuidVogenNoValidation | 1.06 | 13.66 μs | 8.09 KB |
| IntRaw | 1.00 | 12.74 μs | 7.58 KB |
| IntIds | 1.00 | 12.75 μs | 7.73 KB |
| IntStronglyTyped | 1.01 | 12.91 μs | 7.77 KB |
| IntVogen | 1.00 | 12.80 μs | 7.73 KB |
| IntVogenNoValidation | 1.02 | 12.93 μs | 7.79 KB |
| StringRaw | 1.00 | 13.46 μs | 7.88 KB |
| StringIds | 1.00 | 13.40 μs | 7.86 KB |
| StringStronglyTyped | 1.01 | 13.55 μs | 7.92 KB |
| StringVogen | 1.01 | 13.59 μs | 7.9 KB |
| StringVogenNoValidation | 1.01 | 13.65 μs | 7.94 KB |

<!-- benchmarks:raw-comparison-ef-core:end -->

#### `ComparisonHookBenchmarks`: IDs with `NormalizeInput` and `Validate`, one operation is one value

<!-- benchmarks:raw-comparison-hook:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRawCreate | 1.00 | 5.7542 ns | 0 B |
| GuidIdsCreate | 0.92 | 5.2889 ns | 0 B |
| GuidVogenCreate | 1.01 | 5.8284 ns | 0 B |
| GuidRawJson | 1.00 | 62.7612 ns | 0 B |
| GuidIdsJson | 1.01 | 63.2949 ns | 0 B |
| GuidVogenJson | 1.01 | 63.4790 ns | 0 B |
| GuidRawParse | 1.00 | 19.7907 ns | 0 B |
| GuidIdsParse | 1.52 | 30.0326 ns | 0 B |
| GuidVogenParse | 1.51 | 29.7893 ns | 0 B |
| GuidRawTryCreate | 1.00 | 5.4859 ns | 0 B |
| GuidIdsTryCreate | 0.96 | 5.2710 ns | 0 B |
| GuidVogenTryCreate | 1.05 | 5.7747 ns | 0 B |
| IntRawCreate † | ? | 0.0007 ns | 0 B |
| IntIdsCreate † | ? | 0.0001 ns | 0 B |
| IntVogenCreate | ? | 0.1560 ns | 0 B |
| IntRawJson | 1.00 | 40.1535 ns | 0 B |
| IntIdsJson | 1.06 | 42.4167 ns | 0 B |
| IntVogenJson | 3.03 | 121.6719 ns | 0 B |
| IntRawParse | 1.00 | 5.6119 ns | 0 B |
| IntIdsParse | 0.98 | 5.4922 ns | 0 B |
| IntVogenParse | 0.98 | 5.4816 ns | 0 B |
| IntRawTryCreate † | 1.03 | 0.0038 ns | 0 B |
| IntIdsTryCreate † | 0.34 | 0.0013 ns | 0 B |
| IntVogenTryCreate † | 0.14 | 0.0005 ns | 0 B |
| StringRawCreate | 1.00 | 0.9440 ns | 0 B |
| StringIdsCreate | 1.17 | 1.1038 ns | 0 B |
| StringVogenCreate | 1.42 | 1.3372 ns | 0 B |
| StringRawJson | 1.00 | 51.7408 ns | 80 B |
| StringIdsJson | 1.03 | 53.3174 ns | 80 B |
| StringVogenJson | 1.03 | 53.2840 ns | 80 B |
| StringRawParse | 1.00 | 1.0005 ns | 0 B |
| StringIdsParse | 0.56 | 0.5576 ns | 0 B |
| StringVogenParse | 0.57 | 0.5670 ns | 0 B |
| StringRawTryCreate | 1.00 | 1.0496 ns | 0 B |
| StringIdsTryCreate | 0.91 | 0.9582 ns | 0 B |
| StringVogenTryCreate | 0.74 | 0.7819 ns | 0 B |

<!-- benchmarks:raw-comparison-hook:end -->

#### `ComparisonHookEfCoreBenchmarks`: one query by key on in-memory SQLite, one operation is one query

<!-- benchmarks:raw-comparison-hook-ef-core:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| GuidRaw | 1.00 | 12.98 μs | 8 KB |
| GuidIds | 1.02 | 13.18 μs | 8.03 KB |
| GuidVogen | 1.03 | 13.41 μs | 8.05 KB |
| IntRaw | 1.00 | 12.57 μs | 7.58 KB |
| IntIds | 1.03 | 12.91 μs | 7.73 KB |
| IntVogen | 1.00 | 12.56 μs | 7.73 KB |
| StringRaw | 1.00 | 13.78 μs | 7.88 KB |
| StringIds | 0.98 | 13.44 μs | 7.86 KB |
| StringVogen | 0.98 | 13.45 μs | 7.9 KB |

<!-- benchmarks:raw-comparison-hook-ef-core:end -->

#### `ComparisonBuildCostBenchmarks`: 50 IDs, one operation is one generator run or one emit of the compilation

<!-- benchmarks:raw-comparison-build-cost:start -->

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| EmitNone | 1.00 | 811.0 μs | 680.77 KB |
| EmitIds | 271.50 | 220,182.9 μs | 40775.28 KB |
| EmitStronglyTyped | 212.61 | 172,421.4 μs | 30712.5 KB |
| EmitVogen | 533.81 | 432,907.2 μs | 86338.59 KB |
| GeneratorRunIds | 1.00 | 3,708.6 μs | 4868.2 KB |
| GeneratorRunStronglyTyped | 0.43 | 1,611.8 μs | 4421.09 KB |
| GeneratorRunVogen | 84.33 | 312,677.0 μs | 120484.37 KB |

<!-- benchmarks:raw-comparison-build-cost:end -->

</details>

## Sources

- NetEvolve.Ids: [README](../README.md), [package README](../src/NetEvolve.Ids/README.md), [rules](rules/usage) and the code in this repository.
- StronglyTypedId: [README at tag `v1.0.0-beta08`](https://github.com/andrewlock/StronglyTypedId/blob/v1.0.0-beta08/README.md), [templates](https://github.com/andrewlock/StronglyTypedId/tree/v1.0.0-beta08/src/StronglyTypedIds.Templates), [diagnostics](https://github.com/andrewlock/StronglyTypedId/tree/v1.0.0-beta08/src/StronglyTypedIds/Diagnostics) and the [NuGet package](https://www.nuget.org/packages/StronglyTypedId/1.0.0-beta08).
- Vogen: [documentation at tag `8.0.7`](https://github.com/SteveDunn/Vogen/tree/8.0.7/docs/site/Writerside/topics), in particular [FAQ](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/FAQ.md), [Configuration](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Configuration.md), [Overriding methods](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/tutorials/Overriding-methods.md), [`CastOperator`](https://github.com/SteveDunn/Vogen/blob/8.0.7/src/Vogen.SharedTypes/CastOperator.cs), [Integration](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Integration.md), [Analyzer rules](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Analyzer-Rules.md), [Swagger](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/how-to/Use-in-Swagger.md), [logging](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/tutorials/Working-with-logging-frameworks.md), [conversion mechanisms](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/how-to/conversion-mechanisms.md), the generator source at that tag and the [NuGet package](https://www.nuget.org/packages/Vogen/8.0.7).
