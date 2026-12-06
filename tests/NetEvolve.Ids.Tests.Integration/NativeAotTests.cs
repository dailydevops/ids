namespace NetEvolve.Ids.Tests.Integration;

using System.Diagnostics;
using System.Reflection;
using System.Text.RegularExpressions;

public partial class NativeAotTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Text.Json;
        using System.Text.Json.Serialization;
        using NetEvolve.Ids;

        [Id<int>] public partial struct IntId;
        [Id<long>] public partial struct LongId;
        [Id<Guid>] public partial struct GuidId;

        public sealed class Order
        {
            public IntId Int { get; set; }
            public LongId Long { get; set; }
            public GuidId Guid { get; set; }
            public IntId? Missing { get; set; }
            public Dictionary<GuidId, IntId> Map { get; set; } = [];
        }

        [JsonSerializable(typeof(Order))]
        internal sealed partial class OrderContext : JsonSerializerContext;

        public static class Entry
        {
            public static int Main()
            {
                var guid = new Guid("7f9619ff-8b86-d011-b42d-00c04fc964ff");
                var order = new Order
                {
                    Int = new IntId(42),
                    Long = new LongId(42L),
                    Guid = new GuidId(guid),
                    Map = { [new GuidId(guid)] = new IntId(7) },
                };

                // The serializer generator of the context does not see the converter attribute that another generator
                // adds to the IDs, so the converters are registered with the options of the context.
                var context = new OrderContext(
                    new JsonSerializerOptions
                    {
                        Converters =
                        {
                            new IntId.SystemTextJsonConverter(),
                            new LongId.SystemTextJsonConverter(),
                            new GuidId.SystemTextJsonConverter(),
                        },
                    }
                );
                var json = JsonSerializer.Serialize(order, context.Order);
                var back = JsonSerializer.Deserialize(json, context.Order)!;
                var ok = json == "{\"Int\":42,\"Long\":42,\"Guid\":\"7f9619ff-8b86-d011-b42d-00c04fc964ff\",\"Missing\":null,"
                        + "\"Map\":{\"7f9619ff-8b86-d011-b42d-00c04fc964ff\":7}}"
                    && back.Int == order.Int
                    && back.Long == order.Long
                    && back.Guid == order.Guid
                    && back.Missing is null
                    && back.Map[new GuidId(guid)] == new IntId(7);

                Console.WriteLine(json);
                return ok ? 0 : 1;
            }
        }
        """;

    // Publishing with the native toolchain takes a while: the runtime pack is restored and the code is compiled.
    [Test]
    [Timeout(600_000)]
    public async Task Converter_PublishedAsNativeAot_HasNoTrimWarningsAndRoundTripsThroughJsonSerializerContext(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var consumer = Directory.CreateTempSubdirectory("NetEvolve.Ids.Aot").FullName;
        try
        {
            await File.WriteAllTextAsync(
                Path.Combine(consumer, "Consumer.csproj"),
                $"""
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <OutputType>Exe</OutputType>
                    <TargetFramework>net{Environment.Version.Major}.0</TargetFramework>
                    <PublishAot>true</PublishAot>
                    <IsTrimmable>true</IsTrimmable>
                    <EnableTrimAnalyzer>true</EnableTrimAnalyzer>
                    <EnableAotAnalyzer>true</EnableAotAnalyzer>
                    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
                  </PropertyGroup>
                  <ItemGroup>
                    <ProjectReference Include="{Metadata(
                    "GeneratorVariantProject"
                )}" OutputItemType="Analyzer" ReferenceOutputAssembly="false" />
                  </ItemGroup>
                </Project>
                """,
                cancellationToken
            );
            await File.WriteAllTextAsync(Path.Combine(consumer, "Program.cs"), Program, cancellationToken);

            var (publishExitCode, publishLog) = await RunAsync(
                "dotnet",
                [
                    "publish",
                    consumer,
                    "--configuration",
                    Metadata("Configuration"),
                    "--output",
                    Path.Combine(consumer, "out"),
                ],
                cancellationToken
            );

            _ = await Assert.That(publishLog).DoesNotMatch(TrimOrAotWarning());
            _ = await Assert.That(publishExitCode).IsEqualTo(0);

            var (runExitCode, _) = await RunAsync(Path.Combine(consumer, "out", "Consumer"), [], cancellationToken);

            _ = await Assert.That(runExitCode).IsEqualTo(0);
        }
        finally
        {
            Directory.Delete(consumer, recursive: true);
        }
    }

    [GeneratedRegex(@"\bIL[23]\d{3}\b")]
    private static partial Regex TrimOrAotWarning();

    internal static async Task<(int ExitCode, string Log)> RunAsync(
        string fileName,
        string[] arguments,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var process = Process.Start(
            new ProcessStartInfo(fileName, arguments) { RedirectStandardOutput = true, UseShellExecute = false }
        )!;
        var log = await process.StandardOutput.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        return (process.ExitCode, log);
    }

    internal static string Metadata(string key) =>
        typeof(NativeAotTests)
            .Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(attribute => attribute.Key == key)
            .Value!;
}
