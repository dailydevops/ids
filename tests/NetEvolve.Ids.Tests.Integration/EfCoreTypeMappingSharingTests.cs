namespace NetEvolve.Ids.Tests.Integration;

using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

public class EfCoreTypeMappingSharingTests
{
    private static SharedMappingContext Create() =>
        new(new DbContextOptionsBuilder<SharedMappingContext>().UseSqlite("Data Source=:memory:").Options);

    private static ValueConverter CreateConverter(Type idType) =>
        (ValueConverter)
            Activator.CreateInstance(
                idType.GetNestedType("EfCoreValueConverter", BindingFlags.Public | BindingFlags.NonPublic)!
            )!;

    [Test]
    [Arguments(nameof(SharedMappingRow.FirstInt), nameof(SharedMappingRow.SecondInt))]
    [Arguments(nameof(SharedMappingRow.FirstGuid), nameof(SharedMappingRow.SecondGuid))]
    [Arguments(nameof(SharedMappingRow.FirstString), nameof(SharedMappingRow.SecondString))]
    [Arguments(nameof(SharedMappingRow.FirstUlid), nameof(SharedMappingRow.SecondUlid))]
    public async Task Model_SharesOneTypeMappingBetweenPropertiesOfOneIdType(
        string first,
        string second,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using var context = Create();
        _ = context.Rows.Add(new SharedMappingRow());
        var entityType = context.Model.FindEntityType(typeof(SharedMappingRow))!;

        var firstMapping = entityType.FindProperty(first)!.GetTypeMapping();
        var secondMapping = entityType.FindProperty(second)!.GetTypeMapping();

        _ = await Assert.That(ReferenceEquals(firstMapping, secondMapping)).IsTrue();
    }

    [Test]
    public async Task Model_KeepsTypeMappingsOfDifferentIdTypesApart(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using var context = Create();
        var entityType = context.Model.FindEntityType(typeof(SharedMappingRow))!;

        var intMapping = entityType.FindProperty(nameof(SharedMappingRow.FirstInt))!.GetTypeMapping();
        var guidMapping = entityType.FindProperty(nameof(SharedMappingRow.FirstGuid))!.GetTypeMapping();

        _ = await Assert.That(ReferenceEquals(intMapping, guidMapping)).IsFalse();
    }

    [Test]
    public async Task Converter_IsEqualOnlyToAnotherConverterOfTheSameIdType()
    {
        var intConverter = CreateConverter(typeof(ProviderIntId));
        var otherInt = CreateConverter(typeof(ProviderIntId));
        var guidConverter = CreateConverter(typeof(ProviderGuidId));

        _ = await Assert.That(intConverter.Equals(otherInt)).IsTrue();
        _ = await Assert.That(intConverter.GetHashCode()).IsEqualTo(otherInt.GetHashCode());
        _ = await Assert.That(intConverter.Equals(guidConverter)).IsFalse();
        object? nothing = null;
        object text = "x";
        _ = await Assert.That(intConverter.Equals(nothing)).IsFalse();
        _ = await Assert.That(intConverter.Equals(text)).IsFalse();
        // Same model types, different mapping hints: never equal to a generated converter.
        _ = await Assert
            .That(
                intConverter.Equals(
                    new ValueConverter<ProviderIntId, int>(
                        id => (int)id,
                        value => (ProviderIntId)value,
                        new ConverterMappingHints(size: 4)
                    )
                )
            )
            .IsFalse();
    }
}
