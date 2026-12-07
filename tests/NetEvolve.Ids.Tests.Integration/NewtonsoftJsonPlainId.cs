namespace NetEvolve.Ids.Tests.Integration;

/// <summary>An ID without the attribute, in a project that references Newtonsoft.Json: nothing is generated for the library.</summary>
[Id<int>]
public readonly partial struct NewtonsoftJsonPlainId;
