using Filin.Configuration;
using Filin.Internal;

using Microsoft.Extensions.Options;

namespace Filin.Tests;

public class FilinOptionsProviderTests
{
    [Fact]
    public void Configure_ShouldRegisterProjectorAndDeciderProxyTypes()
    {
        // Arrange
        var manifestOptions = new TypeManifestOptions();
        manifestOptions.ProjectorTypes[typeof(StudentCourseSubscriptionState)] = typeof(SubscribeStudentToCourseProjector);
        manifestOptions.DeciderTypes[(typeof(SubscribeStudentToCourse), typeof(StudentCourseSubscriptionState))] = typeof(SubscribeStudentToCourseDecider);

        var optionsMock = Options.Create(manifestOptions);
        var provider = new FilinOptionsProvider(optionsMock);
        var filinOptions = new FilinOptions();

        // Act
        provider.Configure(filinOptions);

        // Assert
        Assert.True(filinOptions.ProjectorProxyTypes.ContainsKey(typeof(StudentCourseSubscriptionState)));
        Assert.Equal(
            typeof(ProjectorProxy<SubscribeStudentToCourseProjector, StudentCourseSubscriptionState>),
            filinOptions.ProjectorProxyTypes[typeof(StudentCourseSubscriptionState)]
        );

        var deciderKey = (typeof(SubscribeStudentToCourse), typeof(StudentCourseSubscriptionState));
        Assert.True(filinOptions.DeciderProxyTypes.ContainsKey(deciderKey));
        Assert.Equal(
            typeof(DeciderProxy<SubscribeStudentToCourseDecider, SubscribeStudentToCourse, StudentCourseSubscriptionState>),
            filinOptions.DeciderProxyTypes[deciderKey]
        );
    }

    [Fact]
    public void Configure_WithMultipleEntries_ShouldRegisterAllMappings()
    {
        var manifestOptions = new TypeManifestOptions();
        manifestOptions.ProjectorTypes[typeof(ActiveCourses)] = typeof(ActiveCoursesProjector);
        manifestOptions.ProjectorTypes[typeof(StudentCourseSubscriptionState)] = typeof(SubscribeStudentToCourseProjector);
        manifestOptions.DeciderTypes[(typeof(SubscribeStudentToCourse), typeof(StudentCourseSubscriptionState))] = typeof(SubscribeStudentToCourseDecider);

        var provider = new FilinOptionsProvider(Options.Create(manifestOptions));
        var filinOptions = new FilinOptions();

        provider.Configure(filinOptions);

        Assert.Equal(2, filinOptions.ProjectorProxyTypes.Count);
        Assert.Equal(
            typeof(ProjectorProxy<ActiveCoursesProjector, ActiveCourses>),
            filinOptions.ProjectorProxyTypes[typeof(ActiveCourses)]);
        Assert.Equal(
            typeof(ProjectorProxy<SubscribeStudentToCourseProjector, StudentCourseSubscriptionState>),
            filinOptions.ProjectorProxyTypes[typeof(StudentCourseSubscriptionState)]);
        Assert.Single(filinOptions.DeciderProxyTypes);
    }

    [Fact]
    public void Configure_WithEmptyManifest_ShouldProduceEmptyMappings()
    {
        var provider = new FilinOptionsProvider(Options.Create(new TypeManifestOptions()));
        var filinOptions = new FilinOptions();

        provider.Configure(filinOptions);

        Assert.Empty(filinOptions.ProjectorProxyTypes);
        Assert.Empty(filinOptions.DeciderProxyTypes);
    }
}
