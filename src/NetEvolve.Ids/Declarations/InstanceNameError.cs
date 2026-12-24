namespace NetEvolve.Ids.Declarations;

/// <summary>Why the name of an instance cannot be used.</summary>
internal enum InstanceNameError
{
    None,
    Invalid,
    Used,
    Duplicate,
}
