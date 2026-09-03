using System.Text;
using System.Text.Json;
using NetPub.AzureServiceBus.Tests.Stubs;
using NetPub.Contracts.Serialization;

namespace NetPub.AzureServiceBus.Tests.Serialization;

public sealed class MessageSerializerTests
{
    [Fact]
    public void Serialize_ShouldProduceSameJsonAsSystemTextJson()
    {
        var message = new SampleMessage("id", "source", new SamplePayload { Content = "payload" });

        using var body = MessageSerializer.Serialize(message, MessageSerializer.DefaultOptions);

        Assert.Equal(JsonSerializer.Serialize(message), Encoding.UTF8.GetString(body.Memory.Span));
        Assert.Equal(body.Memory.Length, body.Length);
    }

    [Fact]
    public void Serialize_ShouldRoundTripThroughDeserialize()
    {
        var message = new SampleMessage("id", "source", new SamplePayload { Content = "payload" });

        using var body = MessageSerializer.Serialize(message, MessageSerializer.DefaultOptions);
        var deserialized = MessageSerializer.Deserialize<SampleMessage>(
            body.Memory.Span,
            MessageSerializer.DefaultOptions);

        Assert.Equal(message, deserialized);
    }

    [Fact]
    public void Serialize_ShouldHonourOptionsWhenTheyChangeBetweenCalls()
    {
        var message = new SampleMessage("id", "source", new SamplePayload { Content = "payload" });
        var camelCase = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        var defaultJson = MessageSerializer.SerializeToArray(message, MessageSerializer.DefaultOptions);
        var camelCaseJson = MessageSerializer.SerializeToArray(message, camelCase);
        var defaultJsonAgain = MessageSerializer.SerializeToArray(message, MessageSerializer.DefaultOptions);

        Assert.Contains("\"Content\"", Encoding.UTF8.GetString(defaultJson));
        Assert.Contains("\"content\"", Encoding.UTF8.GetString(camelCaseJson));
        Assert.Equal(defaultJson, defaultJsonAgain);
    }

    [Fact]
    public void Serialize_ShouldHandleBodiesLargerThanTheInitialBuffer()
    {
        var message = new SampleMessage("id", "source", new SamplePayload { Content = new string('x', 100_000) });

        using var body = MessageSerializer.Serialize(message, MessageSerializer.DefaultOptions);

        Assert.Equal(JsonSerializer.Serialize(message), Encoding.UTF8.GetString(body.Memory.Span));
    }

    [Fact]
    public void Serialize_ShouldRemainUsableAfterAConverterFailure()
    {
        var message = new SampleMessage("id", "source", new SamplePayload { Content = "payload" });
        var faulty = new JsonSerializerOptions { Converters = { new ThrowingPayloadConverter() } };

        Assert.Throws<InvalidOperationException>(
            () => MessageSerializer.SerializeToArray(message, faulty));

        var json = MessageSerializer.SerializeToArray(message, MessageSerializer.DefaultOptions);
        Assert.Equal(JsonSerializer.Serialize(message), Encoding.UTF8.GetString(json));
    }

    [Fact]
    public void Serialize_ShouldRejectNullMessage()
    {
        Assert.Throws<ArgumentNullException>(
            () => MessageSerializer.Serialize<SampleMessage>(null!, MessageSerializer.DefaultOptions));
    }

    [Fact]
    public void Deserialize_ShouldWrapJsonExceptions()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => MessageSerializer.Deserialize<SampleMessage>(
                "{not-json"u8,
                MessageSerializer.DefaultOptions));

        Assert.IsType<JsonException>(exception.InnerException);
    }

    [Fact]
    public void Deserialize_ShouldRejectNullLiteral()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => MessageSerializer.Deserialize<SampleMessage>("null"u8, MessageSerializer.DefaultOptions));

        Assert.Contains("deserialized to null", exception.Message);
    }

    private sealed class ThrowingPayloadConverter : System.Text.Json.Serialization.JsonConverter<SamplePayload>
    {
        public override SamplePayload Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options) =>
            throw new NotSupportedException();

        public override void Write(
            Utf8JsonWriter writer,
            SamplePayload value,
            JsonSerializerOptions options) =>
            throw new InvalidOperationException("Converter failed.");
    }
}
