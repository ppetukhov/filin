namespace Filin.Generators;

static class Constants
{
    /// <summary>
    /// Value is <c>Filin.DeciderAttribute</c>.
    /// </summary>
    public const string DeciderAttribute = "Filin.DeciderAttribute";

    /// <summary>
    /// Default value is <c>GetEventType</c>.
    /// </summary>
    public const string GetEventTypeMethod = "GetEventType";

    /// <summary>
    /// Default value is <c>GetQuery</c>.
    /// </summary>
    public const string GetQueryMethod = "GetQuery";

    /// <summary>
    /// Default value is <c>GetProjectionId</c>.
    /// </summary>
    public const string GetProjectionIdMethod = "GetProjectionId";

    /// <summary>
    /// Default value is <c>GetTag</c>.
    /// </summary>
    public const string GetTagMethod = "GetTag";

    /// <summary>
    /// Default value is <c>GetTags</c>.
    /// </summary>
    public const string GetTagsMethod = "GetTags";

    /// <summary>
    /// Default value is <c>ProjectorId</c>.
    /// </summary>
    public const string ProjectorIdProperty = "ProjectorId";

    /// <summary>
    /// Value is <c>InMemoryOnly</c>.
    /// </summary>
    public const string InMemoryOnlyProperty = "InMemoryOnly";

    /// <summary>
    /// Default value is <c>ToDcbEvent</c>.
    /// </summary>
    public const string ToDcbEventMethod = "ToDcbEvent";

    /// <summary>
    /// Value is <c>Filin.EventTagAttribute</c>.
    /// </summary>
    public const string EventTagAttribute = "Filin.EventTagAttribute";

    /// <summary>
    /// Value is <c>Filin.EventTypeAttribute</c>.
    /// </summary>
    public const string EventTypeAttribute = "Filin.EventTypeAttribute";

    /// <summary>
    /// Value is <c>global::Filin.EventType</c>.
    /// </summary>
    public const string EventTypeTypeFullName = "global::Filin.EventType";

    /// <summary>
    /// Value is <c>global::Filin.DcbEvent</c>.
    /// </summary>
    public const string DcbEventTypeFullName = "global::Filin.DcbEvent";

    /// <summary>
    /// Value is <c>@</c>.
    /// </summary>
    public const char EventTypeVersionSeparator = '@';

    /// <summary>
    /// Value is <c>@</c>.
    /// </summary>
    public const char VersionSeparator = '@';

    /// <summary>
    /// Value is <c>global::Filin.IDecider`2</c>.
    /// </summary>
    public const string IDeciderFullName = "global::Filin.IDecider`2";

    /// <summary>
    /// Value is <c>global::Filin.IdSpan</c>.
    /// </summary>
    public const string IdSpanTypeFullName = "global::Filin.IdSpan";

    /// <summary>
    /// Value is <c>Filin.IWithQueryTags</c>.
    /// </summary>
    public const string IWithQueryTagsMetadataName = "Filin.IWithQueryTags";

    /// <summary>
    /// Value is <c>global::Filin.IWithQueryTags</c>.
    /// </summary>
    public const string IWithQueryTagsFullName = "global::Filin.IWithQueryTags";

    /// <summary>
    /// Value is <c>Filin.IProjector`1</c>.
    /// </summary>
    public const string IProjectorMetadataName = "Filin.IProjector`1";

    /// <summary>
    /// Value is <c>global::Filin.IProjector`1</c>.
    /// </summary>
    public const string IProjectorFullName = "global::Filin.IProjector`1";

    /// <summary>
    /// Value is <c>Filin.ICommand`1</c>.
    /// </summary>
    public const string ICommandMetadataName = "Filin.ICommand`1";

    /// <summary>
    /// Value is <c>Filin.IQuery`1</c>.
    /// </summary>
    public const string IQueryMetadataName = "Filin.IQuery`1";

    /// <summary>
    /// Value is <c>Filin.QueryEventTypesAttribute</c>.
    /// </summary>
    public const string QueryEventTypesAttribute = "Filin.QueryEventTypesAttribute";

    /// <summary>
    /// Value is <c>global::Filin.DcbQueryItem</c>.
    /// </summary>
    public const string QueryItemTypeFullName = "global::Filin.DcbQueryItem";

    /// <summary>
    /// Value is <c>Filin.QueryTagsAttribute</c>.
    /// </summary>
    public const string QueryTagsAttribute = "Filin.QueryTagsAttribute";

    /// <summary>
    /// Value is <c>Filin.QueryTagParametersAttribute</c>.
    /// </summary>
    public const string QueryTagParametersAttribute = "Filin.QueryTagParametersAttribute";

    /// <summary>
    /// Value is <c>global::Filin.DcbQuery</c>.
    /// </summary>
    public const string QueryTypeFullName = "global::Filin.DcbQuery";

    /// <summary>
    /// Value is <c>Filin.ProjectorAttribute</c>.
    /// </summary>
    public const string ProjectorAttribute = "Filin.ProjectorAttribute";

    /// <summary>
    /// Value is <c>Filin.ChainedProjectorAttribute</c>.
    /// </summary>
    public const string ChainedProjectorAttribute = "Filin.ChainedProjectorAttribute";

    /// <summary>
    /// Value is <c>Filin.ChainStageAttribute</c>.
    /// </summary>
    public const string ChainStageAttribute = "Filin.ChainStageAttribute";

    /// <summary>
    /// Value is <c>Filin.ChainStageTagAttribute</c>.
    /// </summary>
    public const string ChainStageTagAttribute = "Filin.ChainStageTagAttribute";

    /// <summary>
    /// Value is <c>Filin.IChainedProjector`1</c>.
    /// </summary>
    public const string IChainedProjectorMetadataName = "Filin.IChainedProjector`1";

    /// <summary>
    /// Value is <c>global::Filin.IChainedProjector`1</c>.
    /// </summary>
    public const string IChainedProjectorFullName = "global::Filin.IChainedProjector`1";

    /// <summary>
    /// Value is <c>Stage</c>.
    /// </summary>
    public const string StageParameter = "Stage";

    /// <summary>
    /// Value is <c>ProjectorType</c>.
    /// </summary>
    public const string ProjectorTypeParameter = "ProjectorType";

    /// <summary>
    /// Value is <c>StateProperty</c>.
    /// </summary>
    public const string StatePropertyParameter = "StateProperty";

    /// <summary>
    /// Value is <c>TagParameter</c>.
    /// </summary>
    public const string TagParameterParameter = "TagParameter";

    /// <summary>
    /// Value is <c>FromStage</c>.
    /// </summary>
    public const string FromStageProperty = "FromStage";

    /// <summary>
    /// Value is <c>FromState</c>.
    /// </summary>
    public const string FromStateProperty = "FromState";

    /// <summary>
    /// Value is <c>From</c>.
    /// </summary>
    public const string FromProperty = "From";

    /// <summary>
    /// Value is <c>GetStageQuery</c>.
    /// </summary>
    public const string GetStageQueryMethod = "GetStageQuery";

    /// <summary>
    /// Value is <c>ChainStageCount</c>.
    /// </summary>
    public const string ChainStageCountProperty = "ChainStageCount";

    /// <summary>
    /// Value is <c>global::Filin.ProjectorId</c>.
    /// </summary>
    public const string ProjectorIdTypeFullName = "global::Filin.ProjectorId";

    /// <summary>
    /// Value is <c>global::Filin.ProjectionId</c>.
    /// </summary>
    public const string ProjectionIdTypeFullName = "global::Filin.ProjectionId";

    /// <summary>
    /// Value is <c>:</c>.
    /// </summary>
    public const char TagSuffixSeparator = ':';

    /// <summary>
    /// Value is <c>global::Filin.Tag</c>.
    /// </summary>
    public const string TagTypeFullName = "global::Filin.Tag";

    /// <summary>
    /// Value is <c>global::Filin.Configuration.TypeManifestOptions</c>.
    /// </summary>
    public const string TypeManifestOptionsFullName = "global::Filin.Configuration.TypeManifestOptions";

    /// <summary>
    /// Value is <c>global::Filin.Configuration.TypeManifestProviderBase</c>.
    /// </summary>
    public const string TypeManifestProviderBaseFullName = "global::Filin.Configuration.TypeManifestProviderBase";

    /// <summary>
    /// Value is <c>Filin.TypeManifestProviderAttribute</c>.
    /// </summary>
    public const string TypeManifestProviderAttribute = "Filin.TypeManifestProviderAttribute";

    /// <summary>
    /// Value is <c>global::Filin.Tags</c>.
    /// </summary>
    public const string TagsFullName = $"global::Filin.Tags";
}
