namespace NetEvolve.Ids.Tests.Integration;

using NetEvolve.Ids.Tests.Integration.Domain;

/// <summary>An entity of IDs declared in the domain project.</summary>
internal sealed class ForeignIdRow
{
    public ForeignOrderId Id { get; set; }

    public ForeignOrderId? Parent { get; set; }

    public ForeignCustomerId Customer { get; set; }

    public ForeignCodeId Code { get; set; }

    public ForeignTraceId Trace { get; set; }

    public List<ForeignOrderId> Related { get; set; } = [];
}
