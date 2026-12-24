namespace NetEvolve.Ids.Tests.Unit;

using Microsoft.CodeAnalysis;
using NetEvolve.Ids.Tests.Unit.Generator;

/// <summary>The part of Refit's public shape the NEID0017 rule looks at, compiled into an assembly named Refit.</summary>
internal static class RefitStub
{
    public static PortableExecutableReference Reference(string version = "18.0.0.0")
    {
        var source = $$"""
            using System;
            [assembly: System.Reflection.AssemblyVersion("{{version}}")]
            namespace Refit
            {
                public abstract class HttpMethodAttribute : Attribute { protected HttpMethodAttribute(string path) { } }
                public class GetAttribute : HttpMethodAttribute { public GetAttribute(string path) : base(path) { } }
                public class PostAttribute : HttpMethodAttribute { public PostAttribute(string path) : base(path) { } }
                public class PutAttribute : HttpMethodAttribute { public PutAttribute(string path) : base(path) { } }
                public class PatchAttribute : HttpMethodAttribute { public PatchAttribute(string path) : base(path) { } }
                public class PathPrefixAttribute : Attribute { public PathPrefixAttribute(string prefix) { } }
                public class MultipartAttribute : Attribute { }
                public class AliasAsAttribute : Attribute { public AliasAsAttribute(string name) { } }
                public class QueryAttribute : Attribute
                {
                    public QueryAttribute() { }
                    public QueryAttribute(CollectionFormat collectionFormat) { }
                    public string Format { get; set; }
                    public bool TreatAsString { get; set; }
                }
                public enum CollectionFormat { Csv, Multi }
                public class QueryNameAttribute : Attribute { }
                public class QueryConverterAttribute : Attribute { public QueryConverterAttribute(Type type) { } }
                public class HeaderAttribute : Attribute { public HeaderAttribute(string header) { } }
                public class HeaderCollectionAttribute : Attribute { }
                public enum BodySerializationMethod { Default, Json, UrlEncoded, Serialized }
                public class BodyAttribute : Attribute
                {
                    public BodyAttribute() { }
                    public BodyAttribute(bool buffered) { }
                    public BodyAttribute(BodySerializationMethod serializationMethod) { }
                    public BodyAttribute(BodySerializationMethod serializationMethod, bool buffered) { }
                }
                public class PropertyAttribute : Attribute { }
                public class AuthorizeAttribute : Attribute { }
                public class UrlAttribute : Attribute { }
            }
            """;
        using var stream = new MemoryStream();
        var compilation = GeneratorHarness
            .CreateCompilation("Refit", source)
            .WithOptions(
                GeneratorHarness
                    .CreateOptions(OutputKind.DynamicallyLinkedLibrary)
                    .WithNullableContextOptions(NullableContextOptions.Disable)
            );
        var result = compilation.Emit(stream);
        return result.Success
            ? MetadataReference.CreateFromImage(stream.ToArray())
            : throw new InvalidOperationException(string.Join(Environment.NewLine, result.Diagnostics));
    }
}
