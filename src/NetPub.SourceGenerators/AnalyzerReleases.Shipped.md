; Shipped analyzer releases
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

## Release 1.0

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
NETPUB001 | NetPub | Error | Subscriber type must be partial
NETPUB002 | NetPub | Error | Subscriber type must not be generic
NETPUB003 | NetPub | Error | Subscriber type must not be nested
NETPUB004 | NetPub | Error | Handled message must derive from Message&lt;TPayload&gt;
NETPUB005 | NetPub | Error | Messaging provider is not supported
NETPUB006 | NetPub | Error | Subscriber count must be greater than zero
NETPUB007 | NetPub | Error | Message cannot use both a queue and a topic
NETPUB008 | NetPub | Error | Message must have a single entity configuration

## Release 1.1

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
NETPUB009 | NetPub | Error | Configuration class requires a remote messaging provider
NETPUB010 | NetPub | Error | Retry policy is invalid
