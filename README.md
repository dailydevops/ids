# NetEvolve.Ids

Source generator for strongly typed IDs with zero overhead compared to the raw value.

The package ships as a Roslyn component only and adds no runtime dependency to the consuming project.
An ID is a `readonly partial struct` that wraps one raw value, so an `OrderId` can no longer be mixed up with a `CustomerId`.

## Quick start

Add the package to the project:

```shell
dotnet add package NetEvolve.Ids
```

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
[NEID0010](docs/rules/usage/neid0010.md) on the type argument and no code is generated for the ID:

```csharp expect=NEID0010
using NetEvolve.Ids;

[Id<decimal>]
public partial struct PriceId;
```

Other declaration mistakes (a type that is not `partial`, a generic type, an ID created through `default`) are reported
by the analyzer as well. Every rule is described in [docs/rules/usage](docs/rules/usage).

## Integrations

The generator detects the integrations of your project and generates the matching code for every ID:

| Integration | Detected when the project references | Generated |
|-------------|---------------------------------------|-----------|
| Entity Framework Core | `Microsoft.EntityFrameworkCore` | a nested value converter and `Configure{Assembly}Ids` |
| System.Text.Json | `System.Text.Json` (part of the shared framework) | a nested `JsonConverter` and `Add{Assembly}IdConverters` |
| TypeConverter | `System.ComponentModel.TypeConverter` (part of the shared framework) | a nested `TypeConverter` |
| OpenAPI | `Microsoft.AspNetCore.OpenApi` | `Add{Assembly}IdSchemas` |

`{Assembly}` is the assembly name without dots and other special characters, so `MyShop.Data` yields
`ConfigureMyShopDataIds`. The samples below belong to an assembly named `MyShop`.

### Integration control

By default the generator creates every integration it detects (`[assembly: IdAutoGeneration(true)]`).
To opt out, switch the automation off for the assembly and request the integrations explicitly with the `IdSupport*`
attributes: `IdSupportEntityFramework`, `IdSupportSystemTextJson`, `IdSupportTypeConverter` and `IdSupportOpenApi`.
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
An `IdSupport*` attribute that is redundant is reported as [NEID0008](docs/rules/usage/neid0008.md),
one whose library is not referenced as [NEID0009](docs/rules/usage/neid0009.md).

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

#### Database-generated integer ID keys

`Configure{Assembly}Ids` only registers the generated value converters. It does not change value generation.
EF Core does not treat a value-converted key as database-generated by convention, so an integer ID that
is generated by the database (identity, auto-increment) needs an explicit `.ValueGeneratedOnAdd()` on the
key and its converter, for example:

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

### TypeConverter

Every ID gets a `TypeConverter` that converts from and to `string` and the raw type. MVC model binding and
configuration binding use it:

```csharp
using System.ComponentModel;
using NetEvolve.Ids;

var converter = TypeDescriptor.GetConverter(typeof(OrderId));
var id = (OrderId?)converter.ConvertFromString("42");

[Id<int>]
public partial struct OrderId;
```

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

## Performance

The benchmarks compare every operation of a generated ID with the raw backing type. The results are in
[docs/benchmarks.md](docs/benchmarks.md), which links back to the accepted differences below.

## Query performance (EF Core)

A query by an ID translates to the same SQL as a query by the raw value and allocates about 2 % more,
the cost of the value converter on the parameter. That overhead is accepted. Build the ID once and
use the variable in the predicate. Constructing it inside the predicate (`e.Id == new OrderId(value)`)
makes EF Core evaluate a constructor call per query and allocates about 25 % more.

```csharp
using System.Linq;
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

## Serialization performance (System.Text.Json)

A System.Text.Json round trip of an ID allocates exactly as much as the raw value and produces the same
JSON. It takes about 3-4 % longer (a few nanoseconds). That remainder comes from the wrapper that
System.Text.Json puts around every custom converter, which built-in types do not go through. The generated
converter itself delegates straight to the framework converter of the backing type. The overhead is accepted.

## Parse performance (Guid)

Parsing a `Guid`-backed ID takes about 36 ns against about 25.5 ns for `Guid.Parse` (about 1.4x) and allocates
nothing on either side. That remainder comes from tiered PGO in the JIT, not from the generated code: with
`DOTNET_TieredPGO=0` the ratio is 0.98x, with `DOTNET_TieredCompilation=0` it is 1.03x. The overhead is accepted.
Forcing the difference away with `[MethodImpl(MethodImplOptions.NoInlining)]` was measured (1.03x) and is not adopted.
