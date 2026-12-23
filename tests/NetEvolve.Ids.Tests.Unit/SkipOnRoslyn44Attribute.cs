namespace NetEvolve.Ids.Tests.Unit;

/// <summary>
/// Skips a test in the run against Roslyn 4.4 (C# 11), when it needs a language or compiler feature that version does not have.
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
internal sealed class SkipOnRoslyn44Attribute(string reason) : SkipAttribute($"Roslyn 4.4: {reason}")
{
    public override Task<bool> ShouldSkip(TestRegisteredContext context) =>
#if ROSLYN4_4
        Task.FromResult(true);
#else
        Task.FromResult(false);
#endif
}
