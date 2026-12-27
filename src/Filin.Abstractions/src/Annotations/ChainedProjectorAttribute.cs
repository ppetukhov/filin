namespace Filin;

/// <summary>
/// Specifies the unique identifier and schema version for a chained projector descriptor.
/// </summary>
/// <param name="name">The unique name of the chained projector.</param>
/// <param name="version">The version of the chained projector logic.</param>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false, AllowMultiple = false)]
public sealed class ChainedProjectorAttribute(string name, uint version = 0) : Attribute
{
    /// <summary>
    /// Gets the unique name of the chained projector.
    /// </summary>
    public string Name => name;

    /// <summary>
    /// Gets the version of the chained projector.
    /// </summary>
    /// <value>The default value is 0.</value>
    public uint Version => version;
}
