namespace NetPub.Contracts.Messaging;

/// <summary>
/// A message whose subscriber produces a result, sent through
/// <c>NetPub.Publishing.ISender.SendAsync</c> instead of being published.
/// </summary>
/// <typeparam name="TResult">The type returned by the single subscriber of the message.</typeparam>
/// <remarks>
/// The interface is deliberately invariant: <typeparamref name="TResult"/> is inferred at the call
/// site and used to select the typed dispatch bridge, so a covariant match would resolve a
/// registration that cannot be cast back.
/// </remarks>
public interface IMessage<TResult> : IMessage;
