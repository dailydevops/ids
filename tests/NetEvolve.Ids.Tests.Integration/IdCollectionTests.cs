namespace NetEvolve.Ids.Tests.Integration;

using Microsoft.EntityFrameworkCore;

public class IdCollectionTests
{
    private static IdCollectionContext CreateOffline() =>
        new(
            new DbContextOptionsBuilder<IdCollectionContext>()
                .UseSqlServer("Server=offline;Database=ids;User Id=sa;Password=unused;TrustServerCertificate=true")
                .Options
        );

    // Needs no database: only the model is built.
    [Test]
    [Arguments(nameof(IdCollectionBasket.Listed), typeof(Guid))]
    [Arguments(nameof(IdCollectionBasket.Array), typeof(Guid))]
    [Arguments(nameof(IdCollectionBasket.Abstract), typeof(Guid))]
    [Arguments(nameof(IdCollectionBasket.ReadOnly), typeof(Guid))]
    [Arguments(nameof(IdCollectionBasket.Ulids), typeof(byte[]))]
    [Arguments(nameof(IdCollectionBasket.Ints), typeof(int))]
    public async Task Model_MapsCollectionOfIdsAsPrimitiveCollectionOfTheRawType(
        string property,
        Type providerElementType,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using var context = CreateOffline();
        _ = context.Baskets.Add(new IdCollectionBasket());

        var mapped = context.Model.FindEntityType(typeof(IdCollectionBasket))!.FindProperty(property);

        _ = await Assert.That(mapped).IsNotNull();
        _ = await Assert.That(mapped!.IsPrimitiveCollection).IsTrue();
        _ = await Assert
            .That(mapped.GetElementType()!.GetValueConverter()!.ProviderClrType)
            .IsEqualTo(providerElementType);
    }
}
