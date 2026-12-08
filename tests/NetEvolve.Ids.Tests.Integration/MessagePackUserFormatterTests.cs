namespace NetEvolve.Ids.Tests.Integration;

using MessagePack;

/// <summary>A formatter the user declared or applied wins over the generated one.</summary>
public class MessagePackUserFormatterTests
{
    [Test]
    public async Task NestedFormatter_OfTheUser_Wins(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var options = MessagePackCase.Options();

        var bytes = MessagePackSerializer.Serialize(new MessagePackNestedFormatterId(5), options);

        _ = await Assert.That(MessagePackSerializer.Deserialize<int>(bytes, options)).IsEqualTo(1005);
        _ = await Assert
            .That(MessagePackSerializer.Deserialize<MessagePackNestedFormatterId>(bytes, options).Value)
            .IsEqualTo(5);
    }

    [Test]
    public async Task FormatterAttribute_OfTheUser_Wins(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var bytes = MessagePackSerializer.Serialize(new MessagePackAttributeId(5));

        _ = await Assert.That(MessagePackSerializer.Deserialize<int>(bytes)).IsEqualTo(1005);
        _ = await Assert.That(MessagePackSerializer.Deserialize<MessagePackAttributeId>(bytes).Value).IsEqualTo(5);
    }

    // The registration leaves out an ID whose attribute the user applied, so the factory does not override it.
    [Test]
    public async Task Registration_DoesNotOverrideTheAttributeOfTheUser(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var options = MessagePackCase.Options();

        var bytes = MessagePackSerializer.Serialize(new MessagePackAttributeId(5), options);

        _ = await Assert.That(MessagePackSerializer.Deserialize<int>(bytes, options)).IsEqualTo(1005);
    }
}
