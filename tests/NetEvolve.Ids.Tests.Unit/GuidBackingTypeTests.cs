namespace NetEvolve.Ids.Tests.Unit;

public class GuidBackingTypeTests
{
    [Test]
    public async Task New_ReturnsVersion7ValuesThatSortByCreationTime(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = Load("[Id<System.Guid>] public partial struct OrderId;", cancellationToken);
        var create = id.GetMethod("New", Type.EmptyTypes)!;
        var value = id.GetProperty("Value")!;

        var created = new List<Guid>();
        foreach (var _ in Enumerable.Range(0, 3))
        {
            created.Add((Guid)value.GetValue(create.Invoke(null, null))!);
            await Task.Delay(2, cancellationToken);
        }

        _ = await Assert.That(created.All(g => g.Version == 7)).IsTrue();
        _ = await Assert.That(created).IsInOrder();
    }

    [Test]
    public async Task New_ValuesFromOneBurstAreInOrder(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = Load("[Id<System.Guid>] public partial struct OrderId;", cancellationToken);
        var create = id.GetMethod("New", Type.EmptyTypes)!;
        var value = id.GetProperty("Value")!;

        var created = new List<Guid>();
        foreach (var _ in Enumerable.Range(0, 1000))
        {
            created.Add((Guid)value.GetValue(create.Invoke(null, null))!);
        }

        _ = await Assert.That(created).IsInOrder();
    }

    [Test]
    public async Task Empty_MapsToGuidEmpty(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = Load("[Id<System.Guid>] public partial struct OrderId;", cancellationToken);
        var empty = id.GetProperty("Empty")!.GetValue(null);

        _ = await Assert.That(id.GetProperty("Value")!.GetValue(empty)).IsEqualTo(Guid.Empty);
    }

    [Test]
    [Arguments("byte")]
    [Arguments("int")]
    [Arguments("long")]
    [Arguments("ulong")]
    public async Task New_IntegerBacking_IsNotExposed(string backing, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = Load($"[Id<{backing}>] public partial struct OrderId;", cancellationToken);

        _ = await Assert.That(id.GetMethod("New")).IsNull();
    }

    [Test]
    public async Task New_DeclaredByUser_IsNotGenerated(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = Load(
            "[Id<System.Guid>] public partial struct OrderId { public static OrderId New() => default; }",
            cancellationToken
        );
        var created = id.GetMethod("New", Type.EmptyTypes)!.Invoke(null, null);

        _ = await Assert.That(id.GetMethods().Count(m => m.Name == "New")).IsEqualTo(1);
        _ = await Assert.That(id.GetProperty("Value")!.GetValue(created)).IsEqualTo(Guid.Empty);
    }

    private static Type Load(string source, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = GeneratorHarness.CreateCompilation(
            "Consumer" + Guid.NewGuid().ToString("N"),
            "using NetEvolve.Ids;\n" + source,
            cancellationToken: cancellationToken
        );
        var (updated, _) = GeneratorHarness.Run(compilation, cancellationToken);
        return GeneratorHarness.Load(updated).GetType("OrderId", throwOnError: true)!;
    }
}
