namespace Filin.Abstractions.ProjectorTests;

[ProjectorId("projector-with-from")]
[QueryEventTypes("BikeRented")]
[QueryTagParameters("bike", From = "old-bike")]
sealed partial class ProjectorWithFrom : IProjector<ProjFromState>
{
    public static ProjFromState Project(DcbEventSequenced domainEvent, ProjFromState state) => throw new NotImplementedException();
    public static ProjFromState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
}

[ProjectorId("projector-with-from-multiple-parameters")]
[QueryEventTypes("BikeRented")]
[QueryTagParameters("bike", "member", From = "old-bike")]
sealed partial class ProjectorWithFromMultipleParameters : IProjector<ProjFromMultipleParametersState>
{
    public static ProjFromMultipleParametersState Project(DcbEventSequenced domainEvent, ProjFromMultipleParametersState state) => throw new NotImplementedException();
    public static ProjFromMultipleParametersState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
}

[ProjectorId("projector-with-from-and-direct")]
[QueryEventTypes(0, "BikeRented")]
[QueryTagParameters(0, "bike")]
[QueryEventTypes(1, "LegacyBikeRented")]
[QueryTagParameters(1, "bike", From = "old-bike")]
sealed partial class ProjectorWithFromAndDirect : IProjector<ProjFromAndDirectState>
{
    public static ProjFromAndDirectState Project(DcbEventSequenced domainEvent, ProjFromAndDirectState state) => throw new NotImplementedException();
    public static ProjFromAndDirectState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
}

sealed record ProjFromState;
sealed record ProjFromMultipleParametersState;
sealed record ProjFromAndDirectState;

public sealed class QueryTagParametersFromAttributeTests
{
    [Fact]
    public void ProjectorWithFrom_GetQuery_ReplacesSourceTagPrefixWithTargetPrefix()
    {
        Tags tags = ["old-bike:123", "other-entity:456"];

        var result = ProjectorWithFrom.GetQuery(tags);

        var expected = new DcbQueryItem(["BikeRented"], ["bike:123"]);

        Assert.Equal(1, result.Count);
        Assert.True(result.Contains(expected));
    }

    [Fact]
    public void ProjectorWithFrom_GetProjectionId_UsesMappedTag()
    {
        Tags tags = ["old-bike:123", "other-entity:456"];

        var result = ProjectorWithFrom.GetProjectionId(tags);

        var expected = new ProjectionId(new ProjectorId("projector-with-from"), (IdSpan)"bike:123");

        Assert.Equal(expected, result);
    }

    [Fact]
    public void ProjectorWithFrom_GetProjectionId_NormalizesAllMatchingTags()
    {
        Tags tags = ["old-bike:1", "old-bike:2"];

        var result = ProjectorWithFrom.GetProjectionId(tags);

        var expected = new ProjectionId(new ProjectorId("projector-with-from"), (IdSpan)"bike:1&bike:2");

        Assert.Equal(expected, result);
    }

    [Fact]
    public void ProjectorWithFrom_GetQuery_IgnoresDirectTargetTag()
    {
        Tags tags = ["bike:456", "old-bike:123"];

        var result = ProjectorWithFrom.GetQuery(tags);

        var expected = new DcbQueryItem(["BikeRented"], ["bike:123"]);

        Assert.Equal(1, result.Count);
        Assert.True(result.Contains(expected));
    }

    [Fact]
    public void ProjectorWithFrom_GetProjectionId_IgnoresDirectTargetTag()
    {
        Tags tags = ["bike:456", "old-bike:123"];

        var result = ProjectorWithFrom.GetProjectionId(tags);

        var expected = new ProjectionId(new ProjectorId("projector-with-from"), (IdSpan)"bike:123");

        Assert.Equal(expected, result);
    }

    [Fact]
    public void ProjectorWithFrom_MultipleParameters_GetQuery_MapsSourceTagToAllTargetPrefixes()
    {
        Tags tags = ["old-bike:123"];

        var result = ProjectorWithFromMultipleParameters.GetQuery(tags);

        var expected = new DcbQueryItem(["BikeRented"], ["bike:123", "member:123"]);

        Assert.Equal(1, result.Count);
        Assert.True(result.Contains(expected));
    }

    [Fact]
    public void ProjectorWithFrom_MultipleParameters_GetProjectionId_UsesAllMappedTags()
    {
        Tags tags = ["old-bike:123"];

        var result = ProjectorWithFromMultipleParameters.GetProjectionId(tags);

        var expected = new ProjectionId(new ProjectorId("projector-with-from-multiple-parameters"), (IdSpan)"bike:123&member:123");

        Assert.Equal(expected, result);
    }

    [Fact]
    public void ProjectorWithFromAndDirect_GetQuery_UsesMappingPerQueryItem()
    {
        Tags tags = ["bike:111", "old-bike:222"];

        var result = ProjectorWithFromAndDirect.GetQuery(tags);

        var expected1 = new DcbQueryItem(["BikeRented"], ["bike:111"]);
        var expected2 = new DcbQueryItem(["LegacyBikeRented"], ["bike:222"]);

        Assert.Equal(2, result.Count);
        Assert.True(result.Contains(expected1));
        Assert.True(result.Contains(expected2));
    }

    [Fact]
    public void ProjectorWithFromAndDirect_GetProjectionId_UsesMappingPerQueryItem()
    {
        Tags tags = ["bike:111", "old-bike:222"];

        var result = ProjectorWithFromAndDirect.GetProjectionId(tags);

        var expected = new ProjectionId(new ProjectorId("projector-with-from-and-direct"), (IdSpan)"bike:111&bike:222");

        Assert.Equal(expected, result);
    }

    [Fact]
    public void ProjectorWithFrom_GetQuery_Throws_WhenOnlyTargetTagPresent()
    {
        Tags tags = ["bike:123"];

        void Act() => ProjectorWithFrom.GetQuery(tags);

        var ex = Assert.Throws<ArgumentException>(Act);
        Assert.StartsWith("Required tag started with old-bike:", ex.Message, StringComparison.Ordinal);
        Assert.Equal("tags", ex.ParamName);
        Assert.Equal("old-bike:", ex.Data["TagParameter"]);
        Assert.Equal(tags.ToString(), ex.Data["Tags"]);
    }

    [Fact]
    public void ProjectorWithFrom_GetProjectionId_Throws_WhenOnlyTargetTagPresent()
    {
        Tags tags = ["bike:123"];

        void Act() => ProjectorWithFrom.GetProjectionId(tags);

        var ex = Assert.Throws<ArgumentException>(Act);
        Assert.StartsWith("Required tag started with old-bike:", ex.Message, StringComparison.Ordinal);
        Assert.Equal("tags", ex.ParamName);
        Assert.Equal("old-bike:", ex.Data["TagParameter"]);
        Assert.Equal(tags.ToString(), ex.Data["Tags"]);
    }
}
