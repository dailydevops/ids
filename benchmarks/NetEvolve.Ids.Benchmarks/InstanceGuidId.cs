namespace NetEvolve.Ids.Benchmarks;

[Id<System.Guid>]
[IdInstance("System", "01234567-89ab-cdef-8123-456789abcdef")]
internal readonly partial struct InstanceGuidId
{
    public static readonly InstanceGuidId SystemField = new(new System.Guid("01234567-89ab-cdef-8123-456789abcdef"));
}
