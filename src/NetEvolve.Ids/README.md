# NetEvolve.Ids

[![NuGet Version](https://img.shields.io/nuget/v/NetEvolve.Ids.svg)](https://www.nuget.org/packages/NetEvolve.Ids/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/NetEvolve.Ids.svg)](https://www.nuget.org/packages/NetEvolve.Ids/)
[![License](https://img.shields.io/github/license/dailydevops/ids.svg)](https://github.com/dailydevops/ids/blob/main/LICENSE)

Source generator for strongly typed IDs with low overhead compared to the raw value. An ID is a `readonly partial struct`
that wraps one raw value, so an `OrderId` can no longer be mixed up with a `CustomerId`. The package ships as a Roslyn
component only and adds no runtime dependency to the consuming project.

## Features

- Generated members - constructor, `Value`, `Empty`, `IsEmpty`, equality, comparison, formatting, parsing and conversions
- Time-ordered IDs - `New()` for `Guid` and `Ulid` IDs
- Normalization and validation - a `NormalizeInput` and a `Validate` method in the ID, run where a value enters
- Entity Framework Core - value converters registered for every ID with one call
- System.Text.Json - IDs are written and read as their raw value
- MessagePack - IDs are written and read as their raw value, as property, collection element and dictionary key
- Orleans - IDs are written and read with the codec of their raw value, as grain argument, member of a `[GenerateSerializer]` type, collection element and dictionary key
- TypeConverter - opt-in with `[IdSupportTypeConverter]`, for configuration binding and other `TypeDescriptor` consumers
- Newtonsoft.Json - opt-in with `[IdSupportNewtonsoftJson]`, IDs are written and read as their raw value, as property, collection element and dictionary key; brings the TypeConverter with it
- Serilog - IDs are destructured as their raw value (`{@Order}`), registered with one call
- Marten - an ID works as document identity without registration
- Refit - an ID works as route parameter, header value, member of a query collection and member of a JSON body; as query parameter with `: IFormattable` on the ID, which the analyzer asks for
- OpenAPI - an ID has the schema of its raw type, with Microsoft.AspNetCore.OpenApi, NSwag and Swashbuckle
- Dapper - a type handler per ID, registered with one call, for parameters and result columns
- Layered solutions - the project that references an integration library requests it for the IDs of a referenced project with `[assembly: IdSupportEntityFramework<T>]` and its siblings
- Analyzer - declaration mistakes are reported at compile time, several with a code fix
- Low overhead - same size as the raw value and no additional allocations for the core operations, verified by tests and benchmarks; measured exceptions are documented in [benchmarks](https://github.com/dailydevops/ids/blob/main/docs/benchmarks.md)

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
(`Guid.CreateVersion7()` on .NET 9 or later, `Guid.NewGuid()` on .NET 8; `Ulid.New()`).
To get the .NET 8 behavior (`Guid.NewGuid()`, UUID v4) on every target framework, set
`[assembly: IdGuidGeneration(IdGuidKind.Version4)]`; `IdGuidKind.Auto` is the default and does not affect `Ulid` IDs:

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

`ByteAether.Ulid.Ulid` requires a reference to the `ByteAether.Ulid` package (1.0.0 or later) in your project.

The default instance of a `string` ID has no value: `Value` is `null` for it, so check `IsEmpty`. Integrations write `null` for it
(JSON `null`, MessagePack nil, SQL `NULL`).

### Your own members

Declare a member in the `partial struct` and the generator does not emit its own version; yours is the one that runs.
Everything you do not declare is still generated:

```csharp
using System;
using NetEvolve.Ids;

var id = new OrderId(42);
Console.WriteLine(id);
Console.WriteLine(id.IsLarge);

[Id<int>]
public partial struct OrderId
{
    public override string ToString() => $"ORD-{Value}";

    public bool IsLarge => Value > 1000;
}
```

| Member kind | Matched by | Example |
| --- | --- | --- |
| Method, constructor, operator | name and parameter types | `ToString()`, `Equals(OrderId)`, `OrderId(int)` |
| Conversion operator | parameter and return type | `explicit operator int(OrderId)` |
| Field, property, nested type | name | `Value`, `IsEmpty`, `SystemTextJsonConverter` |

- A different signature is an overload and is added next to the generated member.
- Any generated member of the struct can be replaced, including the nested converter types of the integrations
  (`SystemTextJsonConverter`, `TypeConverter`, `NewtonsoftJsonConverter`, `MessagePackFormatter`,
  `EfCoreValueConverter`, `DapperTypeHandler`, `OrleansCodec`, `OrleansCopier`).
- A `[JsonConverter]`, `[TypeConverter]` or `[MessagePackFormatter]` attribute you apply replaces the generated attribute.
- Code emitted outside the struct, such as the registration extensions, is not replaced.

### Normalization

A method `static T NormalizeInput(T value)` in the ID, where `T` is the backing type, brings every value into one form.
It is found by its name and signature; any accessibility works. The constructor calls it directly, after the `null`
check of a `string` ID, and so does every entry point that uses the constructor: the explicit conversion from the raw
value, `Parse`, `TryParse`, `TryCreate`, the serializers and the type converter.

```csharp
using System;
using NetEvolve.Ids;

var code = new TenantCode(" abc ");
Console.WriteLine(code.Value); // ABC

if (TenantCode.TryCreate("xyz", out var other, out var error))
{
    Console.WriteLine(other);
}
else
{
    Console.WriteLine(error);
}

[Id<string>]
public partial struct TenantCode
{
    private static string NormalizeInput(string input) => input.Trim().ToUpperInvariant();
}
```

- Entity Framework Core and Dapper **do not** call the method: stored values are read as they are, through a private
  constructor that the generator adds to such an ID.
- `default` and `Empty` are not normalized.
- `TryCreate(T value, out TId id, out string? error)` is generated for an ID with the method or with `Validate`, unless you
  declare it yourself. A project that requests integrations for the ID of a referenced project reads it from a database without the
  method either way.
- If you declare the constructor for the backing type yourself, the method does not run there
  ([NEID0014](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0014.md)). A method with another
  signature is ignored ([NEID0013](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0013.md)).
- The IDE offers "Add NormalizeInput method" on the declaration of an ID.

### Validation

A method `static string? Validate(T value)` in the ID, where `T` is the backing type, rejects values: `null` means
valid, any other text is the error message. It runs after `NormalizeInput` and sees the normalized value. An ID can have
one of the two methods or both.

```csharp
using System;
using NetEvolve.Ids;

var id = new CustomerId(42);

if (!CustomerId.TryCreate(0, out var other, out var error))
{
    Console.WriteLine(error); // A customer ID must be greater than 0.
}

[Id<int>]
public partial struct CustomerId
{
    private static string? Validate(int value) =>
        value > 0 ? null : "A customer ID must be greater than 0.";
}
```

| Entry point | Invalid value |
|---|---|
| constructor, explicit conversion from the raw value | `ArgumentException` with the message |
| `Parse` | `FormatException` with the message |
| `TryParse`, `TryCreate` | `false`, without an exception; `TryCreate` also returns the message |
| System.Text.Json | `JsonException` with the message, so ASP.NET Core answers 400 |
| Newtonsoft.Json | `JsonSerializationException` with the message |
| MessagePack | `MessagePackSerializationException`; the message is in the inner exception |
| TypeConverter | `FormatException` with the message |
| Orleans | the `ArgumentException` of the constructor |
| Entity Framework Core, Dapper | not checked |

- Database reads are not checked: stored values are read as they are. Entity Framework Core also creates temporary
  negative keys for database-generated integer IDs, which a rule such as the one above rejects.
- `default` and `Empty` are not checked. The values of pre-set instances (below) are accepted.
- A valid value costs the call of your method and allocates nothing beyond what the method allocates.
- If you declare the constructor for the backing type yourself, the method does not run
  ([NEID0014](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0014.md)). A method with another
  signature is ignored ([NEID0013](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0013.md)).
- The IDE offers "Add Validate method" on the declaration of an ID.

### Pre-set instances

`[IdInstance("Name", value)]` declares a well-known value of an ID, as often as needed. It becomes a static property that
creates the value, like `Empty`: no static field and no type initializer.

```csharp
using System;
using NetEvolve.Ids;

Console.WriteLine(CustomerId.Unspecified); // -1
Console.WriteLine(TenantId.System); // 01234567-89ab-cdef-8123-456789abcdef

[Id<int>]
[IdInstance("Unspecified", -1)]
[IdInstance("System", 1, Description = "The system itself.")]
public partial struct CustomerId;

[Id<Guid>]
[IdInstance("System", "01234567-89ab-cdef-8123-456789abcdef")]
public partial struct TenantId;
```

- The value is a constant. Integers use a literal or a constant of any integer type that fits, a `Guid` and a `Ulid` use
  their text. The text is converted while compiling; nothing is parsed at run time.
- The instance calls neither `NormalizeInput` nor `Validate`.
- A value is valid if `Validate` accepts it **or** it equals a pre-set instance, so an instance that `Validate` rejects
  survives parsing and serialization, and `new CustomerId(-1)` succeeds as well. The comparison only runs after
  `Validate` has rejected a value.
- Declare the value in its normalized form: input is compared after `NormalizeInput`, so another form is not read back.
- `Description` becomes the XML documentation of the property.
- A value that does not fit the backing type is
  [NEID0015](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0015.md), a name that cannot be used is
  [NEID0016](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0016.md). The rest of the ID is still
  generated.
- The IDE turns `public static readonly CustomerId System = new(1);` inside the ID into the attribute.

### Generated code marking

The generated part of the struct carries `[GeneratedCode("NetEvolve.Ids", "<version>")]` and `[ExcludeFromCodeCoverage]`
once, on the type declaration. Types the generator emits completely itself (converters, registrations) carry both as well.
Because the ID is one partial type, attributes on a part apply to the whole struct: **the members you write in the same
struct count as generated code too**, so analyzers that skip generated code and code coverage tools may ignore them. Keep
logic that must stay analyzed and covered in a separate type. An attribute you already apply to the ID yourself is not
repeated; the other one is still added.

### Debugger support

The generated part of the struct carries `[DebuggerDisplay("{_value}")]`, so the debugger shows the raw value by reading
the field. This needs no call of `ToString`, so the value also shows in a memory dump. A `[DebuggerDisplay]` you apply to
the ID yourself is not repeated.

The type declaration also carries `[DebuggerStepThrough]` and `[DebuggerNonUserCode]`: the debugger steps over the
members of the ID instead of into them, and "Just My Code" treats them as code that is not yours. Both stand once on
the type, because one attribute per generated member costs measurable compile time. As with the generated code marking,
attributes on a part apply to the whole struct: **the members and hooks you write in the same struct (`NormalizeInput`,
`Validate`) are stepped over too**, and with "Just My Code" turned on a breakpoint inside them is not bound and never
hit. To stop there, turn "Just My Code" off in the debugger, or keep the logic in a separate type and call it from the
hook. An attribute you already apply to the ID yourself is not repeated; the others are still added.

Verified with netcoredbg 3.2.0 on .NET 10: with "Just My Code" turned off, a breakpoint in a hook is hit, while a step
into the ID still steps over it.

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

Declaration mistakes are reported at compile time. NEID0001, NEID0002, NEID0004, NEID0005, NEID0006, NEID0008, NEID0013, NEID0015 and
NEID0016 have
a code fix for the IDE; `dotnet format analyzers` applies the ones of NEID0006, NEID0008 and NEID0013
(`--severity warn` is enough):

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
- [NEID0012](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0012.md) - Type is not an ID of a referenced assembly
- [NEID0013](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0013.md) - Hook method has the wrong signature
- [NEID0014](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0014.md) - Own constructor bypasses the hook
- [NEID0015](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0015.md) - Value of an instance does not fit the backing type
- [NEID0016](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0016.md) - Name of an instance cannot be used
- [NEID0017](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0017.md) - ID is not sent by Refit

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
| MessagePack | `MessagePack` 2, 3 or 4 (MessagePack-CSharp) | version 2 and 3: a nested `IMessagePackFormatter<T>` and `Add{Assembly}IdFormatters`; version 4: a nested `IMessagePackFormatter<TWriteBuffer, TReadBuffer, T>` and `Create{Assembly}IdFormatterFactory` |
| Orleans | `Orleans.Serialization` (`Microsoft.Orleans.Serialization`, part of the Orleans SDK and the server and client packages) | a nested `IFieldCodec<T>` and `IDeepCopier<T>`, registered by a type manifest of the assembly |
| Newtonsoft.Json | only on request with `IdSupportNewtonsoftJson` (the library is referenced transitively by many projects that do not use it) | a nested `JsonConverter`, attached with `[JsonConverter]`, and the nested `TypeConverter` |
| Serilog | `Serilog` | `Destructure{Assembly}Ids`, which registers a destructuring transformation for every ID |

The generator looks for each type in the assembly that defines it, found by its name (`Microsoft.EntityFrameworkCore`,
`System.Text.Json`, `System.ComponentModel.TypeConverter`, `Microsoft.AspNetCore.OpenApi`, `NJsonSchema`, `Swashbuckle.AspNetCore.SwaggerGen`, `Dapper`, `MessagePack`, `Orleans.Serialization`, `Newtonsoft.Json` and `Serilog`), and in your own assembly. For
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
(`Guid.CreateVersion7()` or `Guid.NewGuid()` on .NET 8, `Ulid.New()`) when the key is unset, so an `Order` created with `new Order()` is saved with a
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
PostgreSQL; MySQL has no sequences.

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

#### Compiled models

`dotnet ef dbcontext optimize` fails for a model with a non-nullable `string` ID property, key or not:

```text
Cannot scaffold C# literals of type 'MyShop.ProductId'. The provider should implement CoreTypeMapping.GenerateCodeLiteral to support using it at design time.
```

This is a limitation of EF Core: it writes the sentinel `default(ProductId)` as its raw value, which is `null` for a
`string` ID. Set another sentinel on **every** non-nullable `string` ID property:

```csharp
using Microsoft.EntityFrameworkCore;
using NetEvolve.Ids;

[Id<string>]
public partial struct ProductId;

public class Product
{
    public ProductId Id { get; set; }
}

public class ShopContext : DbContext
{
    public DbSet<Product> Products => Set<Product>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.ConfigureMyShopIds();

    protected override void OnModelCreating(ModelBuilder builder) =>
        builder.Entity<Product>().Property(p => p.Id).HasSentinel(new ProductId(""));
}
```

- The sentinel goes through the constructor. If `Validate` rejects `""`, `new ProductId("")` throws: use
  any value that passes `Validate` and that no row uses, such as `new ProductId("unset")`.
  `NormalizeInput` applies to it as to every value.
- The sentinel replaces `default(ProductId)` as the value that EF Core treats as unset. This matters only for a property
  with value generation or a database default.
- Nullable properties (`ProductId?`) and IDs of other backing types are not affected.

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
  with Native AOT. The low-overhead and Native AOT goals of the other integrations do not apply here. The converter is not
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

- Dapper hands values over as `object`, so the raw value is boxed on this path. The no-additional-allocation property of the ID does not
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
raw value, as a property, a top-level value, a collection element and a dictionary key. The generator detects the major version
of the referenced MessagePack by its formatter interface and emits the matching formatter: `IMessagePackFormatter<T>` with the
writer and reader for MessagePack 2 and 3, and `IMessagePackFormatter<TWriteBuffer, TReadBuffer, T>` for MessagePack 4, where the
formatter is generic over the buffers and carries their constraints (with `allows ref struct` where the language and the runtime
have it, as MessagePack itself writes them).

#### MessagePack 4

The source generator of MessagePack 4 does not see the formatter or the attribute of another generator, so the type-level
`MessagePackFormatter` attribute on the ID does not make MessagePack find the formatter. `Create{Assembly}IdFormatterFactory`
returns a `MessagePackFormatterFactory` that serves the formatter of every ID. The options of MessagePack 4 cannot be extended,
so build them with the factory in front of the chain you use (`Default`, or `DefaultAot` for Native AOT):

```csharp
using MessagePack;
using NetEvolve.Ids;

var options = new MessagePackSerializerOptions(
    MessagePackFormatterFactory.Combine(
        IdMessagePackFormatterFactories.CreateMyShopIdFormatterFactory(),
        MessagePackFormatterFactory.Default
    )
);
var bytes = MessagePackSerializer.Serialize(new Order { Id = new OrderId(42) }, options);

[MessagePackObject]
public partial class Order
{
    [Key(0)]
    public OrderId Id { get; set; }
}

[Id<int>]
public partial struct OrderId;
```

Create the options once and keep them: they hold the cache of the formatters. The factory does not use reflection, so it is safe
for trimming and Native AOT (`MessagePackFormatterFactory.DefaultAot` instead of `Default`; publishing for Native AOT with it
reports no trim or AOT warning). Where the buffers cannot allow `ref struct` (a language before C# 13 or a runtime before .NET 9)
the Type-based member of the factory dispatches over the fallback buffers of the library instead of overriding the generic one.

#### MessagePack 2 and 3

The formatter is nested in the ID and attached with a `MessagePackFormatter` attribute, so the standard resolver picks it up without
any registration:

```csharp
// MessagePack 2 and 3, not built by the tests of this repository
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
// MessagePack 2 and 3, not built by the tests of this repository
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

#### Behavior of the formatters

- Integer IDs use the writer and reader methods of their raw type. A `Guid` ID delegates to the formatter of `Guid` from the
  resolver of the options, so it writes what a raw `Guid` writes under the same options. With MessagePack 4 a `string` ID delegates
  to the formatter of `string` as well, so string interning applies to it; with 2 and 3 it uses the writer and reader of `string`.
- MessagePack has no formatter for `ByteAether.Ulid.Ulid`. A raw `Ulid` fails (with `FormatterNotRegisteredException` in MessagePack 2 and 3,
  with an `InvalidOperationException` of the resolver in MessagePack 4) and so does a `Ulid` ID: its formatter delegates to the
  formatter of `Ulid` from the resolver and adds no storage format of its own. Register a formatter for `Ulid` in your resolver
  (with MessagePack 4 in a `MessagePackFormatterFactory` ahead of the default chain) and the IDs use it, with the same bytes as the raw value.
- A nil is not a valid ID: reading it into a non-nullable ID throws a `MessagePackSerializationException`, for a `string` ID
  too, where a raw `string` would read `null`. A nullable ID (`OrderId?`) reads a nil as `null`.
- An ID that has a `[MessagePackFormatter]` attribute of its own gets nothing generated and is left out of
  `Add{Assembly}IdFormatters` and of the factory. A nested type named `MessagePackFormatter` (with MessagePack 4, `MessagePackFormatter<TWriteBuffer, TReadBuffer>`)
  that you declare replaces the generated formatter.
- Supported versions and what is tested: MessagePack 4 (the version pinned in `Directory.Packages.props`) is covered by the integration tests,
  which round-trip every backing type, nil, the Ulid, the formatters of the user and IDs of another project, and publish for Native AOT. MessagePack 2 and 3
  are covered by the unit tests, which compile the generated code against the reference assemblies of 3.1.12 and check that its text did not
  change; the generated code of 2 and 3 ran against 2.5.307 and 3.1.12 (attribute, `Add{Assembly}IdFormatters`, and Native AOT with 3.1.12 and its source-generated resolver) before the
  integration tests moved to 4, and no test of this repository runs it against 2 or 3 any more. AOT with MessagePack 2 was not tested.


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

### Serilog

Serilog logs an ID differently from its raw value: with `{@Order}` it destructures the ID like any other struct, as an object with
`Value` and `IsEmpty`. The generator emits one `Destructure{Assembly}Ids()` extension method that registers one destructuring policy that
projects every ID of the assembly to its `Value`, so the destructured output of a type that uses IDs equals the output
of the same type with raw values:

```csharp
using NetEvolve.Ids;
using Serilog;

var log = new LoggerConfiguration()
    .Destructure.DestructureMyShopIds()
    // add your sinks here, for example with WriteTo.Console()
    .CreateLogger();

log.Information("Created {@Order}", new Order(new OrderId(7), new LineId(1), null));

public sealed record Order(OrderId Id, LineId Line, LineId? Parent);

[Id<int>]
public partial struct OrderId;

[Id<int>]
public partial struct LineId;
```

The extension method is internal and lives in the namespace `NetEvolve.Ids`. What Serilog 4.4.2 writes with the compact JSON
formatter, measured with `int`, `Guid`, `string` and `Ulid` IDs (an `int` ID is shown):

| Logged | Without the helper | With the helper | Raw `int` |
|--------|--------------------|-----------------|-----------|
| `{@Order}`, ID as property | `{"Value":7,"IsEmpty":false,"$type":"LineId"}` | `7` | `7` |
| `{@LineId}`, ID alone | the object above | `7` | `7` |
| `LineId?` property, with value / `null` | the object above / `null` | `7` / `null` | `7` / `null` |
| `List<LineId>`, `LineId?[]`, `Dictionary<string, LineId>` | objects as elements | `[1,2]`, `[1,null]`, `{"a":1}` | the same |
| `{LineId}`, without `@` | `"7"` | `"7"` | `7` |
| `Dictionary<LineId, string>` with `@` | `[{"Key":{"Value":1,...},"Value":"a"}]` | `[{"Key":1,"Value":"a"}]` | `{"1":"a"}` |

Limits:

- An ID in a message template without `@` (`{LineId}`) is written as the string `"7"`, an `int` is written as the number `7`. Serilog
  hands only a value with `@` to a destructuring policy, and offers no public hook for the other case. `Destructure.AsScalar<TId>()` does
  not help: it writes the text of the ID and takes precedence over the transformation, so it also turns `{@Order}` into strings.
  A `Guid` or `string` ID is identical to the raw value in both cases.
- A dictionary whose key is an ID is written as a list of key and value pairs, because Serilog writes a dictionary as an object only
  for scalar key types. The ID in the pair is transformed, the shape differs from `Dictionary<int, string>`.
- A nullable ID needs no registration of its own, Serilog unwraps `Nullable<T>` and applies the transformation of the ID.
- A `Ulid` ID is transformed into a `Ulid`, which Serilog then writes like a raw `Ulid`.
- The delegate returns `object`, so the raw value is boxed when it is logged with `@`.
- Serilog creates the logger from the configuration once. Call `Destructure{Assembly}Ids()` before `CreateLogger()`, and call it
  once per assembly with IDs when IDs of several assemblies are logged.
- `Microsoft.Extensions.Logging` has no destructuring. Measured with `Microsoft.Extensions.Logging.Console` 10.0.0 and the JSON
  formatter: a record that contains IDs is logged through its `ToString`, like the record with raw values. An `int` ID in a message
  template is written as the string `"7"` (the raw `int` as the number `7`), a `Guid` or `string` ID is identical to the raw value.
  The provider receives the ID as the state value, so each provider decides how it is written. The generator does nothing for it.
- Tested with Serilog 4.4.2.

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

Marten 10 depends on Npgsql 11, while the 10.x versions of `Npgsql.EntityFrameworkCore.PostgreSQL` are built for
Npgsql 10. A project that uses both gets a `MissingMethodException` at run time, for example from `EnsureCreated`.
Generated IDs play no part in it. Stay on Marten 9 until you use EF Core 11. The integration tests run Marten 9 on
.NET 10 and Marten 10 on .NET 11.

### Refit

Refit needs no integration and no registration. A query value and a form-url-encoded body are the places that need a
declaration on the ID:

```csharp
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NetEvolve.Ids;
using Refit;

public interface IOrderApi
{
    [Get("/orders/{id}")]
    Task<Order> GetAsync(OrderId id);

    [Get("/orders")]
    Task<Order[]> ByCustomerAsync(CustomerId customer);

    [Get("/orders")]
    Task<Order[]> ListAsync([Query(CollectionFormat.Multi)] IEnumerable<OrderId> ids);
}

public sealed record Order(OrderId Id, string Name);

[Id<int>]
public readonly partial struct OrderId;

[Id<Guid>]
public readonly partial struct CustomerId : IFormattable; // sent as query value
```

The Refit source generator (Refit 14 and later) builds the request while your project compiles. It cannot see what this
generator adds to an ID, so in these places it finds nothing to send and leaves it out without an error. A base list
that you write yourself is visible to it, and the generated part already implements `IFormattable`, so
`: IFormattable` is all it takes. The analyzer rule
[NEID0017](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0017.md) reports the places where this is
missing, and its code fix adds it. An ID of a referenced project needs nothing.

The integration tests run a Refit 18 client (the version pinned in `Directory.Packages.props`), with `RestService.For`
and the `Refit.Reflection` package, against an in-memory handler for `int`, `long`, `Guid`, `Ulid` and `string` IDs and
check the request that Refit sends:

| Place | ID of the same project | With `: IFormattable` |
|-------|------------------------|-----------------------|
| Route parameter, `[Get("/items/{id}")]` | works | works |
| Header value, `[Header("X-Item-Id")]` | works | works |
| Member of a System.Text.Json request or response body | works | works |
| Query collection, `IEnumerable<TId>` | works by reflection [^refit] | works |
| Query parameter, `Task Get(TId id)` or `TId?` | **not sent** | works |
| `[Query(Format = "N")]` on an ID | **not sent** | works |
| Property of a query object, `[Query] Filter filter` | **not sent** | works |
| Value of a dictionary, `IDictionary<string, TId>` | **not sent** | works |
| Part of a `[Multipart]` method | works, as a JSON part [^multipart] | works, as a JSON part [^multipart] |
| Property of a form body, `[Body(BodySerializationMethod.UrlEncoded)]` | **not sent** | works |

[^refit]: `RestService.ForGenerated`, which does not use reflection, was observed to reject the collection with a
    `NotSupportedException` without the declaration. It also needs System.Text.Json type metadata for a body.
[^multipart]: A `Guid`, `Ulid` or `string` ID arrives with JSON quotes. For a plain text part, pass `id.ToString()` (or
    `id.Value` for a `Guid` or `string` ID). Without `Refit.Reflection`, `RestService.ForGenerated` throws an
    `ArgumentException`, as for an `int` part, unless `RefitSettings` has System.Text.Json type metadata for the ID. With
    a `JsonSerializerContext`, also call `Add{Assembly}IdConverters`, or the part is `{}`.

### IDs declared in a referenced project

In a layered solution the domain project often references none of the integration libraries on purpose. Its IDs then get no
Entity Framework Core converter and no OpenAPI schema, and the project that does reference the library cannot generate them
the usual way. That project asks for the integration of an ID of a referenced project with a generic assembly attribute, one
attribute per ID and integration:

```csharp project=domain
using NetEvolve.Ids;

namespace Domain;

[Id<int>]
public partial struct OrderId;
```

```csharp project=requesting
using Microsoft.EntityFrameworkCore;
using NetEvolve.Ids;

[assembly: IdSupportEntityFramework<Domain.OrderId>]

namespace MyShop;

public class ShopContext : DbContext
{
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.ConfigureMyShopIds();
}
```

The model of `ShopContext` maps `Domain.OrderId` like the raw `int`. The same request works for the other integrations:

```csharp project=requesting
using Microsoft.AspNetCore.OpenApi;
using NetEvolve.Ids;

[assembly: IdSupportOpenApi<Domain.OrderId>]

namespace MyShop;

public static class Documents
{
    public static OpenApiOptions Configure(OpenApiOptions options) => options.AddMyShopIdSchemas();
}
```

The generator emits what the ID needs as non-nested types in the namespace `NetEvolve.Ids.ForeignIds` of the requesting
project (the IDs of the domain project are not touched) and adds the ID to the registration method of the requesting
project, next to its own IDs: `Configure{Assembly}Ids`, `Add{Assembly}IdSchemas`, `Add{Assembly}IdConverters`,
`Add{Assembly}IdJsonSchemas`, `Add{Assembly}IdTypeHandlers`, `Add{Assembly}IdFormatters`, the Orleans type manifest and
`Destructure{Assembly}Ids`. `{Assembly}` is the name of the requesting assembly.

| Attribute | Integration |
|-----------|-------------|
| `[assembly: IdSupportEntityFramework<T>]` | Entity Framework Core |
| `[assembly: IdSupportSystemTextJson<T>]` | System.Text.Json converter registration and `JsonSchemaExporter` helper |
| `[assembly: IdSupportOpenApi<T>]` | OpenAPI |
| `[assembly: IdSupportNSwag<T>]` | NSwag |
| `[assembly: IdSupportSwashbuckle<T>]` | Swashbuckle |
| `[assembly: IdSupportDapper<T>]` | Dapper |
| `[assembly: IdSupportMessagePack<T>]` | MessagePack |
| `[assembly: IdSupportOrleans<T>]` | Orleans |
| `[assembly: IdSupportSerilog<T>]` | Serilog |

Rules and limits:

- The requesting project must reference the library of the integration, otherwise the request is reported as
  [NEID0009](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0009.md). Requests work with
  `[assembly: IdAutoGeneration(false)]` as well.
- `T` has to be an ID that NetEvolve.Ids generated in a referenced assembly. Anything else, including an ID of the project
  itself (use the non-generic attribute there), is reported as
  [NEID0012](https://github.com/dailydevops/ids/blob/main/docs/rules/usage/neid0012.md) and generates nothing. The generator
  recognizes such an ID by the `Id<T>` attribute that every project carries in its own copy, together with the public shape
  the generated code uses: a plain, non-generic struct with a public constructor and `Value` of the backing type and the
  explicit conversions to and from it. Generated code uses only these public members, so it stays NativeAOT compatible.
- There is no attribute that covers all IDs of an assembly, and the generator does not scan referenced assemblies: every ID is named.
- TypeConverter and Newtonsoft.Json cannot be requested for an ID of another project. The TypeConverter and the Newtonsoft.Json
  converter work through an attribute on the ID itself (`[TypeConverter]`, `[JsonConverter]`), which only the declaring project
  can attach, so request them there. (A Newtonsoft.Json converter could be registered in the settings instead, but the generator has
  no registration helper for it, so there is nothing to feed an ID of another project into.)
- The IDs of the declaring project carry the `[MessagePackFormatter]` and `[JsonConverter]` attributes only if that project
  generated them. The requesting project adds no attribute: a request for MessagePack, and for System.Text.Json when the
  declaring project does not generate the converter itself, works through the options returned by `Add{Assembly}IdFormatters` and
  `Add{Assembly}IdConverters`. `MessagePackSerializer.Serialize(id)` with the default options does not find the formatter. With MessagePack 4 the registration is a
  factory, `Create{Assembly}IdFormatterFactory()`, for `MessagePackFormatterFactory.Combine`.
- If the declaring project generates an integration itself (its project references the library, or System.Text.Json, which is part of the
  shared framework), the requesting project uses that nested type in its registration and emits no second one.
  Calling the registration methods of both projects registers the same type twice, which is harmless.
- A converter, formatter or serializer attribute that the author of the ID applied by hand wins, as for an ID of the same project.

## Build cost

The cost of an ID at build time is mostly the C# compiler binding and emitting the generated code, not the generator.
Each integration adds code to the source file of every ID, so the cost grows with the number of IDs and integrations. The TypeConverter and the
Newtonsoft.Json converter are therefore opt-in (the latter generates the TypeConverter too), and `[assembly: IdAutoGeneration(false)]` with targeted `IdSupport*` attributes (see
[Configuration](https://github.com/dailydevops/ids/blob/main/src/NetEvolve.Ids/README.md#configuration)) switches off every other integration you do not use. The measured cost of the
TypeConverter output is in [docs/benchmarks.md](https://github.com/dailydevops/ids/blob/main/docs/benchmarks.md#build-cost-buildcostbenchmarks).

## Configuration

By default the generator creates every integration it detects, except the opt-in TypeConverter and Newtonsoft.Json
(`[assembly: IdAutoGeneration(true)]`).
To opt out, switch the automation off for the assembly and request the integrations explicitly with the `IdSupport*`
attributes: `IdSupportEntityFramework`, `IdSupportSystemTextJson`, `IdSupportTypeConverter`, `IdSupportOpenApi`, `IdSupportNSwag`, `IdSupportSwashbuckle`, `IdSupportDapper`, `IdSupportMessagePack`, `IdSupportOrleans`, `IdSupportNewtonsoftJson` and `IdSupportSerilog`.
On an assembly the attribute applies to all IDs, on a single ID only to that ID. The generic form `[assembly: IdSupport*<T>]` requests an integration for one ID of a
referenced project, see [IDs declared in a referenced project](https://github.com/dailydevops/ids/blob/main/src/NetEvolve.Ids/README.md#ids-declared-in-a-referenced-project):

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

- .NET SDK 8 or higher, full feature support with .NET 10; the package contains builds for Roslyn 4.4, 4.6, 4.8, 4.11, 4.12, 5.0 and 5.6, and the SDK loads the highest one its compiler supports
- Consuming projects target .NET 8 or later: the generated types implement `IUtf8SpanFormattable` and `IUtf8SpanParsable<T>` (.NET 8) without conditional compilation, so earlier targets such as .NET Standard 2.0 or .NET Framework do not compile
- `New()` of a `Guid` ID returns `Guid.CreateVersion7()` on .NET 9 or later and `Guid.NewGuid()` on .NET 8; the generated JSON schema registration `Add{Assembly}IdJsonSchemas` is only generated for projects that reference `JsonSchemaExporter` (.NET 9 or later)
- Before .NET 10, the UTF-8 `Parse` and `TryParse` of a `Guid` ID transcode into a 256 byte buffer and reject longer input, including a valid value padded with whitespace
- The generator does not check the C# language version; the generated types implement static abstract interface members (`IParsable<T>`), so the language version must be C# 11 or later, and the default of a project targeting .NET 8 is C# 12
- The samples declare IDs as `partial struct X;`, which needs C# 12; with C# 11 write `partial struct X { }`
- `ByteAether.Ulid` 1.0.0 or later for `Ulid` IDs (the generated `TryFormat` calls the public `TryFormat` overloads of `Ulid`, which every published version has); tested with the version pinned in `Directory.Packages.props`
- Tested with projects targeting .NET 10.0 and .NET 11.0; on .NET 8.0 (.NET SDK 8) and .NET 9.0 (.NET SDK 9), `int`, `Guid` and `string` IDs of the packed package are built and run
- Optional: `ByteAether.Ulid` for `Ulid` IDs, `Microsoft.EntityFrameworkCore` and `Microsoft.AspNetCore.OpenApi`, `NSwag.AspNetCore`, `Swashbuckle.AspNetCore` (10 or later), `Dapper`, `MessagePack` (2, 3 or 4), `Orleans` (7 or later), `Newtonsoft.Json` and `Serilog` for
  their integrations

## Documentation

For complete documentation, please visit the [official documentation](https://github.com/dailydevops/ids/blob/main/README.md).
Benchmark results are in [docs/benchmarks.md](https://github.com/dailydevops/ids/blob/main/docs/benchmarks.md).

## Contributing

Contributions are welcome! Please read the [Contributing Guidelines](https://github.com/dailydevops/ids/blob/main/CONTRIBUTING.md) before submitting a pull request.

## Support

- **Issues**: Report bugs or request features on [GitHub Issues](https://github.com/dailydevops/ids/issues)
- **Documentation**: Read the full documentation at [https://github.com/dailydevops/ids](https://github.com/dailydevops/ids)

## Further reading

- [Why an OrderId Is Not a Guid: Strongly Typed IDs in .NET](https://daily-devops.net/posts/strongly-typed-ids-1-primitive-obsession/): the problem this package solves

## License

This project is licensed under the MIT License - see the [LICENSE](https://github.com/dailydevops/ids/blob/main/LICENSE) file for details.

---

> [!NOTE]
> **Made with ❤️ by the NetEvolve Team**
> Visit us at [https://www.daily-devops.net](https://www.daily-devops.net) for more information about our services and solutions.
