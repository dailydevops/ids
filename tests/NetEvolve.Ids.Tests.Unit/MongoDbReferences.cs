namespace NetEvolve.Ids.Tests.Unit;

using Microsoft.CodeAnalysis;

/// <summary>
/// References for the MongoDB tests. MongoDB.Bson itself is a synthetic stand-in: the generator only detects
/// <c>MongoDB.Bson.Serialization.IBsonSerializer&lt;T&gt;</c> in the assembly <c>MongoDB.Bson</c> and the
/// <c>BsonSerializerAttribute</c> a user applied; the stand-in offers the members the emitted code uses. The emitted code runs
/// against the real package in the integration tests.
/// </summary>
internal static class MongoDbReferences
{
    // The real assembly is not annotated for nullable reference types, which the directive reproduces.
    internal const string Current = """
        #nullable disable
        namespace MongoDB.Bson
        {
            public enum BsonBinarySubType : byte { Binary = 0 }

            public class BsonBinaryData
            {
                public BsonBinaryData(byte[] bytes, BsonBinarySubType subType) { Bytes = bytes; }
                public byte[] Bytes { get; }
            }

            public interface IBsonWriter { void WriteBinaryData(BsonBinaryData binaryData); }

            public interface IBsonReader { BsonBinaryData ReadBinaryData(); }
        }
        namespace MongoDB.Bson.Serialization
        {
            public struct BsonSerializationArgs { }

            public struct BsonDeserializationArgs { }

            public class BsonSerializationContext { public MongoDB.Bson.IBsonWriter Writer { get; } }

            public class BsonDeserializationContext { public MongoDB.Bson.IBsonReader Reader { get; } }

            public interface IBsonSerializer<TValue>
            {
                void Serialize(BsonSerializationContext context, BsonSerializationArgs args, TValue value);
                TValue Deserialize(BsonDeserializationContext context, BsonDeserializationArgs args);
            }

            public interface IIdGenerator
            {
                object GenerateId(object container, object document);
                bool IsEmpty(object id);
            }

            public static class BsonSerializer
            {
                public static IBsonSerializer<T> LookupSerializer<T>() => null;
                public static bool TryRegisterSerializer<T>(IBsonSerializer<T> serializer) => true;
                public static IIdGenerator LookupIdGenerator(System.Type type) => null;
                public static void RegisterIdGenerator(System.Type type, IIdGenerator generator) { }
            }
        }
        namespace MongoDB.Bson.Serialization.Serializers
        {
            public abstract class SerializerBase<TValue> : MongoDB.Bson.Serialization.IBsonSerializer<TValue>
            {
                public abstract TValue Deserialize(
                    MongoDB.Bson.Serialization.BsonDeserializationContext context,
                    MongoDB.Bson.Serialization.BsonDeserializationArgs args
                );

                public abstract void Serialize(
                    MongoDB.Bson.Serialization.BsonSerializationContext context,
                    MongoDB.Bson.Serialization.BsonSerializationArgs args,
                    TValue value
                );
            }
        }
        namespace MongoDB.Bson.Serialization.Attributes
        {
            [System.AttributeUsage(System.AttributeTargets.All)]
            public sealed class BsonSerializerAttribute(System.Type serializerType) : System.Attribute { }
        }
        """;

    /// <summary>The real <c>MongoDB.Bson</c>, which the test host loads: the emitted code compiles against it.</summary>
    internal static IEnumerable<MetadataReference> Real() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path =>
                Path.GetFileName(path) is "MongoDB.Bson.dll" or "System.Runtime.dll" or "System.Collections.dll"
            )
            .Select(path => MetadataReference.CreateFromFile(path));

    /// <summary>The real <c>ByteAether.Ulid</c>.</summary>
    internal static IEnumerable<MetadataReference> Ulid() => MessagePackReferences.Ulid();
}
