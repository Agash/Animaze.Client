using System.Globalization;
using System.Text.Json;

namespace Animaze.Client.Internal;

/// <summary>Reads and writes an array of a known count of numbers.</summary>
internal static class NumberArray
{
    public static void Read(ref Utf8JsonReader reader, scoped Span<float> numbers)
    {
        bool isRead = reader.TokenType is JsonTokenType.StartArray;
        for (int i = 0; isRead && i < numbers.Length; i++)
        {
            isRead = reader.Read() && reader.TokenType is JsonTokenType.Number;
            numbers[i] = isRead ? reader.GetSingle() : 0;
        }

        if (!isRead || !reader.Read() || reader.TokenType is not JsonTokenType.EndArray)
        {
            throw new JsonException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Expected an array of {numbers.Length} numbers."
                )
            );
        }
    }

    public static void Write(Utf8JsonWriter writer, ReadOnlySpan<float> numbers)
    {
        writer.WriteStartArray();
        foreach (float number in numbers)
        {
            writer.WriteNumberValue(number);
        }

        writer.WriteEndArray();
    }
}
