namespace Filin;

/// <summary>
/// Declares the source of a stage projector tag parameter for a chained read.
/// </summary>
/// <param name="stage">The one-based stage identifier that consumes the tag parameter.</param>
/// <param name="tagParameter">The tag parameter name declared by the stage projector.</param>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false, AllowMultiple = true)]
public sealed class ChainStageTagAttribute(int stage, string tagParameter) : Attribute
{
    /// <summary>
    /// Gets the one-based stage identifier that consumes the tag parameter.
    /// </summary>
    public int Stage => stage;

    /// <summary>
    /// Gets the tag parameter name declared by the stage projector.
    /// </summary>
    public string TagParameter => tagParameter;

    /// <summary>
    /// Gets or sets the one-based stage identifier whose state provides the tag value.
    /// </summary>
    /// <value>
    /// The default value is 0, which means the tag is resolved from a command tag
    /// with the same name or the <see cref="From"/> name when specified.
    /// </value>
    public int FromStage { get; set; }

    /// <summary>
    /// Gets or sets the name of the public property on the source stage state that provides the tag value.
    /// </summary>
    /// <value>The default value is <see langword="null"/>.</value>
    public string? FromState { get; set; }

    /// <summary>
    /// Gets or sets the command tag name from which the tag value is resolved.
    /// </summary>
    /// <value>The default value is <see langword="null"/>.</value>
    public string? From { get; set; }
}
