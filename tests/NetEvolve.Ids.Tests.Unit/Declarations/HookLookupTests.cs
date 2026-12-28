namespace NetEvolve.Ids.Tests.Unit.Declarations;

using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NetEvolve.Ids.Declarations;
using TUnit.Mocks;

public class HookLookupTests
{
    private const string NormalizeInput = "static int NormalizeInput(int value) => value;";
    private const string Validate = "static string? Validate(int value) => null;";

    // The transform runs for every ID on every change, and asking for a primary constructor walks all constructors.
    [Test]
    [Arguments("", 0)]
    [Arguments(NormalizeInput, 1)]
    [Arguments(Validate, 1)]
    [Arguments(NormalizeInput + Validate, 1)]
    public async Task GetHooks_AsksForAPrimaryConstructor_OnceAndOnlyWithAHook(
        string members,
        int expected,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var compilation = CSharpCompilation.Create(
            "Hooks",
            [CSharpSyntaxTree.ParseText($"struct OrderId {{ {members} }}", cancellationToken: cancellationToken)],
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]
        );
        var type = compilation.GetTypeByMetadataName("OrderId")!;
        var symbol = Mock.Of<INamedTypeSymbol>();
        _ = symbol.GetMembers(Arg.Any<string>()).Returns(name => type.GetMembers(name));
        _ = symbol.InstanceConstructors.Returns(type.InstanceConstructors);

        _ = IdDeclarationFactory.GetHooks(
            symbol.Object,
            compilation.GetSpecialType(SpecialType.System_Int32),
            declaresMembers: true,
            cancellationToken
        );

        symbol.InstanceConstructors.WasCalled(Times.Exactly(expected));
    }
}
