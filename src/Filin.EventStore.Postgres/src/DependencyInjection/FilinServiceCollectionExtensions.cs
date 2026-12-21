using System.Threading.Channels;

using Filin.Configuration;
using Filin.EventStore.Postgres.DataFlow;
using Filin.EventStore.Postgres.Internal;
using Filin.Storage;
using Filin.Storage.DataFlow;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Filin.DependencyInjection;

/// <summary>
/// <see cref="IServiceCollection"/> extensions.
/// </summary>
public static class FilinServiceCollectionExtensions
{
    extension(IServiceCollection collection)
    {
        /// <summary>
        /// Configure Postgres event storage for <see cref="IEventStore"/>.
        /// </summary>
        public IServiceCollection AddEventStorePostgres() =>
            collection.AddEventStorePostgres(_ => { });

        /// <summary>
        /// Configure Postgres event storage for <see cref="IEventStore"/>.
        /// </summary>
        public IServiceCollection AddEventStorePostgres(
            Action<EventStorePostgresOptions> configure)
        {
            ArgumentNullException.ThrowIfNull(configure);

            _ = collection
                .AddOptions<EventStorePostgresOptions>()
                .Configure<IConfiguration>(static (options, configuration) =>
                {
                    var configurationSection = configuration.GetSection(EventStorePostgresOptions.SectionName);

                    options.ConnectionName = configurationSection[nameof(EventStorePostgresOptions.ConnectionName)];
                    options.ConnectionString = configurationSection[nameof(EventStorePostgresOptions.ConnectionString)];
                    options.SerializerKey = configurationSection[nameof(EventStorePostgresOptions.SerializerKey)];
                })
                .Configure(configure);

            collection.TryAddEnumerable(ServiceDescriptor.Transient<IPostConfigureOptions<EventStorePostgresOptions>, EventStorePostgresOptionsProvider>());
            collection.TryAddEnumerable(ServiceDescriptor.Transient<IValidateOptions<EventStorePostgresOptions>, EventStorePostgresOptionsConnectionNameValidator>());
            collection.TryAddEnumerable(ServiceDescriptor.Transient<IValidateOptions<EventStorePostgresOptions>, EventStorePostgresOptionsValidator>());

            var streamChannel = Channel.CreateUnboundedPrioritized(new UnboundedPrioritizedChannelOptions<EventStreamMessage> { SingleReader = true, SingleWriter = false });

            collection.TryAddSingleton(streamChannel);
            collection.TryAddSingleton(streamChannel.Writer);

            collection.TryAddSingleton<PgCommandFactory>(static sp =>
            {
                var opt = sp.GetRequiredService<IOptions<EventStorePostgresOptions>>();

                return new PgCommandFactory(opt.Value.DataSource, opt.Value.StorageSerializer);
            });

            _ = collection.AddHostedService<Filin.EventStore.Postgres.EventStreamingService>();

            collection.TryAddSingleton<IEventStore, Filin.EventStore.Postgres.EventStore>();
            collection.TryAddSingleton<IAppendEventsBlock, AppendEventsBlock>();

            return collection;
        }
    }
}
