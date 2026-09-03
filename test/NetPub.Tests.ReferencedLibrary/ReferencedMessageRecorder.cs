namespace NetPub.Tests.ReferencedLibrary;

public sealed class ReferencedMessageRecorder
{
    private readonly List<string> _received = [];

    public IReadOnlyList<string> Received => _received;

    public void Record(string messageId) => _received.Add(messageId);
}