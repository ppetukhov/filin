using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.ExceptionServices;

namespace Filin.Internal;

/// <summary>
/// Reflection-based chain adapter for a generated <see cref="IChainedProjector{TState}"/> descriptor.
/// </summary>
sealed class ChainProjectorProxy<TProjector, TState> : IChainProjectorProxy<TState>
    where TProjector : IProjector<TState>
    where TState : notnull
{
    static readonly Lazy<ChainProjectorProxy<TProjector, TState>> LazyInstance = new(static () => new());

    readonly MethodInfo _getStageQueryMethod;
    readonly StageDescriptor[] _stages;

    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Chain stage projector types are referenced from attributes and generated descriptors.")]
    [UnconditionalSuppressMessage("Trimming", "IL2087", Justification = "Composite chain state types are generated and provide a public parameterless constructor.")]
    [UnconditionalSuppressMessage("Trimming", "IL2090", Justification = "Generated chained descriptors and composite states expose the required public members.")]
    ChainProjectorProxy()
    {
        var descriptorType = typeof(TProjector);
        var stateType = typeof(TState);

        _getStageQueryMethod = descriptorType.GetMethod(
            "GetStageQuery",
            BindingFlags.Public | BindingFlags.Static,
            binder: null,
            [typeof(int), typeof(Tags), stateType],
            modifiers: null) ?? throw new InvalidOperationException($"Chained projector '{descriptorType.FullName}' does not expose a compatible GetStageQuery(int, Tags, {stateType.Name}) method.");

        var stageAttributes = descriptorType
            .GetCustomAttributes(typeof(ChainStageAttribute), inherit: false)
            .Cast<ChainStageAttribute>()
            .OrderBy(static x => x.Stage)
            .ToArray();

        if (stageAttributes.Length == 0)
        {
            throw new InvalidOperationException($"Chained projector '{descriptorType.FullName}' has no declared chain stages.");
        }

        _stages = new StageDescriptor[stageAttributes.Length];
        var stateProperties = new Dictionary<string, PropertyInfo>(StringComparer.Ordinal);

        for (var i = 0; i < stageAttributes.Length; i++)
        {
            var attribute = stageAttributes[i];
            var expectedStage = i + 1;

            if (attribute.Stage != expectedStage)
            {
                throw new InvalidOperationException($"Chained projector '{descriptorType.FullName}' has non-contiguous stage identifier {attribute.Stage}; expected {expectedStage}.");
            }

            var projectorType = attribute.ProjectorType;
            var projectorInterface = projectorType
                .GetInterfaces()
                .FirstOrDefault(static x => x.IsGenericType && x.GetGenericTypeDefinition() == typeof(IProjector<>))
                ?? throw new InvalidOperationException($"Chain stage projector '{projectorType.FullName}' does not implement IProjector<T>.");

            var stageStateType = projectorInterface.GetGenericArguments()[0];
            var projectInitial = FindProjectMethod(projectorType, [typeof(DcbEventSequenced)], descriptorType);
            var projectNext = FindProjectMethod(projectorType, [typeof(DcbEventSequenced), stageStateType], descriptorType);

            if (!stateProperties.TryGetValue(attribute.StateProperty, out var stateProperty))
            {
                stateProperty = stateType.GetProperty(attribute.StateProperty, BindingFlags.Public | BindingFlags.Instance)
                    ?? throw new InvalidOperationException($"Composite state '{stateType.FullName}' does not expose a public instance property '{attribute.StateProperty}'.");
                stateProperties.Add(attribute.StateProperty, stateProperty);
            }

            _stages[i] = new StageDescriptor(expectedStage, projectorType, stageStateType, stateProperty, projectInitial, projectNext);
        }

        // Validate the tag source attributes for completeness; query resolution is delegated to the generated helper.
        var stageTagAttributes = descriptorType
            .GetCustomAttributes(typeof(ChainStageTagAttribute), inherit: false)
            .Cast<ChainStageTagAttribute>()
            .ToArray();

        foreach (var tagAttribute in stageTagAttributes)
        {
            if (tagAttribute.Stage < 1 || tagAttribute.Stage > _stages.Length)
            {
                throw new InvalidOperationException($"Chained projector '{descriptorType.FullName}' declares a tag source for unknown stage {tagAttribute.Stage}.");
            }

            if (tagAttribute.FromStage < 0 || tagAttribute.FromStage > _stages.Length)
            {
                throw new InvalidOperationException($"Chained projector '{descriptorType.FullName}' declares an invalid FromStage {tagAttribute.FromStage} for stage {tagAttribute.Stage}.");
            }
        }
    }

    public static bool IsChainedDescriptor { get; } = typeof(IChainedProjector<TState>).IsAssignableFrom(typeof(TProjector));

    public static ChainProjectorProxy<TProjector, TState> Instance => LazyInstance.Value;

    public bool IsChained => true;

    public int StageCount => _stages.Length;

    public DcbQuery GetStageQuery(int stage, Tags commandTags, TState? state) =>
        Invoke<DcbQuery>(_getStageQueryMethod, null, [stage, commandTags, state]);

    public object ProjectStageInitial(int stage, DcbEventSequenced domainEvent) =>
        Invoke<object>(GetStage(stage).ProjectInitial, null, [domainEvent]);

    public object ProjectStage(int stage, object state, DcbEventSequenced domainEvent) =>
        Invoke<object>(GetStage(stage).ProjectNext, null, [domainEvent, state]);

    [UnconditionalSuppressMessage("Trimming", "IL2087", Justification = "Composite chain state types are generated and provide a public parameterless constructor.")]
    public TState? ComposeState(object?[] stageStates)
    {
        if (stageStates.Length != _stages.Length)
        {
            throw new ArgumentException($"Expected {_stages.Length} stage states, got {stageStates.Length}.", nameof(stageStates));
        }

        var hasAnyState = false;

        foreach (var stageState in stageStates)
        {
            if (stageState is not null)
            {
                hasAnyState = true;
                break;
            }
        }

        if (!hasAnyState)
        {
            return default;
        }

        var instance = Activator.CreateInstance(typeof(TState)) ?? throw new InvalidOperationException($"Cannot create composite state '{typeof(TState).FullName}'.");

        for (var i = 0; i < stageStates.Length; i++)
        {
            if (stageStates[i] is { } stageState)
            {
                _stages[i].StateProperty.SetValue(instance, stageState);
            }
        }

        return (TState)instance;
    }

    StageDescriptor GetStage(int stage)
    {
        if (stage < 1 || stage > _stages.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(stage));
        }

        return _stages[stage - 1];
    }

    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "Stage projector types are referenced from chain descriptor attributes.")]
    static MethodInfo FindProjectMethod(Type projectorType, Type[] parameterTypes, Type descriptorType) =>
        projectorType.GetMethod("Project", BindingFlags.Public | BindingFlags.Static, binder: null, parameterTypes, modifiers: null)
        ?? throw new InvalidOperationException($"Chain stage projector '{projectorType.FullName}' referenced by '{descriptorType.FullName}' does not expose a compatible static Project method.");

    static TResult Invoke<TResult>(MethodInfo method, object? instance, object?[] arguments)
    {
        try
        {
            return (TResult)method.Invoke(instance, arguments)!;
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
            throw;
        }
    }

    sealed record StageDescriptor(
        int Stage,
        Type ProjectorType,
        Type StateType,
        PropertyInfo StateProperty,
        MethodInfo ProjectInitial,
        MethodInfo ProjectNext);
}
