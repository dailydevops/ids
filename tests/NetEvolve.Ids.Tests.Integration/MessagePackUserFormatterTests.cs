namespace NetEvolve.Ids.Tests.Integration;

using MessagePack;

/// <summary>A formatter the user declared or applied wins over the generated one.</summary>
public class MessagePackUserFormatterTests
{
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NestedFormatter_OfTheUser_Wins(bool registered, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var options = MessagePackCase.Options(registered);

        var bytes = MessagePackSerializer.Serialize(new MessagePackNestedFormatterId(5), options, cancellationToken);

        _ = await Assert
            .That(MessagePackSerializer.Deserialize<int>(bytes, options, cancellationToken))
            .IsEqualTo(1005);
        _ = await Assert
            .That(
                MessagePackSerializer.Deserialize<MessagePackNestedFormatterId>(bytes, options, cancellationToken).Value
            )
            .IsEqualTo(5);
    }

    [Test]
    public async Task FormatterAttribute_OfTheUser_Wins(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var bytes = MessagePackSerializer.Serialize(
            new MessagePackAttributeId(5),
            cancellationToken: cancellationToken
        );

        _ = await Assert
            .That(MessagePackSerializer.Deserialize<int>(bytes, cancellationToken: cancellationToken))
            .IsEqualTo(1005);
        _ = await Assert
            .That(
                MessagePackSerializer
                    .Deserialize<MessagePackAttributeId>(bytes, cancellationToken: cancellationToken)
                    .Value
            )
            .IsEqualTo(5);
    }

    // The registration leaves out an ID whose attribute the user applied, so the options do not override it.
    [Test]
    public async Task Registration_DoesNotOverrideTheAttributeOfTheUser(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var options = MessagePackSerializerOptions.Standard.AddNetEvolveIdsTestsIntegrationIdFormatters();

        var bytes = MessagePackSerializer.Serialize(new MessagePackAttributeId(5), options, cancellationToken);

        _ = await Assert
            .That(MessagePackSerializer.Deserialize<int>(bytes, options, cancellationToken))
            .IsEqualTo(1005);
    }
}
