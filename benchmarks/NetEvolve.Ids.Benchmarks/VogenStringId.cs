namespace NetEvolve.Ids.Benchmarks;

using Vogen;

[ValueObject<string>(conversions: Conversions.Default | Conversions.EfCoreValueConverter)]
internal readonly partial struct VogenStringId;
