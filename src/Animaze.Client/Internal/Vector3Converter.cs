using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Animaze.Client.Internal;

/// <summary>Reads and writes a vector as an array of three numbers.</summary>
internal sealed class Vector3Converter : JsonConverter<Vector3>
{
    /// <inheritdoc/>
    public override Vector3 Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    )
    {
        Span<float> numbers = stackalloc float[3];
        NumberArray.Read(ref reader, numbers);
        return new Vector3(numbers);
    }

    /// <inheritdoc/>
    public override void Write(
        Utf8JsonWriter writer,
        Vector3 value,
        JsonSerializerOptions options
    ) => NumberArray.Write(writer, [value.X, value.Y, value.Z]);
}
