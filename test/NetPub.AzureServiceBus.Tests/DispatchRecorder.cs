namespace NetPub.AzureServiceBus.Tests;

public sealed class DispatchRecorder
{
    private readonly List<string> _received = [];

    public IReadOnlyList<string> Received => _received;

    public void Record(string subscriberName) => _received.Add(subscriberName);
}