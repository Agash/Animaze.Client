using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Animaze.Client.Internal;

/// <summary>Reads and writes a quaternion as an array of its X, Y, Z and W.</summary>
internal sealed class QuaternionConverter : JsonConverter<Quaternion>
{
    /// <inheritdoc/>
    public override Quaternion Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    )
    {
        Span<float> numbers = stackalloc float[4];
        NumberArray.Read(ref reader, numbers);
        return new Quaternion(numbers[0], numbers[1], numbers[2], numbers[3]);
    }

    /// <inheritdoc/>
    public override void Write(
        Utf8JsonWriter writer,
        Quaternion value,
        JsonSerializerOptions options
    ) => NumberArray.Write(writer, [value.X, value.Y, value.Z, value.W]);
}
