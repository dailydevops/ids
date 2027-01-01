# NetEvolve.Ids

[![License](https://img.shields.io/github/license/dailydevops/ids.svg)](LICENSE)
[![Build Status](https://img.shields.io/github/actions/workflow/status/dailydevops/ids/cicd.yml?branch=main)](https://github.com/dailydevops/ids/actions)
[![Contributors](https://img.shields.io/github/contributors/dailydevops/ids.svg)](https://github.com/dailydevops/ids/graphs/contributors)

A source generator for strongly typed IDs in .NET with low overhead compared to the raw value. It turns a
`partial struct` marked with `[Id<T>]` into a complete ID type, so IDs of different entities can no longer be mixed up.
The generated code integrates with Entity Framework Core, System.Text.Json, TypeConverter, OpenAPI, NSwag, Swashbuckle, Dapper, MessagePack, Orleans, Newtonsoft.Json and Serilog. The package ships
as a Roslyn component only and adds no runtime dependency to the consuming project.

The usage documentation is in the [package README](src/NetEvolve.Ids/README.md), which is also shown on
[nuget.org](https://www.nuget.org/packages/NetEvolve.Ids/).

## Overview

The solution consists of one package, its tests and its benchmarks:

- **Generator**: an incremental source generator and an analyzer, packed into one NuGet package
- **Test Projects**: unit tests for the generator and integration tests against real databases and a NativeAOT app
- **Benchmarks**: BenchmarkDotNet comparisons of every operation of an ID with the raw backing type

## Projects

### Generator

- **[NetEvolve.Ids](src/NetEvolve.Ids/README.md)** - Packing project of the NuGet package
- **NetEvolve.Ids.Roslyn4_4** - Generator and analyzer built against Roslyn 4.4
- **NetEvolve.Ids.Roslyn4_6** - Generator and analyzer built against Roslyn 4.6
- **NetEvolve.Ids.Roslyn4_8** - Generator and analyzer built against Roslyn 4.8
- **NetEvolve.Ids.Roslyn4_11** - Generator and analyzer built against Roslyn 4.11
- **NetEvolve.Ids.Roslyn4_12** - Generator and analyzer built against Roslyn 4.12
- **NetEvolve.Ids.Roslyn5_0** - Generator and analyzer built against Roslyn 5.0
- **NetEvolve.Ids.Roslyn5_6** - Generator and analyzer built against Roslyn 5.6

### Tests

- **NetEvolve.Ids.Tests.Unit** - Generator snapshots, analyzer rules, size and allocation checks, README samples
- **NetEvolve.Ids.Tests.Integration** - EF Core providers in containers, ASP.NET Core and NativeAOT
- **NetEvolve.Ids.Xample.Domain** - IDs of a domain project without any integration library, requested by the integration tests

### Benchmarks

- **NetEvolve.Ids.Benchmarks** - Performance of an ID against the raw value, results in [docs/benchmarks.md](docs/benchmarks.md)
- **NetEvolve.Ids.Benchmarks.VogenNoValidation** - Vogen types compiled with `VOGEN_NO_VALIDATION`, used by the comparison benchmarks, see [docs/comparison.md](docs/comparison.md)

## Features

- Generated IDs - constructor, equality, comparison, formatting, parsing and conversions for 11 backing types
- Time-ordered IDs - `New()` for `Guid` (version 7) and `Ulid` IDs
- Integrations - Entity Framework Core, System.Text.Json, OpenAPI, NSwag, Swashbuckle, Dapper, MessagePack, Orleans and Serilog, detected automatically; TypeConverter and Newtonsoft.Json on request with `[IdSupportTypeConverter]` and `[IdSupportNewtonsoftJson]` (which includes the TypeConverter); for IDs declared in a referenced project, the integration is requested with `[assembly: IdSupportEntityFramework<T>]` and its siblings
- Build cost - the generated converters cost compile time per ID, measured in [docs/benchmarks.md](docs/benchmarks.md#build-cost-buildcostbenchmarks)
- Analyzer - rules for declaration mistakes, with code fixes for NEID0001, NEID0002, NEID0004, NEID0005, NEID0006 and NEID0008, documented in [docs/rules/usage](docs/rules/usage)
- Low overhead - same size as the raw value and no additional allocations for the core operations, verified by tests and benchmarks; measured exceptions are documented in [docs/benchmarks.md](docs/benchmarks.md)

## Requirements

For projects that consume the package, see the [package README](src/NetEvolve.Ids/README.md#requirements):

- .NET SDK 8 or higher, full feature support with .NET 10; the package contains builds for Roslyn 4.4, 4.6, 4.8, 4.11, 4.12, 5.0 and 5.6
- Target framework .NET 8 or later, because the generated types implement `IUtf8SpanFormattable` and `IUtf8SpanParsable<T>`
- `New()` of `Guid` IDs: `Guid.CreateVersion7()` on .NET 9 or later, `Guid.NewGuid()` on .NET 8; the generated JSON schema registration (`JsonSchemaExporter`) needs .NET 9 or later
- Parsing a `Guid` ID directly from UTF-8 needs .NET 10; .NET 8 and .NET 9 transcode first and reject input longer than 256 bytes
- C# 11 or later for the generated code, C# 12 for the `partial struct X;` form used in the samples (`partial struct X { }` works with C# 11); the default of a project targeting .NET 8 is C# 12

## Getting Started

### Prerequisites

- [.NET SDK 11.0](https://dotnet.microsoft.com/download) or higher, the tests and benchmarks target `net10.0` and `net11.0`
- [Docker](https://www.docker.com/) for the integration tests, which start database containers
- [Git](https://git-scm.com/) for version control
- [Visual Studio 2026](https://visualstudio.microsoft.com/) or [Visual Studio Code](https://code.visualstudio.com/) (recommended)

### Installation

1. Clone the repository:

   ```bash
   git clone https://github.com/dailydevops/ids.git
   cd ids
   ```

2. Restore dependencies:

   ```bash
   dotnet restore
   ```

3. Build the solution:

   ```bash
   dotnet build
   ```

4. Run tests to verify installation:

   ```bash
   dotnet test
   ```

## Development

### Building

```bash
dotnet build
```

### Running Tests

```bash
# Run all tests
dotnet test

# Run specific test project
dotnet test --project tests/NetEvolve.Ids.Tests.Unit

# Run the unit tests against an older Roslyn build of the generator
dotnet test --project tests/NetEvolve.Ids.Tests.Roslyn4_4

# Publish and run applications with NativeAOT (needs the native toolchain)
dotnet test --project tests/NetEvolve.Ids.Tests.NativeAot

# Install the packed package with the .NET 8 and .NET 9 SDKs, build and run (skipped if an SDK is missing)
dotnet test --project tests/NetEvolve.Ids.Tests.Package
```

### Running Benchmarks

```bash
dotnet run -c Release --project benchmarks/NetEvolve.Ids.Benchmarks -f net11.0 -- --filter "*"
```

### Code Formatting

A Release build checks the formatting with CSharpier and fails on unformatted files.

```bash
# Format code using CSharpier
dotnet dnx csharpier -- format .
```

### Project Structure

```txt
src/                   # Production code
└── NetEvolve.Ids/    # Generator, analyzer and packing project

tests/                 # Test projects
├── NetEvolve.Ids.Tests.Unit/
├── NetEvolve.Ids.Tests.Integration/
└── NetEvolve.Ids.Xample.Domain/

benchmarks/            # BenchmarkDotNet project
docs/                  # Analyzer rules and benchmark results
templates/             # Documentation and file templates
```

## Architecture

- **Incremental generator**: IDs are found with `ForAttributeWithMetadataName`, and every pipeline step works on
  equatable models, so an edit outside an ID does not regenerate code
- **Roslyn-version builds**: the package contains one build per supported compiler under `analyzers/dotnet/roslynX.Y/cs`,
  and the SDK loads the highest one its compiler supports
- **Code writer**: the builders write straight into a pooled buffer of
  [NetEvolve.CodeBuilder](https://github.com/dailydevops/codebuilder), which ships next to each build of the generator
- **Integration detection**: the generator emits an integration only when the project references its library, or when
  it is requested with an `IdSupport*` attribute
- **IDs of referenced projects**: `[assembly: IdSupport*<T>]` builds the same model from the referenced type and feeds the
  same builders, which emit non-nested types into the requesting project
- **No runtime dependency**: the marker attributes are generated into the consuming project

## Performance

The benchmarks compare every operation of a generated ID with the raw backing type. The results are in
[docs/benchmarks.md](docs/benchmarks.md), which links back to the accepted differences below.

## Query performance (EF Core)

A query by an ID translates to the same SQL as a query by the raw value and allocates about 2 % more,
the cost of the value converter on the parameter. That overhead is accepted. Build the ID once and
use the variable in the predicate. Constructing it inside the predicate (`e.Id == new OrderId(value)`)
makes EF Core evaluate a constructor call per query and allocates about 25 % more. The
[package README](src/NetEvolve.Ids/README.md#queries) shows an example.

## Change tracking performance (EF Core)

`ChangeTracker.DetectChanges()` allocates 48 bytes per tracked entity more for a `string`-backed ID property than
for a `string` property (about 21 % more with 1000 entities). The cause is not the ID: EF Core reads every property of a
value type as a boxed object during change detection, with or without a value converter, while a `string` is already
a reference. A raw `int` property allocates exactly as much as an `IntId` or a `StringId`, and a custom value comparer
does not change that. An ID is a struct by design, so the difference cannot be removed and is accepted.
It is covered by `EfCoreChangeDetectionTests` and `EfCoreChangeDetectionBenchmarks`.

## Serialization performance (System.Text.Json)

`JsonSerializerOptions.NumberHandling` applies to number-backed IDs like to the raw value; `[JsonNumberHandling]` on a property is rejected by System.Text.Json for any non-number type, so use the option.

A System.Text.Json round trip of an ID allocates exactly as much as the raw value and produces the same
JSON, with one exception: reading a `string`-backed ID as a dictionary key allocates one string more per key than a
raw `string` key (32 bytes for a key of 3 characters, 80 bytes for 28 characters; 376 B against 296 B in the
`StringKeyId` row of `JsonBenchmarks`). The cause is System.Text.Json, not the generated converter: for a key type with a
custom converter the framework allocates a string of the key's length itself, even when the converter's
`ReadAsPropertyName` ignores the reader and returns a constant, and the converter then creates the ID's string on top
of it. The built-in `string` key avoids the second string through framework-internal code that no public API reaches,
so the extra allocation cannot be removed from generated code and is accepted. Other backing types are not affected. A number in a JSON string (`JsonNumberHandling.AllowReadingFromString`) is read without
allocating. The round trip takes about 3-4 % longer (a few nanoseconds). That remainder comes from the wrapper that
System.Text.Json puts around every custom converter, which built-in types do not go through. The generated
converter itself delegates straight to the framework converter of the backing type. The overhead is accepted.

## Dictionary keys (string)

A `Dictionary<StringId, T>` looks up a key in about twice the time of a `Dictionary<string, T>` with the default
comparer (about 2.0 times as long, 1000 keys of 28 characters, .NET 11; the figures are in
[docs/benchmarks.md](docs/benchmarks.md)), and allocates nothing on either side.
The cause is not the ID: a `Dictionary<string, T>` with the default comparer uses a non-randomized string comparer that
is private to the framework, while a `Dictionary<StringId, T>` goes through `GetHashCode()` of the struct, which
computes the randomized Marvin hash of the string on every lookup. A direct hash of one value takes as long through
the ID as for the raw string (about 14 ns on .NET 11, see `HashCodeBenchmarks`), and calling `GetHashCode()` without the
comparison argument makes no difference. There is no public API that reaches the framework comparer from generated
code, so the difference cannot be removed and is accepted. The ratio shrinks for longer keys, where the comparison
dominates. Other backing types are not affected: `Dictionary<UlidId, T>` and the integer and `Guid` IDs match the raw
key. It is covered by `DictionaryLookupBenchmarks`.

If a dictionary is hot, key it by `id.Value` (a `Dictionary<string, T>`) instead of by the ID: the lookup then takes the
framework comparer path of the raw string. The `StringIdByValue` row of `DictionaryLookupBenchmarks` measures exactly
that (`_string[new StringId(key).Value]`): it takes about as long as the raw key, while `Dictionary<StringId, T>` takes about
2.0 times as long, see `DictionaryLookupBenchmarks` in [docs/benchmarks.md](docs/benchmarks.md). The generated `Equals`, `GetHashCode` and constructor of a string ID are plain
`==`, `_value.GetHashCode()` and a null check, so they inline without dynamic PGO as well (for example NativeAOT).

## Parse performance (Guid)

Parsing a `Guid`-backed ID takes about 36 ns against about 25.5 ns for `Guid.Parse` (about 1.4x) and allocates
nothing on either side. That remainder comes from tiered PGO in the JIT, not from the generated code: with
`DOTNET_TieredPGO=0` the ratio is 0.98x, with `DOTNET_TieredCompilation=0` it is 1.03x. The overhead is accepted.
Forcing the difference away with `[MethodImpl(MethodImplOptions.NoInlining)]` was measured (1.03x) and is not adopted.

## Contributing

We welcome contributions from the community! Please read our [Contributing Guidelines](CONTRIBUTING.md) before submitting a pull request.

Key points:

- Follow the [Conventional Commits](https://www.conventionalcommits.org/) format for commit messages
- Write tests for new functionality
- Follow existing code style and conventions
- Update documentation as needed

## Code of Conduct

This project adheres to the Contributor Covenant [Code of Conduct](CODE_OF_CONDUCT.md). By participating, you are expected to uphold this code. Please report unacceptable behavior to [info@daily-devops.net](mailto:info@daily-devops.net).

## Documentation

- **[Package README](src/NetEvolve.Ids/README.md)** - Installation and usage of NetEvolve.Ids
- **[Analyzer Rules](docs/rules/usage)** - Description of every NEID rule
- **[Benchmarks](docs/benchmarks.md)** - Benchmark results on .NET 10 and .NET 11
- **[Comparison](docs/comparison.md)** - Features and benchmarks compared with StronglyTypedId and Vogen
- **[Contributing Guidelines](CONTRIBUTING.md)** - How to contribute to this project
- **[Code of Conduct](CODE_OF_CONDUCT.md)** - Community standards and expectations
- **[License](LICENSE)** - Project licensing information

## Versioning

This project uses [GitVersion](https://gitversion.net/) for automated semantic versioning based on Git history and [Conventional Commits](https://www.conventionalcommits.org/). Version numbers are automatically calculated during the build process.

## Support

- **Issues**: Report bugs or request features on [GitHub Issues](https://github.com/dailydevops/ids/issues)
- **Documentation**: Read the full documentation in this repository

## Further reading

- [Why an OrderId Is Not a Guid: Strongly Typed IDs in .NET](https://daily-devops.net/posts/strongly-typed-ids-1-primitive-obsession/): the problem this package solves

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

---

> [!NOTE]
> **Made with ❤️ by the NetEvolve Team**
> Visit us at [https://www.daily-devops.net](https://www.daily-devops.net) for more information about our services and solutions.
