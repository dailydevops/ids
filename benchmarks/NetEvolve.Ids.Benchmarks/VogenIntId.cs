namespace NetEvolve.Ids.Benchmarks;

using Vogen;

[ValueObject<int>(conversions: Conversions.Default | Conversions.EfCoreValueConverter)]
internal readonly partial struct VogenIntId;
