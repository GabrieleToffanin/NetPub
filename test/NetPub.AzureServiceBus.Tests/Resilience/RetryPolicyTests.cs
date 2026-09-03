using NetPub.Contracts.Resilience;

namespace NetPub.AzureServiceBus.Tests.Resilience;

public sealed class RetryPolicyTests
{
    [Fact]
    public void Constructor_ShouldRejectNonPositiveAttempts()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new RetryPolicy(0, TimeSpan.FromMilliseconds(1), TimeSpan.FromSeconds(1)));
    }

    [Fact]
    public void Constructor_ShouldRejectMaxDelayLowerThanInitialDelay()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new RetryPolicy(3, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(1)));
    }

    [Theory]
    [InlineData(1, 100)]
    [InlineData(2, 200)]
    [InlineData(3, 400)]
    [InlineData(4, 800)]
    public void GetDelay_ShouldDoubleAfterEveryFailedAttempt(int failedAttempts, int expectedMilliseconds)
    {
        var policy = new RetryPolicy(10, TimeSpan.FromMilliseconds(100), TimeSpan.FromSeconds(30));

        Assert.Equal(TimeSpan.FromMilliseconds(expectedMilliseconds), policy.GetDelay(failedAttempts));
    }

    [Fact]
    public void GetDelay_ShouldBeCappedAtMaxDelay()
    {
        var policy = new RetryPolicy(10, TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(250));

        Assert.Equal(TimeSpan.FromMilliseconds(250), policy.GetDelay(3));
        Assert.Equal(TimeSpan.FromMilliseconds(250), policy.GetDelay(60));
    }

    [Fact]
    public void GetDelay_ShouldRejectZeroFailedAttempts()
    {
        var policy = new RetryPolicy(3, TimeSpan.FromMilliseconds(100), TimeSpan.FromSeconds(1));

        Assert.Throws<ArgumentOutOfRangeException>(() => policy.GetDelay(0));
    }
}
