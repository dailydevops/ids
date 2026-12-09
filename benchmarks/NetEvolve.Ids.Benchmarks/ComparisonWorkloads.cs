namespace NetEvolve.Ids.Benchmarks;

using System.Buffers;
using System.Runtime.CompilerServices;
using System.Text.Json;

/// <summary>
/// The loops of the comparison benchmarks, generic over the type under test and inlined into every benchmark method,
/// so each library runs exactly the same code against its own type.
/// </summary>
internal static class ComparisonWorkloads
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Equal<T>(T[] left, T[] right)
        where T : IEquatable<T>
    {
        var result = 0;
        for (var i = 0; i < left.Length; i++)
        {
            result += left[i].Equals(right[i]) ? 1 : 0;
        }
        return result;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Hash<T>(T[] values)
        where T : notnull
    {
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            result += values[i].GetHashCode();
        }
        return result;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Lookup<T>(Dictionary<T, int> table, T[] keys)
        where T : notnull
    {
        var result = 0;
        for (var i = 0; i < keys.Length; i++)
        {
            result += table[keys[i]];
        }
        return result;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int FormatChars<T>(T[] values, char[] destination)
        where T : ISpanFormattable
    {
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            _ = values[i].TryFormat(destination, out var written, default, null);
            result += written;
        }
        return result;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int FormatBytes<T>(T[] values, byte[] destination)
        where T : IUtf8SpanFormattable
    {
        var result = 0;
        for (var i = 0; i < values.Length; i++)
        {
            _ = values[i].TryFormat(destination, out var written, default, null);
            result += written;
        }
        return result;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Parse<T>(string[] texts, T[] results)
        where T : ISpanParsable<T>
    {
        for (var i = 0; i < texts.Length; i++)
        {
            results[i] = T.Parse(texts[i].AsSpan(), null);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Read<T>(byte[] json, ref T sink) => sink = JsonSerializer.Deserialize<T>(json)!;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Write<T>(Utf8JsonWriter writer, ArrayBufferWriter<byte> buffer, T value)
    {
        buffer.Clear();
        writer.Reset(buffer);
        JsonSerializer.Serialize(writer, value);
        writer.Flush();
        return buffer.WrittenCount;
    }
}
