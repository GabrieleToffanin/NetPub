using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace NetPub.Contracts.Serialization;

/// <summary>
/// Serializes messages through <see cref="JsonTypeInfo{T}"/> contracts so that the providers stay
/// trimmable and Native AOT compatible.
/// </summary>
/// <remarks>
/// <para>
/// The contract is resolved from the supplied <see cref="JsonSerializerOptions"/>.
/// <see cref="DefaultOptions"/> uses reflection when the runtime allows it; Native AOT
/// applications must provide options whose <see cref="JsonSerializerOptions.TypeInfoResolverChain"/>
/// contains their <c>JsonSerializerContext</c>.
/// </para>
/// <para>
/// Serialization writes into a pooled buffer through a per-thread <see cref="Utf8JsonWriter"/>, so
/// the steady state allocates nothing besides the JSON produced by user converters. The resolved
/// <see cref="JsonTypeInfo{T}"/> is cached per message type.
/// </para>
/// </remarks>
public static class MessageSerializer
{
    [ThreadStatic]
    private static PooledBufferWriter? t_bufferWriter;

    [ThreadStatic]
    private static Utf8JsonWriter? t_jsonWriter;

    [ThreadStatic]
    private static JsonSerializerOptions? t_jsonWriterOptions;

    /// <summary>
    /// The options used when a provider is not given explicit ones. Contains the reflection based
    /// resolver only when <see cref="JsonSerializer.IsReflectionEnabledByDefault"/> is true.
    /// </summary>
    public static JsonSerializerOptions DefaultOptions { get; } = CreateDefaultOptions();

    /// <summary>
    /// Serializes <paramref name="message"/> into a pooled buffer. The caller owns the returned body
    /// and must dispose it once the transport has consumed it.
    /// </summary>
    public static PooledMessageBody Serialize<TMessage>(TMessage message, JsonSerializerOptions options)
        where TMessage : class
    {
        ArgumentNullException.ThrowIfNull(message);
        var typeInfo = GetTypeInfo<TMessage>(options);

        var bufferWriter = t_bufferWriter ??= new PooledBufferWriter();
        var jsonWriter = RentJsonWriter(bufferWriter, options);

        try
        {
            JsonSerializer.Serialize(jsonWriter, message, typeInfo);
            jsonWriter.Flush();

            return bufferWriter.Detach();
        }
        catch
        {
            bufferWriter.Discard();
            throw;
        }
        finally
        {
            jsonWriter.Reset();
        }
    }

    /// <summary>
    /// Serializes <paramref name="message"/> into a freshly allocated array. Prefer
    /// <see cref="Serialize{TMessage}"/> on hot paths.
    /// </summary>
    public static byte[] SerializeToArray<TMessage>(TMessage message, JsonSerializerOptions options)
        where TMessage : class
    {
        using var body = Serialize(message, options);

        return body.Memory.ToArray();
    }

    public static TMessage Deserialize<TMessage>(
        ReadOnlySpan<byte> utf8Json,
        JsonSerializerOptions options)
        where TMessage : class
    {
        var typeInfo = GetTypeInfo<TMessage>(options);

        try
        {
            return JsonSerializer.Deserialize(utf8Json, typeInfo)
                   ?? throw new InvalidOperationException(
                       $"The message body deserialized to null for message type '{typeof(TMessage).FullName}'.");
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException(
                $"The message body could not be deserialized as '{typeof(TMessage).FullName}'.",
                exception);
        }
    }

    private static Utf8JsonWriter RentJsonWriter(PooledBufferWriter bufferWriter, JsonSerializerOptions options)
    {
        var jsonWriter = t_jsonWriter;
        if (jsonWriter is not null && ReferenceEquals(t_jsonWriterOptions, options))
        {
            jsonWriter.Reset(bufferWriter);

            return jsonWriter;
        }

        jsonWriter?.Dispose();
        jsonWriter = new Utf8JsonWriter(
            bufferWriter,
            new JsonWriterOptions
            {
                Encoder = options.Encoder,
                Indented = options.WriteIndented,
                IndentCharacter = options.IndentCharacter,
                IndentSize = options.IndentSize,
                NewLine = options.NewLine,
                SkipValidation = true
            });

        t_jsonWriter = jsonWriter;
        t_jsonWriterOptions = options;

        return jsonWriter;
    }

    private static JsonTypeInfo<TMessage> GetTypeInfo<TMessage>(JsonSerializerOptions options)
        where TMessage : class
    {
        ArgumentNullException.ThrowIfNull(options);

        var cached = TypeInfoCache<TMessage>.Entry;
        if (cached is not null && ReferenceEquals(cached.Options, options))
        {
            return cached.TypeInfo;
        }

        return ResolveTypeInfo<TMessage>(options);
    }

    private static JsonTypeInfo<TMessage> ResolveTypeInfo<TMessage>(JsonSerializerOptions options)
        where TMessage : class
    {
        if (options.TypeInfoResolver is null)
        {
            EnsureReflectionResolver(options);
        }

        var typeInfo = (JsonTypeInfo<TMessage>)options.GetTypeInfo(typeof(TMessage));
        TypeInfoCache<TMessage>.Entry = new TypeInfoCache<TMessage>.CacheEntry(options, typeInfo);

        return typeInfo;
    }

    /// <summary>
    /// Options created with <c>new JsonSerializerOptions()</c> have no resolver until they are first
    /// used by <see cref="JsonSerializer"/>; mirror that behaviour so plain options keep working.
    /// </summary>
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2026",
        Justification = "The reflection resolver is only populated when the runtime enables reflection based serialization.")]
    [UnconditionalSuppressMessage(
        "AOT",
        "IL3050",
        Justification = "The reflection resolver is only populated when the runtime enables reflection based serialization.")]
    private static void EnsureReflectionResolver(JsonSerializerOptions options)
    {
        if (!JsonSerializer.IsReflectionEnabledByDefault)
        {
            throw new InvalidOperationException(
                "No JsonTypeInfoResolver is configured. Reflection based serialization is disabled " +
                "in this application, so the provider must be configured with JsonSerializerOptions " +
                "whose TypeInfoResolverChain contains a JsonSerializerContext covering the message types.");
        }

        options.MakeReadOnly(populateMissingResolver: true);
    }

    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2026",
        Justification = "The reflection resolver is only created when the runtime enables reflection based serialization.")]
    [UnconditionalSuppressMessage(
        "AOT",
        "IL3050",
        Justification = "The reflection resolver is only created when the runtime enables reflection based serialization.")]
    private static JsonSerializerOptions CreateDefaultOptions()
    {
        var options = new JsonSerializerOptions();
        if (JsonSerializer.IsReflectionEnabledByDefault)
        {
            options.TypeInfoResolver = new DefaultJsonTypeInfoResolver();
        }

        options.MakeReadOnly();

        return options;
    }

    /// <summary>
    /// Single-entry cache keyed on the options instance: a provider always serializes with the same
    /// options, so the lookup degenerates to one reference comparison.
    /// </summary>
    private static class TypeInfoCache<TMessage>
        where TMessage : class
    {
        public static volatile CacheEntry? Entry;

        public sealed record CacheEntry(JsonSerializerOptions Options, JsonTypeInfo<TMessage> TypeInfo);
    }
}