namespace NetEvolve.Ids.Declarations;

using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NetEvolve.Ids.Builders;
using NetEvolve.Ids.Infrastructure;

/// <summary>One <c>[IdInstance]</c> of an ID. It holds strings only, so the incremental pipeline can compare it.</summary>
/// <param name="Name">The name as written, without an escape.</param>
/// <param name="Value">The C# expression of the raw value, <see langword="null"/> when it cannot be converted (NEID0015).</param>
/// <param name="WrittenValue">The value of the attribute, for the message of NEID0015.</param>
/// <param name="Description">The documentation of the member.</param>
/// <param name="NameError">Why the name cannot be used (NEID0016).</param>
/// <param name="NameFix">The argument that replaces the name, <see langword="null"/> when there is no mechanical fix.</param>
/// <param name="ValueFix">The argument that replaces the value, <see langword="null"/> when there is no mechanical fix.</param>
/// <param name="NameLocation">Location of the name argument, only set for a name error.</param>
/// <param name="ValueLocation">Location of the value argument, only set for a value error.</param>
internal sealed record IdInstance(
    string Name,
    string? Value,
    string WrittenValue,
    string? Description,
    InstanceNameError NameError,
    string? NameFix,
    string? ValueFix,
    SourceLocation NameLocation,
    SourceLocation ValueLocation
)
{
    internal const string AttributeName = "IdInstanceAttribute";

    /// <summary>Whether the member is generated.</summary>
    internal bool IsValid => Value is not null && NameError == InstanceNameError.None;

    /// <summary>The instance has no rule violation, or its copy without positions.</summary>
    internal IdInstance WithoutLocations() =>
        IsValid ? this : this with { NameLocation = SourceLocation.None, ValueLocation = SourceLocation.None };

    // Members the generated code declares, inherits without hiding them by accident, or calls by their simple name.
    private static readonly HashSet<string> _reserved = new(StringComparer.Ordinal)
    {
        "_value",
        "Value",
        "Empty",
        "IsEmpty",
        "Equals",
        "CompareTo",
        "GetHashCode",
        "ToString",
        "TryFormat",
        "Parse",
        "TryParse",
        "op_Equality",
        "op_Inequality",
        "op_LessThan",
        "op_LessThanOrEqual",
        "op_GreaterThan",
        "op_GreaterThanOrEqual",
        "op_Explicit",
        "GetType",
        "ReferenceEquals",
        "MemberwiseClone",
        "Finalize",
        "ArgumentNullException",
        "Encoding",
        "MemoryExtensions",
        "OperationStatus",
        "Utf8",
        "EfCoreValueConverter",
        "DapperTypeHandler",
        "SystemTextJsonConverter",
        "NewtonsoftJsonConverter",
        "TypeConverter",
        "MessagePackFormatter",
        "OrleansCodec",
        "OrleansCopier",
    };

    // What an ID with Validate declares in addition.
    private static readonly HashSet<string> _validationMembers = new(StringComparer.Ordinal)
    {
        "__ValidationError",
        "__UnlessPreset",
        "__ThrowInvalidValue",
        "__FromParsed",
        "__ThrowInvalidText",
    };

    /// <summary>The instances in the order of their attributes.</summary>
    internal static EquatableArray<IdInstance> Create(
        INamedTypeSymbol type,
        IdDeclaration declaration,
        List<AttributeData> attributes,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var result = ImmutableArray.CreateBuilder<IdInstance>(attributes.Count);
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var attribute in attributes)
        {
            // Anything else is a compiler error already.
            if (
                attribute.ConstructorArguments is not { Length: 2 } arguments
                || arguments[1].Kind == TypedConstantKind.Error
                || attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken)
                    is not AttributeSyntax { ArgumentList: { } list }
            )
            {
                continue;
            }

            var name = arguments[0].Value as string ?? string.Empty;
            var raw = arguments[1].Kind == TypedConstantKind.Primitive ? arguments[1].Value : null;
            var value = Convert(declaration, raw);

            var error = InstanceNameError.None;
            string? nameFix = null;
            if (!SyntaxFacts.IsValidIdentifier(name))
            {
                error = InstanceNameError.Invalid;
                if (Suggest(name) is { } suggestion && !IsUsed(type, declaration, suggestion, null))
                {
                    nameFix = SymbolDisplay.FormatLiteral(suggestion, quote: true);
                }
            }
            else if (IsUsed(type, declaration, name, null))
            {
                error = InstanceNameError.Used;
            }
            else if (!names.Add(name))
            {
                error = InstanceNameError.Duplicate;
            }

            var description = attribute.NamedArguments.FirstOrDefault(static a => a.Key == "Description").Value;
            result.Add(
                new IdInstance(
                    name,
                    value,
                    value is null ? arguments[1].ToCSharpString() : string.Empty,
                    description.Kind == TypedConstantKind.Primitive ? description.Value as string : null,
                    error,
                    nameFix,
                    value is null && raw is string text ? Literal(declaration, text) : null,
                    error == InstanceNameError.None ? SourceLocation.None : Argument(list, "name", 0),
                    value is null ? Argument(list, "value", 1) : SourceLocation.None
                )
            );
        }

        return new EquatableArray<IdInstance>(result.ToImmutable());
    }

    /// <summary>
    /// Whether <paramref name="name"/> is taken by the type, a generated member or a member of the user, apart from
    /// <paramref name="except"/>.
    /// </summary>
    internal static bool IsUsed(INamedTypeSymbol type, IdDeclaration declaration, string name, ISymbol? except)
    {
        if (
            name == type.Name
            || _reserved.Contains(name)
            || (name == "New" && (declaration.BackingIsUlid || declaration.BackingType == "global::System.Guid"))
            || (name == "TryCreate" && declaration.HasHook)
            || (declaration.HasValidate && _validationMembers.Contains(name))
        )
        {
            return true;
        }

        var members = type.GetMembers(name);
        if (members.IsEmpty)
        {
            return false;
        }

        // The compilation of an analyzer holds the generated members too.
        var generated = GeneratedSource.GetHintName(declaration, "Id");
        return members.Any(member =>
            !SymbolEqualityComparer.Default.Equals(member, except)
            && member.DeclaringSyntaxReferences.Any(reference =>
                !reference.SyntaxTree.FilePath.EndsWith(generated, StringComparison.Ordinal)
            )
        );
    }

    /// <summary>The C# expression of the raw value, <see langword="null"/> when the constant does not fit.</summary>
    internal static string? Convert(IdDeclaration declaration, object? value)
    {
        var type = declaration.BackingType;
        if (declaration.BackingIsUlid)
        {
            return value is string ulid ? UlidExpression(ulid) : null;
        }

        return type switch
        {
            "string" => value is string text ? SymbolDisplay.FormatLiteral(text, quote: true) : null,
            "global::System.Guid" => value is string guid && Guid.TryParse(guid, out var parsed)
                ? BytesExpression("new global::System.Guid", parsed.ToByteArray())
                : null,
            _ => value is byte or sbyte or short or ushort or int or uint or long or ulong
                ? Number(type, System.Convert.ToDecimal(value, CultureInfo.InvariantCulture))
                : null,
        };
    }

    // The cast keeps a constructor of the user for another type out of the overload resolution.
    private static string? Number(string type, decimal number)
    {
        var (minimum, maximum) = type switch
        {
            "byte" => ((decimal)byte.MinValue, (decimal)byte.MaxValue),
            "sbyte" => (sbyte.MinValue, sbyte.MaxValue),
            "short" => (short.MinValue, short.MaxValue),
            "ushort" => (ushort.MinValue, ushort.MaxValue),
            "int" => (int.MinValue, int.MaxValue),
            "uint" => (uint.MinValue, uint.MaxValue),
            "long" => (long.MinValue, long.MaxValue),
            _ => (ulong.MinValue, ulong.MaxValue),
        };
        if (number < minimum || number > maximum)
        {
            return null;
        }

        var text = number.ToString(CultureInfo.InvariantCulture);
        return type == "int" ? text : $"({type}){text}";
    }

    // A numeric text of an integer ID becomes the literal.
    private static string? Literal(IdDeclaration declaration, string text) =>
        IdSourceBuilder.IntegerTypes.Contains(declaration.BackingType)
        && decimal.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number)
        && Number(declaration.BackingType, number) is not null
            ? number.ToString(CultureInfo.InvariantCulture)
            : null;

    // Constant bytes are static data of the assembly: nothing is allocated, and unlike the constructor with eleven numbers
    // the JIT folds the value.
    // One builder, so no string per byte: the transform runs again for every ID on every change of the compilation.
    private static string BytesExpression(string create, byte[] bytes)
    {
        const string Hex = "0123456789abcdef";
        var text = new StringBuilder(create.Length + 64 + (bytes.Length * 6));
        _ = text.Append(create).Append("((global::System.ReadOnlySpan<byte>)new byte[] { ");
        for (var i = 0; i < bytes.Length; i++)
        {
            _ = text.Append(i == 0 ? "0x" : ", 0x").Append(Hex[bytes[i] >> 4]).Append(Hex[bytes[i] & 15]);
        }

        return text.Append(" })").ToString();
    }

    // 26 characters of Crockford's base32, 130 bits of which the first two are zero. The generator has no reference to
    // the Ulid library; the bytes are data in the assembly, nothing is parsed or allocated at run time.
    private static string? UlidExpression(string text)
    {
        const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
        if (text.Length != 26 || text[0] > '7')
        {
            return null;
        }

        var bytes = new byte[16];
        foreach (var character in text)
        {
            var carry = Alphabet.IndexOf(char.ToUpperInvariant(character));
            if (carry < 0)
            {
                return null;
            }

            for (var i = bytes.Length - 1; i >= 0; i--)
            {
                carry += bytes[i] << 5;
                bytes[i] = (byte)carry;
                carry >>= 8;
            }
        }

        return BytesExpression("global::ByteAether.Ulid.Ulid.New", bytes);
    }

    // "not valid" becomes "NotValid", "1st" becomes "_1st".
    private static string? Suggest(string name)
    {
        var words = new string([.. name.Select(static c => SyntaxFacts.IsIdentifierPartCharacter(c) ? c : ' ')]).Split(
            [' '],
            StringSplitOptions.RemoveEmptyEntries
        );
        if (words.Length == 0)
        {
            return null;
        }

        var joined =
            words.Length == 1
                ? words[0]
                : string.Concat(words.Select(static w => char.ToUpperInvariant(w[0]) + w.Substring(1)));
        return SyntaxFacts.IsIdentifierStartCharacter(joined[0]) ? joined : $"_{joined}";
    }

    private static SourceLocation Argument(AttributeArgumentListSyntax list, string parameter, int position)
    {
        var arguments = list.Arguments.Where(static a => a.NameEquals is null).ToArray();
        var argument = Array.Find(arguments, a => a.NameColon?.Name.Identifier.ValueText == parameter)
            ?? arguments[position];
        return IdDeclarationFactory.ToSourceLocation(argument.Expression);
    }
}
