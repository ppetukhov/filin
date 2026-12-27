namespace Filin;

/// <summary>
/// Defines a marker contract for a chained projector that composes independent stage projections
/// into a single projection state for chained reads.
/// </summary>
/// <remarks>
/// <para>
/// A chained projector inherits the static abstract contract from <see cref="IProjector{TState}"/>.
/// The source generator implements the descriptor members from the <see cref="ChainedProjectorAttribute"/>,
/// <see cref="ChainStageAttribute"/>, and <see cref="ChainStageTagAttribute"/> declarations.
/// </para>
/// <para>
/// Each stage is projected independently by its own <see cref="IProjector{TState}"/> implementation,
/// and the composite state combines the nullable stage states.
/// </para>
/// </remarks>
/// <typeparam name="TState">The immutable composite state type composed from stage states.</typeparam>
public interface IChainedProjector<TState> : IProjector<TState> where TState : notnull
{
}
