# Comparison with StronglyTypedId and Vogen

This page compares NetEvolve.Ids with two other source generators that remove primitive obsession in .NET: [StronglyTypedId](https://github.com/andrewlock/StronglyTypedId) (Andrew Lock) and [Vogen](https://github.com/SteveDunn/Vogen) (Steve Dunn). It has two parts: a [feature comparison](#feature-comparison) and [measured benchmarks](#benchmarks) against the raw value.

## Versions compared

Read on 2026-12-08.

| Library | Version | Released | Source of the statements |
|---------|---------|----------|--------------------------|
| NetEvolve.Ids | 0.41.0 (NuGet); the code and READMEs of this repository at commit `073ca01` | 2026-12-07 | [README](../README.md), [package README](../src/NetEvolve.Ids/README.md) and the code in this repository |
| StronglyTypedId | 1.0.0-beta08 | 2024-04-25 | [README at tag `v1.0.0-beta08`](https://github.com/andrewlock/StronglyTypedId/blob/v1.0.0-beta08/README.md), the generator source at that tag and the contents of the [NuGet package](https://www.nuget.org/packages/StronglyTypedId/1.0.0-beta08) |
| Vogen | 8.0.7 | 2026-07-21 | [documentation at tag `8.0.7`](https://github.com/SteveDunn/Vogen/tree/8.0.7/docs/site/Writerside/topics), the generator source at that tag and the contents of the [NuGet package](https://www.nuget.org/packages/Vogen/8.0.7) |

Two things to know about the versions:

- StronglyTypedId has no stable release of the current design. Its stable versions on NuGet are 0.1.2 (2019) to 0.2.1 (2020), which predate the template system and the incremental generator; every version since 1.0.0-beta01 (2021) is a pre-release, and 1.0.0-beta08 is the newest. This page compares 1.0.0-beta08, the version its README tells you to install, and does not describe 0.x.
- Vogen has a 9.0.0 pre-release (beta.2, 2026-07-21); this page compares the stable 8.0.7.

The community templates (`StronglyTypedId.Templates` 1.0.0-beta08) are part of the StronglyTypedId column wherever a cell says "template".

## Scope

NetEvolve.Ids and StronglyTypedId generate IDs: a struct around one raw value that identifies an entity. Vogen is a general value object generator. An ID is one use of it, but the same attribute also creates a validated `Age`, a normalized `Postcode` or a wrapper around a `decimal` or a `DateTime`, as a struct, a class or a record. That is why Vogen has features the two ID generators do not have (validation, normalization, pre-set instances, a broad choice of wrapped types), and why some of its defaults differ: a Vogen type is by default constructed through `From`, validated and checked for initialization, which an ID generator does not need. The benchmarks below show the cost of those defaults where it is measurable.

## Feature comparison

A cell with "not verified" means the statement could not be confirmed in the documentation or the source of the version above, which is not the same as "not supported". Links point to the source of a non-obvious claim.

| | NetEvolve.Ids 0.41.0 | StronglyTypedId 1.0.0-beta08 | Vogen 8.0.7 |
|---|---|---|---|
| **Declaration** | `[Id<int>] public partial struct OrderId;` | `[StronglyTypedId(Template.Int)] public partial struct OrderId { }` ([README](https://github.com/andrewlock/StronglyTypedId/blob/v1.0.0-beta08/README.md#using-different-types-as-a-backing-fields)) | `[ValueObject<int>] public partial struct OrderId;` ([README](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/nuget-readme.md)) |
| **Kind of type** | plain `partial struct` only; a class, record, record struct or ref struct is reported ([NEID0002](rules/usage/neid0002.md)) | `partial struct` ([README](https://github.com/andrewlock/StronglyTypedId/blob/v1.0.0-beta08/README.md#usage)) | struct, class, record struct and record class ([records](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Records.md)) |
| **Backing types** | `string`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `Guid`, `ByteAether.Ulid.Ulid`; no custom backing types ([NEID0010](rules/usage/neid0010.md)) | built in: `Guid`, `int`, `long`, `string` ([README](https://github.com/andrewlock/StronglyTypedId/blob/v1.0.0-beta08/README.md#using-different-types-as-a-backing-fields)); the community templates add a nullable string and MassTransit `NewId`; any other type with a custom template ([templates](https://github.com/andrewlock/StronglyTypedId/tree/v1.0.0-beta08/src/StronglyTypedIds.Templates)) | any type except collections; conversions exist for `string`, `int`, `long`, `short`, `byte`, `float`, `double`, `decimal`, `DateTime`, `DateOnly`, `TimeOnly`, `DateTimeOffset`, `Guid`, `bool`, other types get generic conversions ([FAQ](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/FAQ.md#what-primitive-types-are-supported)) |
| **Creation** | constructor; `New()` for `Guid` (`Guid.CreateVersion7()`) and `Ulid` | constructor; `New()` for `Guid` is `Guid.NewGuid()` ([template](https://github.com/andrewlock/StronglyTypedId/blob/v1.0.0-beta08/src/StronglyTypedIds/EmbeddedSources.Guid.cs)) | `From` and `TryFrom`; `new` and `default` are reported as errors ([VOG009, VOG010](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Analyzer-Rules.md)); `FromNewGuid()` for `Guid` is opt-in (`Customizations.AddFactoryMethodForGuids`, [FAQ](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/FAQ.md#can-i-have-a-factory-method-for-value-objects-that-wrap-guids)), its algorithm is not verified; a custom factory is shown in [Working with IDs](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/Working-with-IDs.md) |
| **Generated members** | `Value`, `Empty`, `IsEmpty`, equality and comparison with operators, `ToString`, `IFormattable`, `ISpanFormattable`, `IUtf8SpanFormattable`, `IParsable<T>`, `ISpanParsable<T>`, `IUtf8SpanParsable<T>`, explicit conversions ([package README](../src/NetEvolve.Ids/README.md#generated-members)) | `Value`, `Empty`, equality and comparison with operators, `ToString`, `IComparable<T>`, `IEquatable<T>`, `IFormattable`, `ISpanFormattable`, `IParsable<T>`, `ISpanParsable<T>`, `IUtf8SpanFormattable`, `IUtf8SpanParsable<T>`; no conversion operators in the generated source ([README](https://github.com/andrewlock/StronglyTypedId/blob/v1.0.0-beta08/README.md#usage)) | `Value`, `IsInitialized()`, `From`/`TryFrom`, equality (also with the primitive) and comparison, explicit casts, `IParsable<T>`, `ISpanParsable<T>`, `IUtf8SpanParsable<T>`, `IFormattable`, `ISpanFormattable`, `IUtf8SpanFormattable`, `IConvertible`, debugger attributes; more on request such as numeric interfaces and static abstracts ([configuration](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Configuration.md); generated source of 8.0.7 for an `int`) |
| **Validation** | none; an ID is any value of its backing type | none; the `string` template rejects `null` | `Validate` method per type, custom exception type, `TryFrom` returns the error ([tutorial](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/tutorials/ValidationTutorial.md)) |
| **Normalization, pre-set instances** | none | none | `NormalizeInput` method ([how-to](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/how-to/NormalizationHowTo.md)); pre-set instances ([tutorial](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/tutorials/Specifying-pre-set-values.md)) |
| **Custom code generation** | none | custom templates (`*.typedid` files, several per ID, a defaults attribute per assembly, a code fix that creates a missing template) ([README](https://github.com/andrewlock/StronglyTypedId/blob/v1.0.0-beta08/README.md#using-custom-templates)) | none as templates; behaviour is tuned with attribute parameters and `VogenDefaults` ([configuration](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Configuration.md)) |
| **Default value (`default`)** | allowed; `Empty` and `IsEmpty` exist; creating one without a value is reported ([NEID0006](rules/usage/neid0006.md)) | allowed | an uninitialized instance exists, accessing `Value` throws; analyzer errors for `default` and `new` (VOG009, VOG010) |
| **System.Text.Json** | automatic when referenced; converter attached to the ID, registration and JSON schema helpers | in every built-in template ([README](https://github.com/andrewlock/StronglyTypedId/blob/v1.0.0-beta08/README.md#usage)) | in the default conversions ([integration](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Integration.md)) |
| **TypeConverter** | opt-in (`[IdSupportTypeConverter]`) | in every built-in template | in the default conversions |
| **Entity Framework Core** | automatic when referenced; one convention call registers every ID | template `int-efcore`, `guid-efcore`, `long-efcore`, `string-efcore` (`StronglyTypedId.Templates`), registered per property | `Conversions.EfCoreValueConverter`, registered per property or with a generated convention for marker classes ([EF Core](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/EfCoreIntegrationHowTo.md)) |
| **Newtonsoft.Json** | opt-in (`[IdSupportNewtonsoftJson]`) | templates `*-newtonsoftjson` | `Conversions.NewtonsoftJson` |
| **Dapper** | automatic when referenced | templates `*-dapper` | `Conversions.DapperTypeHandler` |
| **MessagePack** | automatic when referenced | no template in the community package | `Conversions.MessagePack` |
| **Orleans** | automatic when referenced | no template in the community package | `Conversions.Orleans` (.NET 8 and C# 12) |
| **Serilog** | automatic when referenced, one registration call | no template in the community package | no generated code; the documentation shows a hand-written destructuring policy ([tutorial](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/tutorials/Working-with-logging-frameworks.md)) |
| **OpenAPI, Swashbuckle, NSwag** | Microsoft.AspNetCore.OpenApi, Swashbuckle (10 or later) and NSwag, automatic when referenced | no template in the community package | Swashbuckle: generated `MapType` extension or schema filter, on request ([Swagger](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/how-to/Use-in-Swagger.md)); Microsoft.AspNetCore.OpenApi: an `OpenApiSchemaCustomizations.GenerateOpenApiMappingExtensionMethod` option exists in the source ([enum](https://github.com/SteveDunn/Vogen/blob/8.0.7/src/Vogen.SharedTypes/OpenApiSchemaCustomizations.cs)), its behaviour is not verified; NSwag: not verified |
| **Other serializers and mappers** | FastEndpoints, Marten and Refit work with an ID ([package README](../src/NetEvolve.Ids/README.md)) | not verified | BSON (MongoDB), LinqToDB, ServiceStack.Text, `IXmlSerializable`, protobuf-net by documentation ([integration](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Integration.md)). NetEvolve.Ids has no MongoDB integration. |
| **How integrations are chosen** | detected from the references of the project, opt out with `[assembly: IdAutoGeneration(false)]`; TypeConverter and Newtonsoft.Json on request | by the templates named on the ID or in the assembly defaults; nothing is detected | by the `conversions` parameter, the default is TypeConverter and System.Text.Json; nothing is detected |
| **IDs declared in another project** | `[assembly: IdSupportEntityFramework<T>]` and siblings generate the integration in the consuming project, not for TypeConverter or Newtonsoft.Json ([package README](../src/NetEvolve.Ids/README.md#ids-declared-in-a-referenced-project)) | the converters are nested in the ID, so they are generated by the project that declares it, which must reference the library; no way to request them from another project found | marker classes with `[EfCoreConverter<T>]`, `[BsonSerializer<T>]` and `[MessagePack<T>]` generate those three in another project ([integration](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Integration.md#conversion-code-in-a-different-project)); the other conversions are generated by the declaring project |
| **Analyzers and diagnostics** | NEID0001 to NEID0012: declaration mistakes, redundant or unreferenced integrations, backing type, an ID created inside an EF Core query ([rules](rules/usage)) | four diagnostics (STRONGID001 to STRONGID004: not partial, unknown template, invalid template name, multiple defaults attributes) and a code fix for a missing template ([diagnostics](https://github.com/andrewlock/StronglyTypedId/tree/v1.0.0-beta08/src/StronglyTypedIds/Diagnostics)) | 35 rules, VOG001 to VOG037: declaration mistakes, `new`, `default` and reflection creation, validation and normalization methods, conversions, an EF Core query that compares with a primitive; code fixers ([rules](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/Analyzer-Rules.md)) |
| **NativeAOT and trimming** | published as NativeAOT in this repository's tests for System.Text.Json (with a `JsonSerializerContext`) and MessagePack; Orleans was not verified, and Newtonsoft.Json, Dapper and Swashbuckle are not AOT compatible ([package README](../src/NetEvolve.Ids/README.md#newtonsoftjson)); the other integrations are not covered by an AOT test | not verified (not mentioned in the README) | documented: the System.Text.Json converters have a source-generated factory and the Swashbuckle extension method avoids reflection ([conversion mechanisms](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/how-to/conversion-mechanisms.md)); not tested here |
| **Minimum .NET** | SDK 10 (Roslyn 5.0 or higher); consuming projects target .NET 8 or later, C# 11 or later; `New()` for `Guid` needs .NET 9 ([requirements](../src/NetEvolve.Ids/README.md#requirements)) | SDK 7 or later; any target framework, the generated code uses conditional compilation per target ([README](https://github.com/andrewlock/StronglyTypedId/blob/v1.0.0-beta08/README.md#requirements)) | generator targets .NET Standard 2.0 with builds for Roslyn 4.4 to 4.12 in the package; generated code compatible with C# 6 and later, some features need C# 12; the minimum SDK is not verified ([FAQ](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/FAQ.md#what-versions-of-net-are-supported)) |
| **Package layout and run-time dependency** | one analyzer package with a Roslyn 5.0 and a Roslyn 5.6 build; no run-time dependency, the marker attributes are generated into the project | one analyzer package; the marker attributes are in `StronglyTypedIds.Attributes.dll`, marked `[Conditional]`, so the runtime assembly can be excluded (`ExcludeAssets="runtime"`); an optional second package holds the templates ([README](https://github.com/andrewlock/StronglyTypedId/blob/v1.0.0-beta08/README.md#installing)) | one package with `Vogen.dll` (not needed at run time) and `Vogen.SharedTypes.dll` (about 18 KB, needed at run time for `ValueObjectValidationException` and `ValueObjectOrError`); excluding the runtime assets fails at run time ([installation](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/tutorials/Installation.md)) |
| **Size of the ID** | the size of the backing value, verified by a test | the size of the backing value (one field) | larger by default: a field `_isInitialized` is added; compile with `VOGEN_NO_VALIDATION` to remove it ([FAQ](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/FAQ.md#are-value-objects-any-bigger-than-the-primitives-that-they-wrap)) |
| **License** | MIT | MIT | Apache-2.0 |

### Where another library offers more

- **Vogen** is the only one of the three with validation, normalization, pre-set instances, a choice between struct, class and record and any wrapped type, and it has the widest list of serializer and mapper integrations (BSON/MongoDB, LinqToDB, ServiceStack.Text, XML). Its analyzer set is the largest (35 rules).
- **StronglyTypedId** is the only one with user-defined templates: an ID can contain any code and any integration, and the templates are plain C# files. NetEvolve.Ids has no such extension point and no custom backing types.
- **NetEvolve.Ids** detects the integrations from the references of the project, where the other two need them named per ID or per assembly. Among the three it is the one with a generated Serilog destructuring, a generated NSwag mapping (for Vogen not verified) and a `Ulid` backing type whose EF Core mapping keeps the chronological order. For IDs of a referenced project it generates EF Core, System.Text.Json, OpenAPI, NSwag, Swashbuckle, Dapper, MessagePack, Orleans and Serilog in the consuming project, where Vogen's documentation lists EF Core, BSON and MessagePack.

### Limits of NetEvolve.Ids

- The consuming project needs .NET SDK 10, targets .NET 8 or later and uses C# 11 or later. StronglyTypedId (SDK 7) and Vogen (generated code compatible with C# 6) support older projects.
- Custom backing types are not supported ([NEID0010](rules/usage/neid0010.md)); only the 11 listed backing types, and nothing like Vogen's `decimal`, `DateTime` or `bool`.
- IDs are structs; there are no classes or records.
- No validation or normalization of the value.
- No MongoDB, LinqToDB, ServiceStack.Text or XML integration.
- TypeConverter and Newtonsoft.Json cannot be requested for an ID of another project.
- The Newtonsoft.Json, Dapper and Swashbuckle integrations are not AOT compatible.
- No extension point for your own generated code.

## Benchmarks

The benchmarks live in `benchmarks/NetEvolve.Ids.Benchmarks`, in the classes with the prefix `Comparison`, and follow the array pattern of the other benchmark classes of that project (`OperationsPerInvoke`, so the JIT cannot fold the operands). They are listed in [benchmarks.md](benchmarks.md#comparison-with-stronglytypedid-and-vogen). The loops are generic helpers (`ComparisonWorkloads`) that are inlined into every benchmark method, so each library runs the same code against its own type. The raw value is the baseline of every group; `Ratio` is the ID divided by the raw value, and it is the figure to read. A row marked with a dagger has a standard deviation above 10 % of its mean: do not read it as a difference.

### What is compared

Types: `int`, `System.Guid` and `string` for every operation they apply to. `long` is left out (it has the shape of `int`), and so is `Ulid`: StronglyTypedId has no such backing type. A string has nothing to format or parse, so it has no row in the format and parse classes.

Rows per group:

| Row | What it is |
|-----|------------|
| `Raw` | the raw value, the baseline |
| `Ids` | NetEvolve.Ids, `[Id<T>]` |
| `StronglyTyped` | StronglyTypedId, `[StronglyTypedId(Template.Int)]`, `Template.Guid` and `Template.String`, with the community templates `int-efcore`, `guid-efcore` and `string-efcore` for the EF Core converter, as its [README](https://github.com/andrewlock/StronglyTypedId/blob/v1.0.0-beta08/README.md#community-templates-package-stronglytypedidtemplates) shows. The built-in templates already contain the TypeConverter and the System.Text.Json converter. |
| `Vogen` | Vogen, `[ValueObject<T>(conversions: Conversions.Default \| Conversions.EfCoreValueConverter)]`, that is the default conversions (TypeConverter and System.Text.Json) and the EF Core converter, created with `From`. This is the default configuration: every `Value` access and every `Equals` checks that the instance is initialized (`_isInitialized`). |
| `VogenNoValidation` | the same Vogen declaration compiled with the documented switch `VOGEN_NO_VALIDATION` ([FAQ](https://github.com/SteveDunn/Vogen/blob/8.0.7/docs/site/Writerside/topics/reference/FAQ.md#are-value-objects-any-bigger-than-the-primitives-that-they-wrap)), which removes the field and the check. |

The `VogenNoValidation` rows exist because the check is a design decision of Vogen, not of the benchmark: it is how Vogen finds an instance that was created without `From`. The switch is a compilation-wide constant, so these three types live in a sibling project, `benchmarks/NetEvolve.Ids.Benchmarks.VogenNoValidation`. The three generators themselves coexist in one project without trouble.

The EF Core registration follows each library's documentation: NetEvolve.Ids with its convention (`ConfigureConventions`), the other two with `HasConversion(new T.EfCoreValueConverter())` per property.

### Build cost

`ComparisonBuildCostBenchmarks` generates and compiles 50 IDs (`int`, `System.Guid` and `string` in turn) with each generator, which is loaded from its NuGet package folder into the benchmark process. All three generate what they generate by default, the TypeConverter and a System.Text.Json converter. NetEvolve.Ids is therefore set to exactly these two integrations (`[assembly: IdAutoGeneration(false)]`, `[assembly: IdSupportSystemTextJson]`, `[assembly: IdSupportTypeConverter]`), because it would otherwise also generate every integration whose library the benchmark process references, and the TypeConverter is opt-in for it. The StronglyTypedId generator is the one of the package (`analyzers/dotnet/cs`), the Vogen generator is its Roslyn 4.12 build, the highest one the Roslyn 5 of the benchmark project can host. `GeneratorRun*` is the first run on a fresh driver, `Emit*` parses the generated sources again, as the compiler does in a build, and emits single-threaded; `EmitNone` is the same 50 declarations without a generator, the floor of the build. The baseline of the `GeneratorRun*` rows is `GeneratorRunIds`, so their `Ratio` is the cost relative to NetEvolve.Ids; the baseline of the `Emit*` rows is the floor, so their `Ratio` is the cost relative to a build without IDs and has no raw-value counterpart. Generated source of the setup: NetEvolve.Ids 153 files, 499,163 characters; StronglyTypedId 53 files, 518,735 characters; Vogen 51 files, 1,435,881 characters. The generators were not run through an IDE, an analyzer or the compiler server, only as incremental generators in the compiler API, and the other analyzers of each package were not run.

### How to read the figures

- Absolute times vary between machines, runtimes and the load of the machine; compare the ratios inside one table, not times across tables or runs.
- The ratios of NetEvolve.Ids to the raw value are the ones of [benchmarks.md](benchmarks.md); a difference of a few percent in an array benchmark of 1 ns operations is a fraction of a nanosecond.
- Reading the `Ratio` column of the Vogen rows against the `VogenNoValidation` rows shows what the initialization check costs; where both are slower than the raw value, the cost is not the field.
- If the raw row of a group carries a dagger, the ratios of that group are not usable; read the `Mean` of its quiet rows instead.

<!-- benchmarks:start -->

### Environment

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

The load average at the start was just above 1, not below it; read the figures with that in mind.

### Measured tables

Columns: `Ratio` to the raw value (first), `Mean` per operation, `Allocated` per operation. A dagger marks a row with a standard deviation above 10 % of the mean.

#### `ComparisonEqualityBenchmarks`: `Equals`, one operation is one comparison (`OperationsPerInvoke = 1024`)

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

#### `ComparisonHashCodeBenchmarks`: `GetHashCode`, one operation is one hash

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

#### `ComparisonDictionaryLookupBenchmarks`: lookup in a `Dictionary<T, int>` of 1024 keys, one operation is one lookup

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

#### `ComparisonSpanFormatBenchmarks`: `TryFormat` into a `Span<char>` and a `Span<byte>` (UTF-8), one operation is one value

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

#### `ComparisonParseBenchmarks`: `ISpanParsable<T>.Parse` of a `ReadOnlySpan<char>`, one operation is one value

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

#### `ComparisonJsonBenchmarks`: System.Text.Json, the `Write` rows serialize into a reused buffer, the other rows deserialize prepared bytes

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

#### `ComparisonEfCoreBenchmarks`: one query by key on in-memory SQLite, one operation is one query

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

#### `ComparisonBuildCostBenchmarks`: 50 IDs, one operation is one generator run or one emit of the compilation

| Method | Ratio | Mean | Allocated |
|--------|------:|-----:|----------:|
| EmitNone | 1.00 | 1.294 ms | 681.03 KB |
| EmitIds | 290.50 | 375.131 ms | 40500.31 KB |
| EmitStronglyTyped | 205.23 | 265.023 ms | 30807.96 KB |
| EmitVogen | 580.48 | 749.603 ms | 86583.08 KB |
| GeneratorRunIds | 1.00 | 5.055 ms | 4655.67 KB |
| GeneratorRunStronglyTyped | 0.64 | 3.259 ms | 4421.54 KB |
| GeneratorRunVogen | 104.90 | 530.102 ms | 120524.36 KB |

<!-- benchmarks:end -->
