namespace NetEvolve.Ids.Tests.Integration;

using System.Text.RegularExpressions;

/// <summary>
/// The generated formatters in a NativeAOT application with the source-generated resolver of MessagePack 3. The source generator
/// of MessagePack does not see the formatters that another generator emits, so the registration of the IDs supplies them.
/// </summary>
public partial class MessagePackNativeAotTests
{
    private const string Program = """
        using System;
        using MessagePack;
        using MessagePack.Resolvers;
        using NetEvolve.Ids;

        [Id<int>] public partial struct IntId;
        [Id<Guid>] public partial struct GuidId;
        [Id<string>] public partial struct StrId;

        [MessagePackObject]
        public partial class Holder
        {
            [Key(0)] public IntId A { get; set; }
            [Key(1)] public GuidId B { get; set; }
            [Key(2)] public StrId C { get; set; }
        }

        [GeneratedMessagePackResolver]
        public partial class ConsumerResolver { }

        public static class Entry
        {
            public static int Main()
            {
                var guid = new Guid("7f9619ff-8b86-d011-b42d-00c04fc964ff");
                var holder = new Holder { A = new IntId(5), B = new GuidId(guid), C = new StrId("x") };

                // Static resolvers only: the generated one of MessagePack for Holder, the built-in primitives and the IDs.
                var options = MessagePackSerializerOptions
                    .Standard.WithResolver(CompositeResolver.Create(ConsumerResolver.Instance, BuiltinResolver.Instance))
                    .AddConsumerIdFormatters();
                var bytes = MessagePackSerializer.Serialize(holder, options);
                var back = MessagePackSerializer.Deserialize<Holder>(bytes, options);

                var ok = back.A.Value == 5
                    && back.B.Value == guid
                    && back.C.Value == "x"
                    && bytes.Length == 42;

                Console.WriteLine(ok ? "OK " + bytes.Length : "FAIL");
                return ok ? 0 : 1;
            }
        }
        """;

    // Publishing with the native toolchain takes a while: the runtime pack is restored and the code is compiled.
    [Test]
    [Timeout(600_000)]
    public async Task Formatters_PublishedAsNativeAot_HaveNoWarningsAndRoundTripThroughTheGeneratedResolver(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var consumer = Directory.CreateTempSubdirectory("NetEvolve.Ids.MessagePackAot").FullName;
        try
        {
            // MessagePack itself reports trim and AOT warnings for its reflection-based resolvers, so warnings are not errors here.
            // The warnings that point into generated code are what this test is about.
            await File.WriteAllTextAsync(
                Path.Combine(consumer, "Consumer.csproj"),
                $"""
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <OutputType>Exe</OutputType>
                    <TargetFramework>net{Environment.Version.Major}.0</TargetFramework>
                    <PublishAot>true</PublishAot>
                    <EnableTrimAnalyzer>true</EnableTrimAnalyzer>
                    <EnableAotAnalyzer>true</EnableAotAnalyzer>
                  </PropertyGroup>
                  <ItemGroup>
                    <PackageReference Include="MessagePack" Version="{NativeAotTests.Metadata("MessagePackVersion")}" />
                    <Analyzer Include="{NativeAotTests.Metadata("GeneratorVariantAssembly")}" />
                  </ItemGroup>
                </Project>
                """,
                cancellationToken
            );
            await File.WriteAllTextAsync(Path.Combine(consumer, "Program.cs"), Program, cancellationToken);

            var (publishExitCode, publishLog) = await NativeAotTests.RunAsync(
                "dotnet",
                [
                    "publish",
                    consumer,
                    "--configuration",
                    NativeAotTests.Metadata("Configuration"),
                    "--output",
                    Path.Combine(consumer, "out"),
                ],
                cancellationToken
            );

            _ = await Assert.That(publishLog).DoesNotMatch(WarningInGeneratedCode());
            // Every trim or AOT warning, with or without a location and also as the summary of an assembly, is one of MessagePack itself.
            var foreign = publishLog
                .Split('\n')
                .Where(line =>
                    TrimOrAotWarning().IsMatch(line) && !line.Contains("'MessagePack'", StringComparison.Ordinal)
                )
                .ToList();
            _ = await Assert.That(foreign).IsEmpty();
            // Guard against a vacuous check: the warnings of MessagePack are in the log.
            _ = await Assert.That(publishLog).Contains("IL3053");
            _ = await Assert.That(publishExitCode).IsEqualTo(0);

            var (runExitCode, runLog) = await NativeAotTests.RunAsync(
                Path.Combine(consumer, "out", "Consumer"),
                [],
                cancellationToken
            );

            _ = await Assert.That(runExitCode).IsEqualTo(0);
            _ = await Assert.That(runLog).Contains("OK 42");
        }
        finally
        {
            Directory.Delete(consumer, recursive: true);
        }
    }

    [GeneratedRegex(@"\bIL[23]\d{3}\b")]
    private static partial Regex TrimOrAotWarning();

    // A warning of the compiler or the AOT analyzers that points into a generated file.
    [GeneratedRegex(@"\.g\.cs\(\d+,\d+\): warning ")]
    private static partial Regex WarningInGeneratedCode();
}
