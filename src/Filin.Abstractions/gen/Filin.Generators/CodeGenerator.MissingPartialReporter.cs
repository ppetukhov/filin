using System.Collections.Immutable;

using Filin.Generators.Specs;

using Microsoft.CodeAnalysis;

namespace Filin.Generators;

partial class CodeGenerator
{
    static class MissingPartialReporter
    {
        internal static void Report(
            SourceProductionContext context,
            ImmutableArray<TagTarget> tagTargets,
            ImmutableArray<Query> queries,
            ImmutableArray<ProjectorId> projectorIds,
            TypeDefinitions typeDefinitions)
        {
            var entries = new Dictionary<string, Entry>(StringComparer.Ordinal);

            if (!tagTargets.IsDefaultOrEmpty)
            {
                foreach (var target in tagTargets)
                {
                    context.CancellationToken.ThrowIfCancellationRequested();

                    if (!target.ShouldReportMissingPartial)
                    {
                        continue;
                    }

                    Add(entries, target.TargetType, implementsIWithQueryTags: true, hasQuery: false, hasProjector: false);
                }
            }

            if (!queries.IsDefaultOrEmpty)
            {
                foreach (var query in queries)
                {
                    context.CancellationToken.ThrowIfCancellationRequested();

                    Add(entries, query.TargetType, implementsIWithQueryTags: false, hasQuery: true, hasProjector: false);
                }
            }

            if (!projectorIds.IsDefaultOrEmpty)
            {
                foreach (var projectorId in projectorIds)
                {
                    context.CancellationToken.ThrowIfCancellationRequested();

                    if (!projectorId.TargetType.Type.Interfaces.Any(typeDefinitions.IsProjector))
                    {
                        continue;
                    }

                    Add(entries, projectorId.TargetType, implementsIWithQueryTags: false, hasQuery: false, hasProjector: true);
                }
            }

            foreach (var entry in entries.Values.OrderBy(static x => x.TargetType.FullName, StringComparer.Ordinal))
            {
                context.CancellationToken.ThrowIfCancellationRequested();

                if (PartialTypeHelper.IsPartialChain(entry.TargetType.Type, context.CancellationToken))
                {
                    continue;
                }

                var location = entry.TargetType.Type.Locations.FirstOrDefault(static x => x.IsInSource);

                if (location is null)
                {
                    continue;
                }

                context.ReportDiagnostic(Diagnostic.Create(
                    DiagnosticDescriptors.MissingPartialModifier,
                    location,
                    entry.TargetType.FullName,
                    GetReason(
                        entry.TargetType.Type,
                        entry.ImplementsIWithQueryTags,
                        entry.HasQuery,
                        entry.HasProjector)));
            }
        }

        static void Add(
            Dictionary<string, Entry> entries,
            ObjectSpec targetType,
            bool implementsIWithQueryTags,
            bool hasQuery,
            bool hasProjector)
        {
            var key = targetType.FullName;

            if (entries.TryGetValue(key, out var existing))
            {
                entries[key] = existing with
                {
                    ImplementsIWithQueryTags = existing.ImplementsIWithQueryTags || implementsIWithQueryTags,
                    HasQuery = existing.HasQuery || hasQuery,
                    HasProjector = existing.HasProjector || hasProjector,
                };

                return;
            }

            entries.Add(key, new Entry(
                TargetType: targetType,
                ImplementsIWithQueryTags: implementsIWithQueryTags,
                HasQuery: hasQuery,
                HasProjector: hasProjector));
        }

        static string GetReason(
            INamedTypeSymbol type,
            bool implementsIWithQueryTags,
            bool hasQuery,
            bool hasProjector)
        {
            var reasons = new List<string>();
            var attributes = type.GetAttributes();

            if (implementsIWithQueryTags)
            {
                reasons.Add("IWithQueryTags");
            }

            if (hasProjector && HasAttribute(attributes, Constants.ProjectorAttribute))
            {
                reasons.Add("[Projector]");
            }

            if (hasProjector && HasAttribute(attributes, Constants.ChainedProjectorAttribute))
            {
                reasons.Add("[ChainedProjector]");
            }

            if (hasQuery)
            {
                if (HasAttribute(attributes, Constants.QueryEventTypesAttribute))
                {
                    reasons.Add("[QueryEventTypes]");
                }

                if (HasAttribute(attributes, Constants.QueryTagsAttribute))
                {
                    reasons.Add("[QueryTags]");
                }

                if (HasAttribute(attributes, Constants.QueryTagParametersAttribute))
                {
                    reasons.Add("[QueryTagParameters]");
                }
            }

            return string.Join(", ", reasons);
        }

        static bool HasAttribute(ImmutableArray<AttributeData> attributes, string metadataName)
        {
            foreach (var attribute in attributes)
            {
                if (attribute.AttributeClass is { } attributeClass &&
                    string.Equals(attributeClass.ToDisplayString(), metadataName, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        sealed record Entry(
            ObjectSpec TargetType,
            bool ImplementsIWithQueryTags,
            bool HasQuery,
            bool HasProjector);
    }
}
