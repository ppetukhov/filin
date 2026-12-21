using System.Collections.Immutable;
using System.Text.Json.Serialization;

using V1 = Filin.Benchmarks.DomainEvents.V1;

namespace Filin.Benchmarks;

static partial class DomainEvents
{
    internal static partial class V1
    {
        [EventType("BenchmarkEntityCreated")]
        public sealed record EntityCreated(
            [EventTag("entity")] Guid EntityId,
            string Name);
    }
}

public sealed partial record CreateEntity(
    [EventTag("entity")] Guid EntityId,
    string Name) : ICommand<EntityState>;

public sealed record EntityState
{
    [JsonPropertyName("entity_id")]
    public Guid EntityId { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("names")]
    public ImmutableHashSet<string> Names { get; init; } = [];
}

[Decider]
sealed class CreateEntityDecider : IDecider<CreateEntity, EntityState>
{
    public static DecideResult Decide(CreateEntity command) =>
        new V1.EntityCreated(command.EntityId, command.Name).ToDcbEvent(command.GetTags());

    public static DecideResult Decide(CreateEntity command, EntityState state) =>
        ("ENTITY_ALREADY_EXISTS", $"Entity '{command.EntityId}' already exists.");
}

[ProjectorId("BenchmarkCreateEntityProjector")]
[QueryEventTypes("BenchmarkEntityCreated")]
[QueryTagParameters("entity")]
sealed partial class CreateEntityProjector : IProjector<EntityState>
{
    public static EntityState Project(DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.EntityCreated evt => new EntityState
            {
                EntityId = evt.EntityId,
                Name = evt.Name,
                Names = [evt.Name]
            },
            var evt => throw new ProjectorExceptionStub($"Unexpected event type: {evt?.GetType().FullName}")
        };

    public static EntityState Project(DcbEventSequenced domainEvent, EntityState state) =>
        domainEvent.Event.Payload switch
        {
            V1.EntityCreated evt => state with { Names = state.Names.Add(evt.Name) },
            var evt => throw new ProjectorExceptionStub($"Unexpected event type: {evt?.GetType().FullName}")
        };

    sealed class ProjectorExceptionStub(string message) : ProjectorException(message);
}
