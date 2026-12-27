namespace Filin;

/// <summary>
/// Declares a read stage of a chained projector, mapping its stage projector and composite state property.
/// </summary>
/// <param name="stage">The one-based stage identifier in declaration order.</param>
/// <param name="projectorType">The stage projector type implementing <see cref="IProjector{TState}"/>.</param>
/// <param name="stateProperty">The name of the composite state property that stores the stage state.</param>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false, AllowMultiple = true)]
public sealed class ChainStageAttribute(int stage, Type projectorType, string stateProperty) : Attribute
{
    /// <summary>
    /// Gets the one-based stage identifier.
    /// </summary>
    public int Stage => stage;

    /// <summary>
    /// Gets the stage projector type.
    /// </summary>
    public Type ProjectorType => projectorType;

    /// <summary>
    /// Gets the name of the composite state property that stores the stage state.
    /// </summary>
    public string StateProperty => stateProperty;
}
