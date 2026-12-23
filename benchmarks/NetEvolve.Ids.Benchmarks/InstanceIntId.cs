namespace NetEvolve.Ids.Benchmarks;

[Id<int>]
[IdInstance("System", 1)]
internal readonly partial struct InstanceIntId
{
    public static readonly InstanceIntId SystemField = new(1);
}
