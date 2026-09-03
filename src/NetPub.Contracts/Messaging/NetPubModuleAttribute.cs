namespace NetPub.Contracts.Messaging;

/// <summary>
/// Marks the generated registration module of an assembly.
/// </summary>
/// <remarks>
/// The source generator emits one module per assembly declaring NetPub attributes and annotates
/// the assembly with this attribute. The generated <c>AddNetPub</c> of a referencing assembly
/// discovers those modules and registers their declarations too, so a single call wires up every
/// project of the solution. This attribute is not meant to be applied by hand.
/// </remarks>
/// <param name="moduleType">The generated static module type.</param>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false, Inherited = false)]
public sealed class NetPubModuleAttribute(Type moduleType) : Attribute
{
    public Type ModuleType { get; } = moduleType;
}
