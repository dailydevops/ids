namespace NetEvolve.Ids.Tests.Integration;

using NetEvolve.Ids.Xample.Domain;

internal sealed class HookRow
{
    public HookIds.IntHookId Id { get; set; }

    public HookIds.StringHookId Code { get; set; }

    public ForeignNormalizedId Foreign_ { get; set; }
}
