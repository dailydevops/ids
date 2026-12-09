namespace NetEvolve.Ids.Benchmarks;

using Vogen;

[ValueObject<System.Guid>(conversions: Conversions.Default | Conversions.EfCoreValueConverter)]
internal readonly partial struct VogenGuidId;
