namespace NetEvolve.Ids.Tests.Integration;

/// <summary>An ID as a member of a System.Text.Json request and response body.</summary>
public sealed record RefitBody<TId>(TId Id, IReadOnlyList<TId> Ids, string Name)
    where TId : struct;
