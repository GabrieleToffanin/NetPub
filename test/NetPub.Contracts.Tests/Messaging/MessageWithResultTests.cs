using NetPub.Contracts.Messaging;
using NetPub.Contracts.Tests.Stubs;

namespace NetPub.Contracts.Tests.Messaging;

/// <summary>
/// The shape of <see cref="Message{T, TResult}"/> is what lets the generators and the in-memory
/// provider tell a request apart from a plain message, so it is asserted explicitly.
/// </summary>
public sealed class MessageWithResultTests
{
    [Fact]
    public void MessageWithResult_ShouldAlsoBeAPlainMessage()
    {
        var message = new SampleRequestMessage("id", "source", new SamplePayload { Content = "payload" });

        Assert.IsAssignableFrom<Message<SamplePayload>>(message);
        // IMessage carries a static abstract member, so it cannot appear as a type argument.
        Assert.True(message is IMessage);
        Assert.True(message is IMessage<SampleResult>);
    }

    [Fact]
    public void MessageWithResult_ShouldNotRedeclareTheBaseProperties()
    {
        var message = new SampleRequestMessage("id", "source", new SamplePayload { Content = "payload" });
        Message<SamplePayload> asBaseMessage = message;

        Assert.Equal("id", asBaseMessage.Id);
        Assert.Equal("source", asBaseMessage.Source);
        Assert.Same(message.Payload, asBaseMessage.Payload);
        Assert.Empty(
            typeof(SampleRequestMessage).GetProperties(
                System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.DeclaredOnly));
    }

    [Fact]
    public void GetPayloadType_ShouldBeInheritedFromTheBaseMessage()
    {
        Assert.Equal(typeof(SamplePayload), SampleRequestMessage.GetPayloadType());
    }

    [Fact]
    public void MessageWithResult_ShouldKeepRecordEquality()
    {
        var payload = new SamplePayload { Content = "payload" };

        Assert.Equal(
            new SampleRequestMessage("id", "source", payload),
            new SampleRequestMessage("id", "source", payload));
        Assert.NotEqual(
            new SampleRequestMessage("id", "source", payload),
            new SampleRequestMessage("other", "source", payload));
    }

    [Fact]
    public void PlainMessage_ShouldNotBeSendable()
    {
        var message = new SampleMessage("id", "source", new SamplePayload());

        Assert.False(message is IMessage<SampleResult>);
    }
}
