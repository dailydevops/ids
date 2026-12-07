# NetEvolve.Ids

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.Ids.svg)](https://www.nuget.org/packages/NetEvolve.Ids/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.Ids.svg)](https://www.nuget.org/packages/NetEvolve.Ids/)
[![License](https://img.shields.io/github/license/dailydevops/ids.svg)](https://github.com/dailydevops/ids/blob/main/LICENSE)

Source generator for strongly typed IDs with zero overhead compared to the raw value. An ID is a `readonly partial struct`
that wraps one raw value, so an `OrderId` can no longer be mixed up with a `CustomerId`. The package ships as a Roslyn
component only and adds no runtime dependency to the consuming project.

## Features

- Generated members - constructor, `Value`, `Empty`, `IsEmpty`, equality, comparison, formatting, parsing and conversions
- Time-ordered IDs - `New()` for `Guid` and `Ulid` IDs
- Entity Framework Core - value converters registered for every ID with one call
- System.Text.Json - IDs are written and read as their raw value
- MessagePack - IDs are written and read as their raw value, as property, collection element and dictionary key
- Orleans - IDs are written and read with the codec of their raw value, as grain argument, member of a `[GenerateSerializer]` type, collection element and dictionary key
- TypeConverter - opt-in with `[IdSupportTypeConverter]`, for configuration binding and other `TypeDescriptor` consumers
- Newtonsoft.Json - opt-in with `[IdSupportNewtonsoftJson]`, IDs are written and read as their raw value, as property, collection element and dictionary key; brings the TypeConverter with it
- MongoDB - a BSON serializer per ID, registered with one call, as `_id`, property, collection element and dictionary key; an unset Guid or Ulid `_id` gets a value on insert
- Marten - an ID works as document identity without registration
- Refit - an ID works as route parameter, header value, member of a query collection and member of a JSON body, with limits for query parameters
- OpenAPI - an ID has the schema of its raw type, with Microsoft.AspNetCore.OpenApi, NSwag and Swashbuckle
- Dapper - a type handler per ID, registered with one call, for parameters and result columns
- Analyzer - declaration mistakes are reported at compile time
- Zero overhead - same size and allocations as the raw value, verified by tests and benchmarks

## Installation

### NuGet Package Manager

```powershell
Install-Package NetEvolve.Ids
```

### .NET CLI

```bash
dotnet add package NetEvolve.Ids
```

### PackageReference

The package is a development dependency, so `PrivateAssets="all"` keeps it out of the dependencies of your own package.
With central package management, define the version in `Directory.Packages.props`.

```xml
<PackageReference Include="NetEvolve.Ids" PrivateAssets="all" />
```

## Quick Start

Declare an ID as a `partial struct` and put `[Id<T>]` on it, where `T` is the backing type:

```csharp
using System;
using NetEvolve.Ids;

var id = new OrderId(42);
Console.WriteLine(id.Value);

var parsed = OrderId.Parse("42", null);
Console.WriteLine(parsed == id);

var none = OrderId.Empty;
Console.WriteLine(none.IsEmpty);

[Id<int>]
public partial struct OrderId;
```

## Usage

### Generated members

The generator adds the constructor, `Value`, `Empty`, `IsEmpty`, equality and comparison (including the operators),
`ToString`, formatting and parsing (`IParsable<T>`, `ISpanParsable<T>`, `IUtf8SpanParsable<T>`) and explicit conversions
from and to the raw type. A `Guid` or `Ulid` ID also gets `New()`, which creates a time-ordered value
(`Guid.CreateVersion7()` and `Ulid.New()`):

```csharp
using System;
using NetEvolve.Ids;

var customer = CustomerId.New();
var invoice = InvoiceId.New();
Console.WriteLine($"{customer} {invoice}");

[Id<Guid>]
public partial struct CustomerId;

[Id<ByteAether.Ulid.Ulid>]
public partial struct InvoiceId;
```

`ByteAether.Ulid.Ulid` requires a reference to the `ByteAether.Ulid` package in your project.

### Supported backing types

`string`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `System.Guid` and `ByteAether.Ulid.Ulid`.

Custom or user-defined backing types are not supported. Any other type reports
[NEID0010](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0010.md) on the type argument and no code
is generated for the ID:

```csharp expect=NEID0010
using NetEvolve.Ids;

[Id<decimal>]
public partial struct PriceId;
```

### Analyzer rules

Declaration mistakes are reported at compile time:

- [NEID0001](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0001.md) - ID type must be partial
- [NEID0002](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0002.md) - ID type must be a plain struct
- [NEID0003](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0003.md) - ID type must not be generic
- [NEID0004](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0004.md) - Containing type of an ID must be partial
- [NEID0005](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0005.md) - ID attribute must be applied once
- [NEID0006](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0006.md) - ID must not be created without a value
- [NEID0007](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0007.md) - ID type must be public or internal
- [NEID0008](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0008.md) - Integration attribute is redundant
- [NEID0009](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0009.md) - Integration library is not referenced
- [NEID0010](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0010.md) - Backing type is not supported
- [NEID0011](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0011.md) - ID is created inside an EF Core query

### Integrations

The generator detects the integrations of your project and generates the matching code for every ID. The TypeConverter and
Newtonsoft.Json are the exceptions, they are generated only on request, see [TypeConverter](https://github.com/dailydevops/ids/blob/main/src/NetEvolve.Ids/README.md#typeconverter)
and [Newtonsoft.Json](https://github.com/dailydevops/ids/blob/main/src/NetEvolve.Ids/README.md#newtonsoftjson):

| Integration | Detected when the project references | Generated |
|-------------|---------------------------------------|-----------|
| Entity Framework Core | `Microsoft.EntityFrameworkCore` | a nested value converter and `Configure{Assembly}Ids` |
| System.Text.Json | `System.Text.Json` (part of the shared framework) | a nested `JsonConverter`, `Add{Assembly}IdConverters` and, on .NET 9 or later, `Add{Assembly}IdJsonSchemas` |
| TypeConverter | only on request with `IdSupportTypeConverter` (the library is part of the shared framework) | a nested `TypeConverter` |
| OpenAPI | `Microsoft.AspNetCore.OpenApi` | `Add{Assembly}IdSchemas` |
| NSwag | `NJsonSchema` (the schema generator of `NSwag.AspNetCore` and `FastEndpoints.Swagger`) | `Add{Assembly}IdSchemas` for the NJsonSchema settings |
| Swashbuckle | `Swashbuckle.AspNetCore.SwaggerGen` 10 or later (Microsoft.OpenApi 2 or later) | `Add{Assembly}IdSchemas` for `SwaggerGenOptions` |
| Dapper | `Dapper` | a nested `SqlMapper.TypeHandler` and `Add{Assembly}IdTypeHandlers` |
| MessagePack | `MessagePack` 2 or 3 (MessagePack-CSharp) | a nested `IMessagePackFormatter<T>` and `Add{Assembly}IdFormatters` |
| Orleans | `Orleans.Serialization` (`Microsoft.Orleans.Serialization`, part of the Orleans SDK and the server and client packages) | a nested `IFieldCodec<T>` and `IDeepCopier<T>`, registered by a type manifest of the assembly |
| Newtonsoft.Json | only on request with `IdSupportNewtonsoftJson` (the library is referenced transitively by many projects that do not use it) | a nested `JsonConverter`, attached with `[JsonConverter]`, and the nested `TypeConverter` |
| MongoDB | `MongoDB.Bson` (referenced by `MongoDB.Driver`) | a nested `SerializerBase<T>`, for `Guid` and `Ulid` IDs also a nested `IIdGenerator`, and `Add{Assembly}IdBsonSerializers` |

The generator looks for each type in the assembly that defines it, found by its name (`Microsoft.EntityFrameworkCore`,
`System.Text.Json`, `System.ComponentModel.TypeConverter`, `Microsoft.AspNetCore.OpenApi`, `NJsonSchema`, `Swashbuckle.AspNetCore.SwaggerGen`, `Dapper`, `MessagePack`, `Orleans.Serialization`, `Newtonsoft.Json` and `MongoDB.Bson`), and in your own assembly. For
`TypeConverter` the `netstandard` and `System` reference assemblies count as well. A library that ships the same
type under another assembly name, or an assembly that only forwards the type to another one, does not enable the
integration. Request it with an `IdSupport*` attribute in that case.

`{Assembly}` is the assembly name without dots and other special characters, so `MyShop.Data` yields
`ConfigureMyShopDataIds`. The samples below belong to an assembly named `MyShop`.

### Entity Framework Core

`Configure{Assembly}Ids` registers the value converter of every ID as a model convention, so no per-property
`HasConversion` is needed:

```csharp
using Microsoft.EntityFrameworkCore;
using NetEvolve.Ids;

[Id<System.Guid>]
public partial struct OrderId;

public class Order
{
    public OrderId Id { get; set; }
}

public class ShopContext : DbContext
{
    public DbSet<Order> Orders => Set<Order>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.ConfigureMyShopIds();
}
```

The converter maps an ID to its raw value, except `Ulid`: it is stored as 16-byte big-endian binary. The bytes start with
the timestamp, so the binary order in the database is the chronological order.

#### Collections of IDs

A property of type `List<OrderId>`, `OrderId[]`, `IList<OrderId>`, `ICollection<OrderId>`, `IReadOnlyList<OrderId>` or
`IReadOnlyCollection<OrderId>` is mapped like the collection of the raw type: as a primitive collection of the raw
values, so no `PrimitiveCollection(...).ElementType().HasConversion(...)` is needed. The database provider must support
primitive collections.

```csharp
using System.Collections.Generic;
using NetEvolve.Ids;

[Id<System.Guid>]
public partial struct OrderId;

public class Basket
{
    public int Id { get; set; }

    public List<OrderId> Orders { get; set; } = [];
}
```

#### Guid and Ulid ID keys

Like a raw `Guid` key, a `Guid`- or `Ulid`-backed ID key gets a value on add: EF Core calls the `New()` of the ID
(`Guid.CreateVersion7()`, `Ulid.New()`) when the key is unset, so an `Order` created with `new Order()` is saved with a
fresh ID. The value is generated in the client, for every database provider. A `New()` that you declare on the ID
yourself is the one that is called.

This applies to a key that consists of one property and is not also a foreign key. A composite key gets no generated
value (`ValueGenerated.Never`), as with raw `Guid` properties, so set the parts yourself. A foreign key property of an
ID type is not generated either. `int`, `long` and `string` keys are not generated by the client.

An explicit configuration wins. A key with `.ValueGeneratedNever()` (or any other explicit value generation or value
generator) stays as configured. A key with a database default (`HasDefaultValueSql`, `HasDefaultValue`) or computed
column gets no client-side generator, so the database supplies the value:

```csharp
using Microsoft.EntityFrameworkCore;
using NetEvolve.Ids;

[Id<System.Guid>]
public partial struct OrderId;

public class Order
{
    public OrderId Id { get; set; }
}

public class ShopContext : DbContext
{
    public DbSet<Order> Orders => Set<Order>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.ConfigureMyShopIds();

    protected override void OnModelCreating(ModelBuilder builder) =>
        builder.Entity<Order>().Property(o => o.Id).HasDefaultValueSql("NEWSEQUENTIALID()");
}
```

#### Database-generated integer ID keys

`Configure{Assembly}Ids` registers the value converters, and the client-side value generation of `Guid` and `Ulid` keys
described above. It does not make an integer ID database-generated. EF Core does not treat a value-converted key as
database-generated by convention, so an integer ID that is generated by the database (identity, auto-increment)
needs an explicit `.ValueGeneratedOnAdd()` on the key and its converter, for example:

```csharp
using Microsoft.EntityFrameworkCore;
using NetEvolve.Ids;

[Id<int>]
public partial struct OrderId;

public class Order
{
    public OrderId Id { get; set; }
}

public class ShopContext : DbContext
{
    public DbSet<Order> Orders => Set<Order>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.ConfigureMyShopIds();

    protected override void OnModelCreating(ModelBuilder builder) =>
        builder.Entity<Order>().Property(o => o.Id).ValueGeneratedOnAdd();
}
```

Leave the key unset on new entities. After `SaveChanges` it carries the generated value, and foreign keys
of related entities added in the same unit of work are resolved.

##### HiLo and sequences

An `int` or `long` ID key also works with a HiLo sequence or a database sequence. Both are tested against SQL Server and
PostgreSQL.

`UseHiLo` is a provider method (`UseHiLo` of the SQL Server or the Npgsql package). It marks the key as generated on
add by itself, so `.ValueGeneratedOnAdd()` is not needed. EF Core wraps the HiLo generator of the raw type in a
converting generator, which produces the ID. Declare the sequence type to match the key if you name it yourself
(`HasSequence<int>` for an `int` ID); the default is `long`, which fits both:

```cs
protected override void OnModelCreating(ModelBuilder builder) =>
    builder.Entity<Order>().Property(o => o.Id).UseHiLo("OrderIds");
```

A sequence default is the model-wide `HasSequence` plus `HasDefaultValueSql` on the key. `HasDefaultValueSql` makes the
key generated on add, so `.ValueGeneratedOnAdd()` is not needed here either. The SQL differs per provider
(`NEXT VALUE FOR [OrderSeq]` on SQL Server, `nextval('"OrderSeq"')` on PostgreSQL):

```csharp
using Microsoft.EntityFrameworkCore;
using NetEvolve.Ids;

[Id<long>]
public partial struct OrderId;

public class Order
{
    public OrderId Id { get; set; }
}

public class ShopContext : DbContext
{
    public DbSet<Order> Orders => Set<Order>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.ConfigureMyShopIds();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasSequence<long>("OrderSeq");
        builder.Entity<Order>().Property(o => o.Id).HasDefaultValueSql("NEXT VALUE FOR [OrderSeq]");
    }
}
```

As with identity keys, leave the key unset on new entities.

#### Queries

A query by an ID translates to the same SQL as a query by the raw value. Build the ID once and use the variable in the
predicate. Constructing it inside the predicate (`e.Id == new OrderId(value)`) makes EF Core evaluate a constructor call
per query and allocates more. The analyzer reports it as
[NEID0011](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0011.md).

```csharp
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using NetEvolve.Ids;

[Id<int>]
public partial struct OrderId;

public class Order
{
    public OrderId Id { get; set; }
}

public class ShopContext : DbContext
{
    public DbSet<Order> Orders => Set<Order>();
}

public static class OrderQueries
{
    public static Task<Order> GetAsync(ShopContext context, int value)
    {
        var id = new OrderId(value);
        return context.Orders.SingleAsync(o => o.Id == id);
    }
}
```

### System.Text.Json

An ID is written and read as its raw value. Its converter is attached with a `JsonConverter` attribute, so
`JsonSerializer` picks it up without any registration:

```csharp
using System.Text.Json;
using NetEvolve.Ids;

var json = JsonSerializer.Serialize(new OrderId(42));
var id = JsonSerializer.Deserialize<OrderId>(json);

[Id<int>]
public partial struct OrderId;
```

The serializer generator of a `JsonSerializerContext` does not see attributes added by another generator.
For that case `Add{Assembly}IdConverters` registers the converter of every ID on the options:

```csharp
using System.Text.Json;
using NetEvolve.Ids;

var options = new JsonSerializerOptions().AddMyShopIdConverters();
var json = JsonSerializer.Serialize(new OrderId(42), options);

[Id<int>]
public partial struct OrderId;
```

`JsonSchemaExporter` (.NET 9 or later) cannot see into a converter and describes an ID as any value (`true`).
`Add{Assembly}IdJsonSchemas` returns `JsonSchemaExporterOptions` that give every ID the schema of its raw type, in
properties, collections, dictionary values and as a root type. A nullable ID property has the schema of the nullable raw
type, for example `{"type":["integer","null"]}`. The schema follows the `NumberHandling` of the serializer options like the
schema of the raw type does. The exporter has no schema for a `ByteAether.Ulid.Ulid`, so a ULID ID is
`{"type":"string"}`. A `TransformSchemaNode` you already set on the options is kept and runs after the schema of the ID is set:

```csharp
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
using NetEvolve.Ids;

var exporter = new JsonSchemaExporterOptions
{
    TransformSchemaNode = (context, schema) => schema,
}.AddMyShopIdJsonSchemas();
var schema = JsonSerializerOptions.Default.GetJsonSchemaAsNode(typeof(Order), exporter);

public sealed record Order(OrderId Id, OrderId? Parent, LineId[] Lines);

[Id<int>]
public partial struct OrderId;

[Id<System.Guid>]
public partial struct LineId;
```

### TypeConverter

An ID gets a `TypeConverter` that converts from and to `string` and the raw type only when you ask for it with
`[assembly: IdSupportTypeConverter]` (all IDs) or `[IdSupportTypeConverter]` on a single ID. Without the attribute no
converter is generated, even though `System.ComponentModel.TypeConverter` is referenced by practically every project:
the converter costs build time for every ID, see [Build cost](https://github.com/dailydevops/ids/blob/main/src/NetEvolve.Ids/README.md#build-cost). Ask for it when something reads IDs through
`TypeDescriptor`:

| Scenario | Needs the opt-in |
|----------|------------------|
| Configuration binding (`IConfiguration.Get<T>()`, `Bind`, options binding) of an ID property | yes |
| Windows Forms and WPF (property grid, data binding, XAML attribute values) | yes |
| Other libraries that call `TypeDescriptor.GetConverter` | yes |
| Minimal API route and query binding | no, uses `TryParse` |
| MVC model binding of route and query values | no, the existing integration tests bind without it on .NET 10 |
| System.Text.Json | no, has its own converter |

Only the configuration, MVC and Minimal API rows are covered by tests of this repository; the other rows describe how
those libraries are documented to work.

```csharp
using System.ComponentModel;
using NetEvolve.Ids;

[assembly: IdSupportTypeConverter]

var converter = TypeDescriptor.GetConverter(typeof(OrderId));
var id = (OrderId?)converter.ConvertFromString("42");

[Id<int>]
public partial struct OrderId;
```

### Newtonsoft.Json

An ID gets a `Newtonsoft.Json.JsonConverter` only when you ask for it with `[assembly: IdSupportNewtonsoftJson]` (all IDs) or
`[IdSupportNewtonsoftJson]` on a single ID. Without the attribute nothing is generated, also when Newtonsoft.Json is referenced:
many projects reference it transitively without using it, and a converter and an attribute on every ID would only cost build time.
The converter is nested in the ID and attached with `[JsonConverter]`, so no registration is needed. It writes the raw value
(`42` for an `int` ID, the text for a `Guid`, `string` and `Ulid` ID) and reads it back. One attribute is enough, also for a
`Dictionary<OrderId, T>`: Newtonsoft.Json never asks a `JsonConverter` for a dictionary key and reads it through a `TypeConverter`
only, so `[IdSupportNewtonsoftJson]` generates the [TypeConverter](https://github.com/dailydevops/ids/blob/main/src/NetEvolve.Ids/README.md#typeconverter)
of the ID as well, exactly as `[IdSupportTypeConverter]` does. That adds a second generated type per ID and its
[build cost](https://github.com/dailydevops/ids/blob/main/src/NetEvolve.Ids/README.md#build-cost). Together with `[IdSupportTypeConverter]` it is generated once.
For properties and collection elements the `JsonConverter` takes precedence, so the raw value is written, not the string of the TypeConverter:

```csharp
using Newtonsoft.Json;
using NetEvolve.Ids;

var json = JsonConvert.SerializeObject(new Order { Id = new OrderId(42) }); // {"Id":42}
var order = JsonConvert.DeserializeObject<Order>(json)!;

[Id<int>]
[IdSupportNewtonsoftJson]
public partial struct OrderId;

public class Order
{
    public OrderId Id { get; set; }
}
```

What Newtonsoft.Json does without this converter, measured with Newtonsoft.Json 13.0.4 on .NET 10 (`int` and `Guid` IDs):

| Setup | Written | Read back | Dictionary key |
|-------|---------|-----------|----------------|
| No converter, no TypeConverter | an object, `{"Value":7,"IsEmpty":false}` | works from that object | written as `7`, reading fails with `JsonSerializationException` |
| `[IdSupportTypeConverter]` only | a JSON string, also for an `int` ID (`"7"`) | works | written and read |
| `[IdSupportNewtonsoftJson]` | the raw value (`7` for an `int` ID) | works, a number or a string of a number | written as `7` and read |

- A JSON `null` is not a valid ID: reading it into a non-nullable ID throws a `JsonSerializationException`, as a property, a
  collection element and at the top level. A nullable ID maps `null` to `null`, and `null` is written for a nullable ID without a value.
- The TypeConverter is generated only when its library is known to the compiler (`System.ComponentModel.TypeConverter`, `netstandard`
  or `System`). Without it only the `JsonConverter` is generated, and a `Dictionary<OrderId, T>` cannot be read. Without a reference to
  Newtonsoft.Json nothing is generated for the attribute, the TypeConverter included.
- The converter API of Newtonsoft.Json is based on `object`, so an ID is boxed on this path, and Newtonsoft.Json is not compatible
  with Native AOT. The zero-overhead and Native AOT goals of the other integrations do not apply here. The converter is not
  tested with Native AOT.
- A `Ulid` ID is written as the text of the `Ulid`, because Newtonsoft.Json has no notion of a `Ulid`.
- An ID that has a `[JsonConverter]` attribute of Newtonsoft.Json of its own gets no second attribute. A nested type named
  `NewtonsoftJsonConverter` that you declare replaces the generated converter.
- Tested with Newtonsoft.Json 13.0.4. The attribute without a reference to Newtonsoft.Json is reported as
  [NEID0009](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0009.md).

### OpenAPI

The OpenAPI document of an API that uses IDs equals the document of the same API with raw types: an ID has the schema of
its raw type, in properties, parameters, collections and dictionaries, and it does not appear as a component schema of its
own. `Add{Assembly}IdSchemas` registers this on `Microsoft.AspNetCore.OpenApi`:

```csharp
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using NetEvolve.Ids;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi(options => options.AddMyShopIdSchemas());

var app = builder.Build();
app.MapOpenApi();
app.MapGet("/orders/{id}", (OrderId id) => id.Value);
app.Run();

[Id<int>]
public partial struct OrderId;
```

### NSwag

NSwag describes every ID as `{"type":"string"}` unless it is told otherwise. `Add{Assembly}IdSchemas` registers a type mapper
of NJsonSchema for every ID and its `Nullable` form, so an ID has the schema of its raw type (`integer`/`int32`,
`string`/`uuid`, ...), in properties, parameters, nullable IDs and collections, as in the document of the same API with raw
types. It extends `JsonSchemaGeneratorSettings`, which NSwag exposes as `SchemaSettings`:

```csharp
using NetEvolve.Ids;
using NSwag.Generation;

var settings = new OpenApiDocumentGeneratorSettings();
settings.SchemaSettings.AddMyShopIdSchemas();

[Id<int>]
public partial struct OrderId;
```

With `NSwag.AspNetCore` this is `services.AddOpenApiDocument(settings => settings.SchemaSettings.AddMyShopIdSchemas())`.

`FastEndpoints.Swagger` passes the same settings through `SwaggerDocument(options => options.DocumentSettings = settings => ...)`;
call `settings.SchemaSettings.AddMyShopIdSchemas()` there. The mapping is registered with static calls, but NJsonSchema itself
builds the schemas by reflection and is not trimming or Native AOT compatible. The parity with raw types is verified for `int`,
`long`, `Guid` and `string` IDs; `Ulid` IDs are not covered.

### Swashbuckle

Swashbuckle describes every ID as an object with its members unless it is told otherwise. `Add{Assembly}IdSchemas` maps every
ID and its `Nullable` form with `MapType` to the schema of its raw type (`integer`/`int32`, `string`/`uuid`, ...) and corrects
the type of route parameters, so the document of an API that uses IDs equals the document of the same API with raw types for
properties, parameters (route, query and header), nullable IDs, arrays, lists, sets and the values of dictionaries. An ID is
never a component schema of its own. It extends `SwaggerGenOptions`:

```csharp
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using NetEvolve.Ids;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options => options.AddMyShopIdSchemas());

var app = builder.Build();
app.UseSwagger();
app.MapGet("/orders/{id}", (OrderId id) => id.Value);
app.Run();

[Id<int>]
public partial struct OrderId;
```

Swashbuckle.AspNetCore 10 and later (Microsoft.OpenApi 2 and later) is supported. With version 9 or older (Microsoft.OpenApi 1) the
generator emits nothing and reports nothing, so such a project keeps compiling and gets no mapping. A project that requests the
integration with `IdSupportSwashbuckle` there gets [NEID0009](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0009.md),
like a project without the library.

Limits, where `MapType` and the parameter correction do not reach, and the document differs from the one with raw types:

- A string ID is not marked `nullable: true` as a property, a raw `string` property is, because Swashbuckle does not read
  nullable reference types by default. Every other schema of a string ID equals the one of `string`.
- A `Ulid` ID is described as `string`, which is what its JSON converter writes. A raw `Ulid` is an object with the members of the
  struct in Swashbuckle, so there is no raw schema to equal.
- Dictionary keys are not mapped. Swashbuckle describes only the values of a dictionary, so the document shows no key at all.
- Everything else that does not go through `SwaggerGenOptions.MapType`, for example a schema that another filter or a
  polymorphism setting builds, is not touched.

The parity with raw types is verified with a document test for `int`, `long`, `Guid` and `string` IDs, and with the schema generator
for every other backing type except `Ulid`. The registration is static (no reflection), but Swashbuckle itself builds the schemas by
reflection and is not trimming or Native AOT compatible; use the OpenAPI integration for Native AOT.

### Dapper

Dapper maps a value with a type handler only, it uses neither `TypeConverter` nor `IParsable`. The generator emits a nested
`DapperTypeHandler` for every ID and one `Add{Assembly}IdTypeHandlers()` method that registers all of them. Call it once at
startup, Dapper keeps the handlers for the whole process:

```csharp
using System.Data;
using Dapper;
using NetEvolve.Ids;

IdDapperTypeHandlerRegistration.AddMyShopIdTypeHandlers();

public static class Orders
{
    public static OrderId Load(IDbConnection connection, OrderId id) =>
        connection.QuerySingle<OrderId>("SELECT id FROM orders WHERE id = @id", new { id });
}

[Id<int>]
public partial struct OrderId;
```

An ID is written as a parameter of the database type of its raw value (`DbType.Int32` for `int`, `DbType.Guid` for `Guid`, and so
on). A `Ulid` ID is stored as the 16 bytes of its ULID in big-endian order, like the Entity Framework Core converter does, so the
binary order is the chronological order. A result column is read as the raw value, and as the values databases return instead of
it: any integer type, `decimal` and `string` for an integer ID (MSSQL returns `SCOPE_IDENTITY()` as `decimal`, for example), a
`string` or `byte[]` for a `Guid` ID, and `byte[]` or `string` for a `Ulid` ID. A value that does not fit, for example 300 for a `byte` ID, throws an
`OverflowException`. The `string` of a number is parsed with the invariant culture.

`NULL` is `null` for a nullable ID, as a parameter, as the property of a row and read on its own
(`QuerySingle<OrderId?>`, `Query<OrderId?>`, `ExecuteScalar<OrderId?>`); a string ID is never turned into an empty ID. Reading
`NULL` as the non-nullable ID fails with a `DataException` that wraps an `InvalidCastException`.

Limits:

- Dapper hands values over as `object`, so the raw value is boxed on this path. The zero-overhead guarantee of the ID does not
  hold for Dapper, which is inherent to its handler API.
- Collections of IDs cannot be a parameter. `WHERE Id IN @ids` with an array or list of IDs throws an `InvalidOperationException`,
  because Dapper expands the collection without asking the type handlers (the same limit as in other strongly typed ID libraries).
  Pass the raw values instead: `new { ids = ids.Select(id => id.Value) }`.
- Dapper builds its mapping with reflection emit and is not trimming or Native AOT compatible. Whether Dapper.AOT honours custom type
  handlers is not verified, so the handlers are not tested with it.
- The tests run against SQLite. The type of the column, the database type of the parameter and the conversion of widened values are
  covered, the behavior of a specific database driver is not.

### MessagePack

An ID is written and read as its raw value. The bytes equal the bytes of the raw value, and the ID allocates no more than the
raw value, as a property, a top-level value, a collection element and a dictionary key. The formatter is nested in the ID and attached with
a `MessagePackFormatter` attribute, so the standard resolver picks it up without any registration (MessagePack-CSharp 2 and 3):

```csharp
using MessagePack;
using NetEvolve.Ids;

var bytes = MessagePackSerializer.Serialize(new OrderId(42));
var id = MessagePackSerializer.Deserialize<OrderId>(bytes);

[Id<int>]
public partial struct OrderId;
```

A resolver that does not look up the attribute does not find the formatter. This is the case for the source-generated resolver
of MessagePack 3 (`[GeneratedMessagePackResolver]`): its generator does not see the formatter or the attribute of another
generator, and it asks the resolver of the options for the formatter of every ID it meets. `Add{Assembly}IdFormatters`
returns new options (they are immutable) that know the formatter of every ID and fall back to the resolver you gave. Use it with a
source-generated resolver, with a composite resolver without the standard ones, and for Native AOT:

```csharp
using MessagePack;
using MessagePack.Resolvers;
using NetEvolve.Ids;

var options = MessagePackSerializerOptions
    .Standard.WithResolver(CompositeResolver.Create(OrderResolver.Instance, BuiltinResolver.Instance))
    .AddMyShopIdFormatters();
var bytes = MessagePackSerializer.Serialize(new Order { Id = new OrderId(42) }, options);

[MessagePackObject]
public partial class Order
{
    [Key(0)]
    public OrderId Id { get; set; }
}

[GeneratedMessagePackResolver]
public partial class OrderResolver { }

[Id<int>]
public partial struct OrderId;
```

- Integer IDs use the writer and reader methods of their raw type. A `Guid` ID delegates to the formatter of `Guid` from the
  resolver of the options, so it writes what a raw `Guid` writes under the same options.
- MessagePack has no formatter for `ByteAether.Ulid.Ulid`. A raw `Ulid` fails with `FormatterNotRegisteredException` and so does a `Ulid` ID:
  its formatter delegates to the formatter of `Ulid` from the resolver and adds no storage format of its own. Register a formatter for
  `Ulid` in your resolver and the IDs use it, with the same bytes as the raw value.
- A nil is not a valid ID: reading it into a non-nullable ID throws a `MessagePackSerializationException`, for a `string` ID
  too, where a raw `string` would read `null`. A nullable ID (`OrderId?`) reads a nil as `null`.
- An ID that has a `[MessagePackFormatter]` attribute of its own gets nothing generated and is left out of
  `Add{Assembly}IdFormatters`. A nested type named `MessagePackFormatter` that you declare replaces the generated formatter.
- Tested with MessagePack 2.5.307 and 3.1.12: both find the formatter through the attribute and through `Add{Assembly}IdFormatters`.
  Native AOT was verified with 3.1.12, its source-generated resolver and `Add{Assembly}IdFormatters`; MessagePack itself reports trim
  and AOT warnings there, the generated code reports none. AOT with MessagePack 2 was not tested.


### Orleans

An ID is written and read with the codec of its raw value. Where the declared type is the ID or the raw type, the bytes equal the
bytes of the raw value, and an ID works as grain argument and result, as member of a `[GenerateSerializer]` type, as collection
element and as dictionary key. The generator nests a field codec (`OrleansCodec`) and a deep copier (`OrleansCopier`, an ID is immutable,
so the copy is the value itself) in the ID. The codec asks the Orleans serializer for the codec of the raw type, so everything the
serializer knows about the raw type applies to the ID:

```csharp
using NetEvolve.Ids;
using Orleans;

[Id<int>]
public readonly partial struct OrderId;

[GenerateSerializer]
public sealed class Order
{
    [Id(0)]
    public OrderId Id { get; set; }

    [Id(1)]
    public List<OrderId> Lines { get; set; } = [];
}

public interface IOrderGrain : IGrainWithIntegerKey
{
    Task<Order> Get(OrderId id);
}
```

The source generator of Orleans does not see the codec or the attribute that another generator emits, so `[RegisterSerializer]` on a
generated type would never be picked up. The generator registers the codecs and copiers of all IDs with one type manifest provider
instead, an assembly-level `TypeManifestProvider`, the mechanism Orleans uses for the types it generates itself. Nothing needs to be
called in a silo or a client: they find the manifest with the assembly. A serializer without a silo finds it too:

```csharp
using Microsoft.Extensions.DependencyInjection;
using NetEvolve.Ids;
using Orleans.Serialization;

public static class OrderSerialization
{
    public static byte[] Write(OrderId id)
    {
        using var services = new ServiceCollection().AddSerializer().BuildServiceProvider();
        return services.GetRequiredService<Serializer<OrderId>>().SerializeToArray(id);
    }
}

[Id<int>]
public readonly partial struct OrderId;
```

- A `Ulid` has no codec in Orleans. A raw `Ulid` fails with `CodecNotFoundException` and so does a `Ulid` ID: its codec delegates to the codec
  of `Ulid` and adds no storage format of its own. Register a codec for `Ulid` with the serializer
  (an `IFieldCodec<Ulid>` added to the `Serializers` of the `TypeManifestOptions`, for example with `ISerializerBuilder.Configure`)
  and the IDs use it, with the same bytes as the raw value.
- The ID is written as its raw value in every position, so a member declared as `object` or as an interface that holds an ID is read back as the
  raw value, not as the ID. Orleans writes the type of any other struct there. Declare the member with the ID type.
- Orleans writes `byte[]` as a block of bytes, so an array of `byte` IDs does not have the bytes of a `byte[]`. It still round-trips.
- An ID of a `string` backing type refuses a `null` that a raw `string` would carry: reading it throws an `ArgumentNullException`.
- An ID with `[GenerateSerializer]` gets nothing generated and is left out of the manifest, because the generator of Orleans writes a codec
  for it and a second one would be ambiguous. That codec writes the members that carry `[Id]`, and an ID has none: the value is not carried
  (it reads back as the default). Leave the attribute off an ID. A nested type named `OrleansCodec` or `OrleansCopier` that you declare replaces the generated one and is registered like it.
- Tested with Orleans 10.4.2 in a silo and a client in one process, with grain calls through the gateway (arguments, results, a
  `[GenerateSerializer]` type, an array and a dictionary of IDs), and with a plain serializer. The generated code also builds without warnings and
  round-trips with Orleans 9.2.1, 8.2.0 and 7.2.7. IDs in a referenced library and in the application are both found. A serializer without a silo finds the manifest by itself since Orleans 9; with 7 and 8
  add the assembly with `AddAssembly(typeof(OrderId).Assembly)`. Native AOT was not verified.

### MongoDB

The MongoDB driver ignores `System.Text.Json` converters and `TypeConverter`, so an ID needs a BSON serializer. The generator emits a
nested `MongoDbSerializer` for every ID and one `Add{Assembly}IdBsonSerializers()` method that registers all of them with
`BsonSerializer.TryRegisterSerializer`. Call it once at startup, before the first collection is used, because the driver keeps the
registry for the whole process. The serializer delegates to the serializer that is registered for the raw type, so the stored BSON
equals the BSON of the raw value. It does not look that serializer up before it is used, so the application stays free to register one
for the raw type before or after the call:

```csharp
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using NetEvolve.Ids;

// The application chooses how a Guid is stored: the ID follows the Guid, a raw Guid fails without this line too.
BsonSerializer.RegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));
IdMongoDbSerializerRegistration.AddMyShopIdBsonSerializers();

var bson = new Order { Id = OrderId.New(), CustomerId = new CustomerId(7) }.ToBson();

public sealed class Order
{
    public OrderId Id { get; set; }

    public CustomerId CustomerId { get; set; }
}

[Id<System.Guid>]
public partial struct OrderId;

[Id<int>]
public partial struct CustomerId;
```

Use the collection as usual, for example `database.GetCollection<Order>("orders")`; `Order.Id` is the `_id`.

How each backing type is stored:

| Backing type | Stored as |
|--------------|-----------|
| `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `string` | what the driver stores for the raw type |
| `Guid` | what the driver stores for a raw `Guid`: with the standard representation binary data of the subtype 4. The generator fixes no `GuidRepresentation`; without a registration the ID fails like a raw `Guid` does ("GuidSerializer cannot serialize a Guid when GuidRepresentation is Unspecified") |
| `Ulid` | binary data of the subtype 0 with the 16 bytes of the ULID, big-endian and starting with the timestamp, as in the Entity Framework Core converter and the Dapper type handler, so the binary order is the chronological order. The driver knows no `Ulid`, so no registration of your own is needed |

An unset `_id` gets a value on insert. For every `Guid` and `Ulid` ID the generator emits a nested `MongoDbIdGenerator` (an
`IIdGenerator` that calls `New()`) and the registration adds it with `BsonSerializer.RegisterIdGenerator`, which the driver consults for
a class that has the ID as `_id`. No other backing type gets a generator. The registration keeps a generator your application
registered for the ID before it, and a generator you register afterwards, set on the class map (`SetIdGenerator`) or named in
`[BsonId(IdGenerator = ...)]` replaces it. The driver reads the generators when it builds the class map of a document, so a
class map that exists already does not see a generator registered later: call the registration first.

What the driver does without the serializers (MongoDB.Driver 3.14.1, measured with the generated IDs): an `int` or `string` ID is
stored as a nested document, `{ "_id" : { "Value" : 42 } }`, and reads back; a `Guid` ID fails like the raw `Guid` ("GuidRepresentation
is Unspecified"); a `Ulid` ID is stored as an empty document, `{ "_id" : { "Value" : { } } }`, which is data loss, and cannot be
read back (`FormatException`: no matching creator found). A raw `Ulid` is stored as `{ }` too.

Queries translate like the raw value. `Where(x => x.Id == id)` and `Where(x => ids.Contains(x.Id))` produce the same `$match` stage
(`{ "_id" : ... }` and `$in`) as the same query with the raw value, for every backing type (a `Ulid` ID like a `byte[]`).

Limits:

- A dictionary follows its key type. The driver stores a dictionary as a BSON document only when the keys are strings, so
  `Dictionary<OrderId, T>` of a `string` ID is a document, and every other ID, like its raw type, fails with "When using
  DictionaryRepresentation.Document key values must serialize as strings". Declare the property with
  `[BsonDictionaryOptions(DictionaryRepresentation.ArrayOfDocuments)]`, which stores a list of `{ k, v }` documents.
- The member attribute `[BsonGuidRepresentation]` on a property of a `Guid` ID fails with a `NotSupportedException`, because the
  serializer of the ID is not configurable through the attribute, while a raw `Guid` accepts it. Register a `GuidSerializer` for the
  whole application instead.
- `uint` and `ulong` IDs have the range the driver stores: `uint` up to `int.MaxValue` and `ulong` up to `long.MaxValue`; a larger value
  fails with an overflow, also for the raw type.
- A string ID refuses `null`. A `default` ID of a string is stored as `null` and cannot be read back (`FormatException`, the driver
  reports the `ArgumentNullException` of the constructor); a nullable string ID reads `null` as `null`.
- A `Ulid` is read from binary data only, text is refused.
- An ID with `[BsonSerializer]` of its own gets no serializer and is left out of the registration, because the registration would
  override the attribute (its generator is still registered). A nested type named `MongoDbSerializer` or `MongoDbIdGenerator` that you declare
  replaces the generated one and is registered like it.
- The driver uses reflection and expression trees and its assemblies carry no trimming or Native AOT annotations; Native AOT is not
  verified and not tested. The generated serializer itself uses no reflection.
- Tested with MongoDB.Driver 3.14.1: the serializers through BSON without a server, the translation of queries without a server, and
  insert, find and read against MongoDB 8.0 in a container.

### FastEndpoints

FastEndpoints binds a single ID from the route, the query string and the JSON body without any registration. It binds a
collection from the query string, for example `?ids=1&ids=2`, by reading the values as a JSON array of strings with
`System.Text.Json`. The converter of an integer-backed ID reads a number from a string under
`JsonNumberHandling.AllowReadingFromString`, exactly like the raw type, so `List<LineId>`, `LineId[]` and
`IEnumerable<LineId>` bind like `List<int>`. The following reads such a value:

```csharp
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using NetEvolve.Ids;

var options = new JsonSerializerOptions { NumberHandling = JsonNumberHandling.AllowReadingFromString };
var ids = JsonSerializer.Deserialize<List<LineId>>("[\"1\",\"2\"]", options);

[Id<int>]
public partial struct LineId;
```

### Marten

Marten needs no integration and no registration. A generated ID is a public struct with a public constructor that takes
the raw value and a public `Value` getter, which is the shape Marten accepts as document identity for `int`, `long`,
`Guid` and `string` IDs, and the second public property `IsEmpty` does not disturb it. The integration tests store,
load by ID and query by ID against PostgreSQL in a container for all four backing types. Marten assigns an unset
identity the same way as for the raw type: `int` and `long` IDs through HiLo, `Guid` IDs as a new `Guid`. A `string`
ID is never assigned, so set it before you store the document. The ID and the document must be public:

```cs
using Marten;
using NetEvolve.Ids;

using var store = DocumentStore.For("Host=localhost;Database=shop;Username=shop;Password=<password>");
await using var session = store.LightweightSession();

var order = new Order { Name = "first" };
session.Store(order); // order.Id is assigned by Marten
await session.SaveChangesAsync();

var loaded = await session.LoadAsync<Order>(order.Id);
var found = await session.Query<Order>().SingleAsync(x => x.Id == order.Id);

[Id<int>]
public readonly partial struct OrderId;

public sealed class Order
{
    public OrderId Id { get; set; }

    public string Name { get; set; } = string.Empty;
}
```

### Refit

Refit needs no integration and no registration for most places an ID appears. The integration tests run a Refit 17 client
(`RestService.For` with the `Refit.Reflection` package) against an in-memory handler for `int`, `long`, `Guid`, `Ulid`
and `string` IDs and check the request that Refit sends:

| Place | Result |
|-------|--------|
| Route parameter, `[Get("/items/{id}")]` | works, the raw value is in the path |
| Header value, `[Header("X-Item-Id")]` | works, the raw value is the header value |
| Query collection, `IEnumerable<TId>` with `CollectionFormat.Multi` or `CollectionFormat.Csv` | works, `ids=1&ids=2` and `ids=1%2C2` |
| Member of a System.Text.Json request or response body | works, the ID is written and read as its raw value |
| Query parameter, `Task Get(TId id)` | **not sent**, the request has no `id` entry |
| Property of a query object, `[Query] Filter filter` | **not sent**, the other properties of the object are |
| `[Query(Format = "N")]` on an ID | **not sent**, like any query parameter |

The Refit source generator builds the query string while your project compiles. It cannot see the members that this
generator adds to an ID, so it finds nothing to send for the ID and leaves it out without a warning. For a handwritten struct with the same members
the generator emits one query entry per property, `Value=...&IsEmpty=...`, which is not the raw value either. Until that is resolved,
pass the raw value for a query parameter, for example `id.Value`, or send the ID in the route, a header or a collection:

```csharp
using System.Collections.Generic;
using System.Threading.Tasks;
using NetEvolve.Ids;
using Refit;

public interface IOrderApi
{
    [Get("/orders/{id}")]
    Task<Order> GetAsync(OrderId id);

    [Get("/orders")]
    Task<Order[]> ListAsync([Query(CollectionFormat.Multi)] IEnumerable<OrderId> ids);

    [Get("/orders")]
    Task<Order[]> ByNumberAsync(int number); // pass id.Value, an ID as parameter is not sent
}

public sealed record Order(OrderId Id, string Name);

[Id<int>]
public readonly partial struct OrderId;
```

A client created with `RestService.ForGenerated`, which does not use reflection, was observed to reject a collection of IDs
with a `NotSupportedException` and to need System.Text.Json type metadata for a body.

## Build cost

The cost of an ID at build time is mostly the C# compiler binding and emitting the generated code, not the generator.
Each integration adds one source file per ID, so the cost grows linearly with the number of IDs. The TypeConverter and the
Newtonsoft.Json converter are therefore opt-in (the latter generates the TypeConverter too), and `[assembly: IdAutoGeneration(false)]` with targeted `IdSupport*` attributes (see
[Configuration](https://github.com/dailydevops/ids/blob/main/src/NetEvolve.Ids/README.md#configuration)) switches off every other integration you do not use. The measured cost of the
TypeConverter output is in [docs/benchmarks.md](https://github.com/dailydevops/ids/blob/main/docs/benchmarks.md#build-cost-buildcostbenchmarks).

## Configuration

By default the generator creates every integration it detects, except the opt-in TypeConverter and Newtonsoft.Json
(`[assembly: IdAutoGeneration(true)]`).
To opt out, switch the automation off for the assembly and request the integrations explicitly with the `IdSupport*`
attributes: `IdSupportEntityFramework`, `IdSupportSystemTextJson`, `IdSupportTypeConverter`, `IdSupportOpenApi`, `IdSupportNSwag`, `IdSupportSwashbuckle`, `IdSupportDapper`, `IdSupportMessagePack`, `IdSupportOrleans`, `IdSupportNewtonsoftJson` and `IdSupportMongoDb`.
On an assembly the attribute applies to all IDs, on a single ID only to that ID:

```csharp
using NetEvolve.Ids;

[assembly: IdAutoGeneration(false)]
[assembly: IdSupportSystemTextJson]

[Id<int>]
[IdSupportEntityFramework]
public partial struct OrderId;

[Id<int>]
public partial struct LineId;
```

Here both IDs get a System.Text.Json converter, but only `OrderId` gets Entity Framework Core support.
An `IdSupport*` attribute that is redundant is reported as
[NEID0008](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0008.md), one whose library is not
referenced as [NEID0009](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0009.md).

## Requirements

- .NET SDK 10.0 or higher (C# compiler 5.0 or higher)
- Tested with projects targeting .NET 10.0 and .NET 11.0
- Optional: `ByteAether.Ulid` for `Ulid` IDs, `Microsoft.EntityFrameworkCore` and `Microsoft.AspNetCore.OpenApi`, `NSwag.AspNetCore`, `Swashbuckle.AspNetCore` (10 or later), `Dapper`, `MessagePack` (2 or 3), `Orleans` (7 or later), `Newtonsoft.Json` and `MongoDB.Driver` (3 or later) for
  their integrations

## Documentation

For complete documentation, please visit the [official documentation](https://github.com/dailydevops/ids/blob/main/README.md).
Benchmark results are in [docs/benchmarks.md](https://github.com/dailydevops/ids/blob/main/docs/benchmarks.md).

## Contributing

Contributions are welcome! Please read the [Contributing Guidelines](https://github.com/dailydevops/ids/blob/main/CONTRIBUTING.md) before submitting a pull request.

## Support

- **Issues**: Report bugs or request features on [GitHub Issues](https://github.com/dailydevops/ids/issues)
- **Documentation**: Read the full documentation at [https://github.com/dailydevops/ids](https://github.com/dailydevops/ids)

## License

This project is licensed under the MIT License - see the [LICENSE](https://github.com/dailydevops/ids/blob/main/LICENSE) file for details.

---

> [!NOTE]
> **Made with ❤️ by the NetEvolve Team**
> Visit us at [https://www.daily-devops.net](https://www.daily-devops.net) for more information about our services and solutions.
