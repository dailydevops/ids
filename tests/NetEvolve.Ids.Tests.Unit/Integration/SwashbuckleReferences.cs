namespace NetEvolve.Ids.Tests.Unit.Integration;

/// <summary>
/// Synthetic stand-ins for Swashbuckle.AspNetCore.SwaggerGen. The generator detects the type of the options and the
/// <c>MapType</c> overload that takes the schema of Microsoft.OpenApi 2 and later.
/// </summary>
internal static class SwashbuckleReferences
{
    /// <summary>Swashbuckle.AspNetCore 10 and later: <c>MapType</c> takes a <c>Func&lt;IOpenApiSchema&gt;</c>.</summary>
    internal const string Current = """
        namespace Microsoft.OpenApi { public interface IOpenApiSchema { } }
        namespace Swashbuckle.AspNetCore.SwaggerGen { public class SwaggerGenOptions { } }
        namespace Microsoft.Extensions.DependencyInjection
        {
            public static class SwaggerGenOptionsExtensions
            {
                public static void MapType<T>(
                    this Swashbuckle.AspNetCore.SwaggerGen.SwaggerGenOptions options,
                    System.Func<Microsoft.OpenApi.IOpenApiSchema> schemaFactory
                ) { }
            }
        }
        """;

    /// <summary>Swashbuckle.AspNetCore 9 and older: <c>MapType</c> takes a <c>Func&lt;OpenApiSchema&gt;</c> of Microsoft.OpenApi 1.</summary>
    internal const string Legacy = """
        namespace Microsoft.OpenApi.Models { public class OpenApiSchema { } }
        namespace Swashbuckle.AspNetCore.SwaggerGen { public class SwaggerGenOptions { } }
        namespace Microsoft.Extensions.DependencyInjection
        {
            public static class SwaggerGenOptionsExtensions
            {
                public static void MapType<T>(
                    this Swashbuckle.AspNetCore.SwaggerGen.SwaggerGenOptions options,
                    System.Func<Microsoft.OpenApi.Models.OpenApiSchema> schemaFactory
                ) { }
            }
        }
        """;
}
