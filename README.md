# NetPub

NetPub is a small, **Native AOT friendly** publish/subscribe layer on top of Azure Service Bus and
in-memory subscriber registrations.

You describe your messaging topology with attributes, and a set of Roslyn **incremental source
generators** writes the plumbing at compile time:

* the provider-specific subscriber implementation of your handler,
* the queue/topic/subscription wiring,
* a single `services.AddNetPub(connectionString)` entry point that registers everything.

No reflection, no `MakeGenericType`, no `Activator.CreateInstance`, no assembly scanning at
runtime. Everything the library needs to know is baked into generated C#.

---

## Table of contents

* [Installation](#installation)
* [Quick start](#quick-start)
* [Attribute reference](#attribute-reference)
* [How the topology is resolved](#how-the-topology-is-resolved)
* [Configuration classes](#configuration-classes)
* [Several subscribers on the same message](#several-subscribers-on-the-same-message)
* [Publishing](#publishing)
* [What the generators emit](#what-the-generators-emit)
* [`AddNetPub` overloads and escape hatch](#addnetpub-overloads-and-escape-hatch)
* [Manual configuration without generators](#manual-configuration-without-generators)
* [Diagnostics](#diagnostics)
* [Native AOT](#native-aot)
* [Repository layout](#repository-layout)
* [Building and testing](#building-and-testing)
* [Analyzer release tracking](#analyzer-release-tracking)
* [Releasing](#releasing)

---

## Installation

```shell
dotnet add package NetPub
```

The `NetPub` package ships the runtime assemblies **and** the source generators (under
`analyzers/dotnet/cs`). Installing it is all you need: nothing else has to be referenced or
enabled.

> Analyzers are not transitive in NuGet. If you reference `NetPub.AzureServiceBus` directly
> instead of `NetPub`, you get the runtime API but **not** the generators.

---

## Quick start

### 1. Describe a message

A message is a `record` deriving from `Message<TPayload>`. The base record carries the
correlation id, the producing service and the payload.

```csharp
using NetPub.Contracts.Messaging;

public record OrderCreatedMessage(
    string Id,
    string Source,
    OrderCreatedPayload Payload)
    : Message<OrderCreatedPayload>(Id, Source, Payload);

public record OrderCreatedPayload
{
    public string OrderNumber { get; set; } = string.Empty;

    public decimal Total { get; set; }
}
```

### 2. Declare a subscriber

Write a **partial** class, annotate it, and implement the handler. You never write
`: ISubscriber<OrderCreatedMessage, OrderCreatedPayload>` yourself — the generator adds the base
list for you, so pressing <kbd>Alt</kbd>+<kbd>Enter</kbd> offers to implement
`HandleAsync` with the right signature.

```csharp
using NetPub.Contracts.Messaging;

[HandlesMessage<OrderCreatedMessage>]
[Transport(Transport.Queue)]
public sealed partial class OrderCreatedSubscriber(ILogger<OrderCreatedSubscriber> logger)
{
    public ValueTask HandleAsync(
        OrderCreatedMessage message,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Order {OrderNumber} created", message.Payload.OrderNumber);

        return ValueTask.CompletedTask;
    }
}
```

Subscribers are registered as **scoped** services, so constructor injection works as usual.

### 3. Register everything

```csharp
var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddNetPub(builder.Configuration.GetConnectionString("ServiceBus")!);

await builder.Build().RunAsync();
```

`AddNetPub` is generated in the `NetPub` namespace for the assembly being compiled, and it
already contains every queue, topic, subscription and subscriber declared in that assembly.
On startup NetPub creates the missing entities (idempotently) and starts one processor per
message type.

### 4. Publish

```csharp
using NetPub.Publishing;

public sealed class OrderService(IPublisher publisher)
{
    public ValueTask PlaceOrderAsync(string orderNumber, decimal total) =>
        publisher.PublishAsync(
            new OrderCreatedMessage(
                Guid.NewGuid().ToString("N"),
                "orders-api",
                new OrderCreatedPayload { OrderNumber = orderNumber, Total = total }));
}
```

The destination (queue, topic or in-memory subscriber set) is resolved from the message type, so
there is nothing else to pass.

---

## Attribute reference

All attributes live in `NetPub.Contracts.Messaging`.

| Attribute | Applies to | Required | Default | Purpose |
|---|---|---|---|---|
| `[HandlesMessage<TMessage>]` | `partial class` | yes, on subscribers | – | Marks the class as a subscriber of `TMessage` and drives the generated implementation. |
| `[Transport(Transport.Queue \| Transport.Topic \| Transport.Memory)]` | subscriber class, message record | no | `Queue` | Chooses the transport. On a message record it declares the corresponding entity even when nobody subscribes; `Memory` never creates an Azure entity. |
| `[Provider(MessagingProvider.AzureServiceBus \| MessagingProvider.InMemory)]` | subscriber class | no | `AzureServiceBus` | Selects the messaging provider. In-memory subscribers are registered without an Azure entity. |
| `[SubscriberCount(n)]` | subscriber class | no | `1` | Maximum concurrent handler invocations (`MaxConcurrentCalls`) for the topic processor. |
| `[QueueConfiguration<TMessage>]` | `partial class` | no | – | Marks a class that customises the `CreateQueueOptions` of `TMessage`. |
| `[TopicConfiguration<TMessage>]` | `partial class` | no | – | Marks a class that customises the `CreateTopicOptions` of `TMessage`. |
| `[SubscriberConfiguration<TSubscriber>]` | `partial class` | no | – | Marks a class that customises the `CreateSubscriptionOptions` used by `TSubscriber`. |

Requirements checked at compile time: annotated types must be `partial`, non generic and not
nested; the type argument of `[HandlesMessage<T>]` must derive from `Message<TPayload>`.

---

## How the topology is resolved

For every message type the generator picks **one** entity, using this precedence:

1. `[QueueConfiguration<TMessage>]` / `[TopicConfiguration<TMessage>]` — explicit, and the entity
   name comes from the configuration class.
2. `[Transport(...)]` on the message record — entity named after the message type.
3. The transport declared by the subscribers of that message — entity named after the message
   type.

```csharp
// 1. explicit: queue "netpub-orders"
[QueueConfiguration<OrderCreatedMessage>]
public sealed partial class OrderCreatedQueueConfiguration { /* ... */ }

// 2. publish only: topic "TelemetryMessage", no subscription
[Transport(Transport.Topic)]
public record TelemetryMessage(string Id, string Source, TelemetryPayload Payload)
    : Message<TelemetryPayload>(Id, Source, Payload);

// 3. implicit: topic "AlertMessage" + subscription "AlertMessage"
[HandlesMessage<AlertMessage>]
[Transport(Transport.Topic)]
public sealed partial class AlertSubscriber { /* ... */ }
```

A message can never be bound to both a queue and a topic — that is reported as
[`NETPUB007`](#diagnostics) at compile time.

---

## Configuration classes

A configuration class is a `partial` class with a `Configure` method. The generator adds the
matching interface (`IQueueConfiguration`, `ITopicConfiguration` or `ISubscriptionConfiguration`)
to the base list, and for subscription configurations it also emits
`public static Type GetSubscriberType()`.

```csharp
[QueueConfiguration<OrderCreatedMessage>]
public sealed partial class OrderCreatedQueueConfiguration
{
    public CreateQueueOptions Configure(CreateQueueOptions options)
    {
        options.Name = "netpub-orders";
        options.MaxDeliveryCount = 6;
        options.LockDuration = TimeSpan.FromSeconds(45);

        return options;
    }
}

[TopicConfiguration<CustomerRegisteredMessage>]
public sealed partial class CustomerRegisteredTopicConfiguration
{
    public CreateTopicOptions Configure(CreateTopicOptions options)
    {
        options.Name = "netpub-customers";
        options.SupportOrdering = true;

        return options;
    }
}

[SubscriberConfiguration<CustomerAuditSubscriber>]
public sealed partial class CustomerAuditSubscriptionConfiguration
{
    public CreateSubscriptionOptions Configure(CreateSubscriptionOptions options)
    {
        options.SubscriptionName = "netpub-customers-audit";
        options.MaxDeliveryCount = 7;

        return options;
    }
}
```

> **Mutate the instance you receive.** The generated code invokes `Configure(options)` for its
> side effects and ignores the returned reference, so returning a brand new object has no effect.
>
> `CreateSubscriptionOptions.TopicName` is always overwritten with the resolved topic name, so
> you cannot desynchronise a subscription from its topic.

Only one queue/topic configuration class per message type is allowed
([`NETPUB008`](#diagnostics)).

---

## Several subscribers on the same message

Multiple subscriber classes can handle the same message type. They share a single Service Bus
entity (one queue, or one topic subscription) and **every** handler is invoked for each received
message.

```csharp
[HandlesMessage<CustomerRegisteredMessage>]
[Transport(Transport.Topic)]
[SubscriberCount(4)]
public sealed partial class CustomerAuditSubscriber { /* ... */ }

[HandlesMessage<CustomerRegisteredMessage>]
[Transport(Transport.Topic)]
public sealed partial class CustomerWelcomeSubscriber { /* ... */ }
```

Both classes are resolved from the same DI scope and awaited in sequence. When the counts differ,
the highest `[SubscriberCount]` wins for the processor concurrency.

---

## Publishing

`IPublisher` is registered as a singleton:

```csharp
public interface IPublisher
{
    ValueTask PublishAsync<TMessage>(TMessage message, CancellationToken cancellationToken = default)
        where TMessage : class, IMessage;

    ValueTask PublishAsync<TMessage, TPayload>(TMessage message, CancellationToken cancellationToken = default)
        where TMessage : Message<TPayload>;
}
```

The single type parameter overload is inferred from the argument, so `publisher.PublishAsync(message)`
is normally all you need. Publishing a message with no configured provider throws
`InvalidOperationException`. For manual configuration, call `services.AddPublisher()` after
registering Azure Service Bus and/or in-memory subscribers.

---

## What the generators emit

Three incremental generators run over your compilation.

**`SubscriberGenerator`** — for each `[HandlesMessage<T>]` class:

```csharp
// <auto-generated/>
#nullable enable
namespace MyApp;

public partial class OrderCreatedSubscriber
    : global::NetPub.AzureServiceBus.Subscribing.ISubscriber<
        global::MyApp.OrderCreatedMessage,
        global::MyApp.OrderCreatedPayload>
{
    public static global::System.Type GetMessageType() => typeof(global::MyApp.OrderCreatedMessage);

    public static global::NetPub.Contracts.Shared.SubscriberTransport GetTransport() => /* ... */;

    public static int GetSubscriberCount() => 1;

    public static global::NetPub.AzureServiceBus.Subscribing.ISubscriberConfiguration MakeSubscription(/* ... */) =>
        global::NetPub.AzureServiceBus.Subscribing.SubscriberRegistrationFactory
            .Create<global::MyApp.OrderCreatedMessage, global::MyApp.OrderCreatedPayload>(/* ... */);
}
```

These `static` members implement the `static abstract` members of `ICreatableRegistration`, which
is how NetPub builds a strongly typed registration without any runtime generic instantiation.

For an in-memory subscriber, the generated implementation instead implements
`IInMemorySubscriber<TMessage, TPayload>` and its `MakeSubscription` method creates an
`IInMemorySubscriberConfiguration`. `AddNetPub` passes those registrations to `AddInMemory`;
publishing then uses a typed double-dispatch bridge to resolve and invoke every matching
subscriber.

**`ConfigurationGenerator`** — adds the configuration interface to your `partial` configuration
classes.

**`RegistrationGenerator`** — emits `NetPub.NetPubServiceCollectionExtensions.AddNetPub`. Azure
declarations are passed to `AddAzureServiceBus`, while in-memory declarations are passed to
`AddInMemory`:

```csharp
public static IServiceCollection AddNetPub(
    this IServiceCollection services,
    string connectionString,
    string administrationConnectionString,
    Action<AzureServiceBusConfigurationBuilder> configure) =>
    global::NetPub.AzureServiceBus.DependencyInjectionExtensions.AddAzureServiceBus(
        services,
        connectionString,
        administrationConnectionString,
        builder =>
        {
            builder.AddQueue<global::MyApp.OrderCreatedMessage>(
                options => new global::MyApp.OrderCreatedQueueConfiguration().Configure(options));
            builder.AddTopic<global::MyApp.AlertMessage>(static _ => { });
            builder.AddSubscriber<global::MyApp.OrderCreatedSubscriber>();
            builder.AddSubscriber<global::MyApp.CustomerAuditSubscriber>(
                options => new global::MyApp.CustomerAuditSubscriptionConfiguration().Configure(options));
            configure(builder);
        });
```

When an assembly contains both providers, the generated Azure overload invokes both registration
methods. An in-memory-only assembly also gets a parameterless `services.AddNetPub()` overload.

Nothing is emitted if the assembly declares no NetPub attribute, or if it does not reference
`Microsoft.Extensions.DependencyInjection`.

To inspect the generated files locally:

```shell
dotnet build --no-incremental /p:EmitCompilerGeneratedFiles=true /p:CompilerGeneratedFilesOutputPath=<path outside the project>
```

> Never point `CompilerGeneratedFilesOutputPath` inside the project folder: the files would be
> compiled twice and you would get `CS0111`/`CS1024`.

---

## `AddNetPub` overloads and escape hatch

```csharp
services.AddNetPub(connectionString);
services.AddNetPub(connectionString, configure);
services.AddNetPub(connectionString, administrationConnectionString);
services.AddNetPub(connectionString, administrationConnectionString, configure);
services.AddNetPub();
```

* The two parameter overloads use the same connection string for messaging and for the
  management API. Separate strings are useful when the management endpoint differs, for example
  against the Azure Service Bus emulator.
* The parameterless overload is emitted for assemblies that only declare in-memory subscribers.
* `configure` is invoked **after** every generated registration, so it can add anything the
  generator cannot infer:

```csharp
services.AddNetPub(
    connectionString,
    builder => builder.AddQueue<LegacyMessage>(options => options.Name = "legacy-queue"));
```

---

## Manual configuration without generators

The generators are optional sugar. `AzureServiceBusConfigurationBuilder` and
`InMemoryConfigurationBuilder` are public and can be used directly. Azure subscribers implement
`ISubscriber<TMessage, TPayload>` explicitly, while in-memory subscribers implement
`IInMemorySubscriber<TMessage, TPayload>`:

```csharp
using NetPub.Publishing;

services.AddAzureServiceBus(connectionString, builder =>
{
    builder.AddQueue<OrderCreatedMessage>(options => options.Name = "netpub-orders");
    builder.AddQueueSubscriber<OrderCreatedSubscriber>();

    builder.AddTopic<CustomerRegisteredMessage>(options => options.Name = "netpub-customers");
    builder.AddTopicSubscriber<CustomerAuditSubscriber>(subscriberCount: 4);
});

services.AddInMemory(builder =>
{
    builder.AddSubscriber<InMemorySubscriber>();
});

services.AddPublisher();
```

---

## Diagnostics

| Id | Severity | Meaning |
|---|---|---|
| `NETPUB001` | Error | The annotated type must be declared `partial`. |
| `NETPUB002` | Error | The annotated type must not be generic. |
| `NETPUB003` | Error | The annotated type must not be nested. |
| `NETPUB004` | Error | The handled message must derive from `Message<TPayload>`. |
| `NETPUB005` | Error | The requested messaging provider is not supported. |
| `NETPUB006` | Error | `[SubscriberCount]` must be greater than zero. |
| `NETPUB007` | Error | The same message cannot use both a queue and a topic. |
| `NETPUB008` | Error | A message can only have one entity configuration class. |

---

## Native AOT

NetPub is designed to stay trimmable and AOT safe:

* no `Activator.CreateInstance`, `MakeGenericType` or `MakeGenericMethod`;
* generic instantiations are materialised by generated C#, so the ILC compiler sees them
  statically;
* subscriber metadata is exposed through `static abstract` interface members instead of
  reflection;
* no assembly scanning: the registration list is a compile time constant.

---

## Repository layout

| Project | Description |
|---|---|
| `src/NetPub` | The package users install: facade plus the packaged analyzers. |
| `src/NetPub.Contracts` | Messages, payload contracts and every NetPub attribute. |
| `src/NetPub.AzureServiceBus` | Azure Service Bus dispatcher, topology initializer and configuration builder. |
| `src/NetPub.InMemory` | In-memory subscriber registrations and dependency-injection integration. |
| `src/NetPub.Publishing` | Common publisher and provider routing. |
| `src/NetPub.SourceGenerators` | The three incremental generators (`netstandard2.0`). |
| `test/NetPub.AzureServiceBus.Tests` | Unit tests, no infrastructure required. |
| `test/NetPub.AzureServiceBus.IntegrationTests` | End to end tests on the Azure Service Bus emulator via Testcontainers. |

---

## Building and testing

```shell
dotnet build NetPub.slnx

# unit tests
dotnet test test/NetPub.AzureServiceBus.Tests/NetPub.AzureServiceBus.Tests.csproj

# integration tests (requires a running Docker daemon)
dotnet test test/NetPub.AzureServiceBus.IntegrationTests/NetPub.AzureServiceBus.IntegrationTests.csproj

dotnet pack src/NetPub/NetPub.csproj -c Release
```

The integration suite starts the official `servicebus-emulator` image together with SQL Server,
builds a host through the generated `AddNetPub`, and asserts both the created topology and the
real end to end delivery.

---

## Analyzer release tracking

`src/NetPub.SourceGenerators` contains `AnalyzerReleases.Shipped.md` and
`AnalyzerReleases.Unshipped.md`. They are not documentation: the
`Microsoft.CodeAnalysis.Analyzers` package reads them (they are declared as `AdditionalFiles`) to
enforce that every diagnostic id is tracked, and fails the build with `RS2008` when a descriptor
is missing.

* **`AnalyzerReleases.Unshipped.md`** lists the rules added since the last released version. New
  ids go here, under `### New Rules`.
* **`AnalyzerReleases.Shipped.md`** is the history of published releases. At release time the
  content of the unshipped file is moved under a new `## Release X.Y` heading and the unshipped
  file is emptied.

Both files use the same table format:

```text
Rule ID | Category | Severity | Notes
--------|----------|----------|-------
NETPUB009 | NetPub | Warning | Short description
```

The shipped file additionally supports `### Removed Rules` and `### Changed Rules` sections, so
consumers can see when a rule disappeared or when its default severity changed.

The promotion is a manual release step, but it is scripted:

```shell
pwsh ./scripts/promote-analyzer-release.ps1 -Version 1.0
```

---

## Releasing

1. Add or update the pending rules in `AnalyzerReleases.Unshipped.md` if the release introduces
   new diagnostics.
2. Promote them and commit the result:

   ```shell
   pwsh ./scripts/promote-analyzer-release.ps1 -Version 1.0
   git commit -am "Prepare release 1.0"
   ```

3. Publish a GitHub release whose tag is the package version, optionally prefixed with `v`
   (`v1.0.0` and `1.0.0` both produce version `1.0.0`):

   ```shell
   gh release create v1.0.0 --generate-notes
   ```

The `Publish NuGet packages` workflow reacts to the published release, builds, runs the unit
tests, packs the three packages with that version and pushes them to NuGet.org. It also asserts
that `analyzers/dotnet/cs/NetPub.SourceGenerators.dll` is present in the `NetPub` package before
publishing.

Pushes to `master` still publish a `0.0.1-ci.<run number>` prerelease, and
`workflow_dispatch` lets you pick an arbitrary version. The `CI` workflow is the one running the
integration suite, since it needs a Docker daemon.
