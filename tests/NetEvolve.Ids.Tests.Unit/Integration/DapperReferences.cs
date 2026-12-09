namespace NetEvolve.Ids.Tests.Unit.Integration;

/// <summary>
/// Synthetic stand-in for Dapper. The generator detects <c>Dapper.SqlMapper.TypeHandler&lt;T&gt;</c> in the assembly
/// <c>Dapper</c>; the emitted code derives from it and registers it with <c>AddTypeHandler</c>.
/// </summary>
internal static class DapperReferences
{
    internal const string Current = """
        namespace Dapper
        {
            public static class SqlMapper
            {
                public abstract class TypeHandler<T>
                {
                    public abstract void SetValue(System.Data.IDbDataParameter parameter, T? value);
                    public abstract T? Parse(object value);
                }

                public static void AddTypeHandler<T>(TypeHandler<T> handler) { }
            }
        }
        """;
}
