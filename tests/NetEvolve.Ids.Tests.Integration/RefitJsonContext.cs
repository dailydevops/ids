namespace NetEvolve.Ids.Tests.Integration;

using System.Text.Json.Serialization;

[JsonSerializable(typeof(RefitGuidId))]
internal sealed partial class RefitJsonContext : JsonSerializerContext;
