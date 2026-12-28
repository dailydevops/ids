namespace NetEvolve.Ids.Tests.Unit.Generator;

using System.Reflection;
using NetEvolve.Ids.Declarations;

public class DeclaredMemberKeyTests
{
    [Test]
    [Arguments("void A() { }", "M:A()")]
    [Arguments("void A(int a) { }", "M:A(int)")]
    [Arguments("void A(int a, string b, System.Guid c) { }", "M:A(int,string,global::System.Guid)")]
    [Arguments("void A(object a, bool b, byte c, sbyte d) { }", "M:A(object,bool,byte,sbyte)")]
    [Arguments("void A(short a, ushort b, uint c, long d, ulong e) { }", "M:A(short,ushort,uint,long,ulong)")]
    [Arguments("void A(char a, float b, double c, decimal d) { }", "M:A(char,float,double,decimal)")]
    [Arguments("void A(System.Int32 a, System.String b) { }", "M:A(int,string)")]
    [Arguments("void A(int[] a, string[][] b, int[,] c) { }", "M:A(int[],string[][],int[,])")]
    [Arguments("#nullable enable\nvoid A(int? a, string? b, object?[] c) { }", "M:A(int?,string,object[])")]
    [Arguments("void A(ref int a, out string b, in long c) { b = \"\"; }", "M:A(ref int,out string,in long)")]
    [Arguments(
        "void A(System.Collections.Generic.Dictionary<string, int[]> a) { }",
        "M:A(global::System.Collections.Generic.Dictionary<string, int[]>)"
    )]
    [Arguments("class Inner { } void A(Inner a) { }", "N:Inner|M:A(global::OrderId.Inner)")]
    [Arguments("void A<TFirst, TSecond>(TFirst a, TSecond b) { }", "M:A`2(TFirst,TSecond)")]
    [Arguments("void A(OrderId a, OrderId[] b) { }", "M:A(@self,global::OrderId[])")]
    [Arguments("public static explicit operator int(OrderId a) => 0;", "M:op_Explicit(@self):int")]
    [Arguments("public static implicit operator OrderId(string a) => default;", "M:op_Implicit(string):@self")]
    [Arguments("public OrderId(string a) : this() { }", "M:.ctor(string)")]
    [Arguments("int _a; int B { get; set; } event System.Action C; void D() { }", "N:_a|N:B|N:C|M:D()")]
    public async Task DeclaredMembers_AreKeyedInDeclarationOrder(
        string members,
        string expected,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var keys = Keys($"partial struct OrderId {{\n{members}\n}}", cancellationToken);

        _ = await Assert.That(keys).IsEqualTo(expected);
    }

    [Test]
    public async Task DeclaredMembers_OfAnExplicitImplementation_NameTheInterface(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var keys = Keys(
            "partial struct OrderId : System.IDisposable { void System.IDisposable.Dispose() { } }",
            cancellationToken
        );

        _ = await Assert.That(keys).IsEqualTo("M:global::System.IDisposable.Dispose()");
    }

    [Test]
    public async Task DeclaredMembers_DeclaredTwiceInPartialParts_AreKeyedOnce(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var keys = Keys(
            "partial struct OrderId { int _a; void B(int a) { } }\n"
                + "partial struct OrderId { int _a; void B(int b) { } void B(string a) { } }",
            cancellationToken
        );

        _ = await Assert.That(keys).IsEqualTo("N:_a|M:B(int)|M:B(string)");
    }

    // The keys are built on every change of the compilation. An allocation bound would depend on the Roslyn version, so
    // the calls in the compiled methods are checked instead.
    [Test]
    [Arguments("GetDeclaredMembers")]
    [Arguments("GetMethodKey")]
    public async Task DeclaredMemberKeys_AreBuiltWithoutLinq(string methodName)
    {
        var method = typeof(IdDeclarationFactory).GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Static)!;

        var calls = CalledTypes(method);

        _ = await Assert.That(calls).IsNotEmpty();
        _ = await Assert.That(calls).DoesNotContain("System.Linq.Enumerable");
        _ = await Assert.That(calls).DoesNotContain("System.Linq.ImmutableArrayExtensions");
    }

    private static List<string> CalledTypes(MethodInfo method)
    {
        const byte Call = 0x28;
        const byte CallVirtual = 0x6F;

        var il = method.GetMethodBody()!.GetILAsByteArray()!;
        var result = new List<string>();
        for (var i = 0; i + sizeof(int) < il.Length; i++)
        {
            // A byte inside an operand can look like a call; only tokens of the method tables are resolved.
            if (il[i] is not (Call or CallVirtual) || il[i + 4] is not (0x06 or 0x0A or 0x2B))
            {
                continue;
            }

            var called = method.Module.ResolveMethod(
                BitConverter.ToInt32(il, i + 1),
                method.DeclaringType!.GetGenericArguments(),
                null
            )!;
            result.Add(called.DeclaringType!.FullName!);
        }

        return result;
    }

    private static string Keys(string declaration, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var model = IdPipelineTests
            .Discover("using NetEvolve.Ids;\n[Id<int>] " + declaration, cancellationToken)
            .Single();

        return string.Join("|", model.DeclaredMembers.AsImmutableArray());
    }
}
