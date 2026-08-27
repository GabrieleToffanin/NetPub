namespace NetPub.Contracts.Messaging;

public interface IMessage
{
    static abstract Type GetPayloadType();
}
