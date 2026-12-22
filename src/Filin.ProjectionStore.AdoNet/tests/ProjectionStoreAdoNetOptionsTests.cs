using System.ComponentModel.DataAnnotations;

using Filin.AdoNet;
using Filin.Configuration;
using Filin.ProjectionStore.AdoNet.Tests.Internal;

using Microsoft.Extensions.Configuration;

using Moq;

namespace Filin.ProjectionStore.AdoNet.Tests;

public class ProjectionStoreAdoNetOptionsTests
{
    [Fact]
    public void IsValidInvariant_WhenValidInvariant_ShouldReturnSuccess()
    {
        // Act - Validate standard Npgsql / PostgreSQL invariant
        var result = ProjectionStoreAdoNetOptions.IsValidInvariant(AdoNetInvariants.InvariantNamePostgreSql);

        // Assert
        Assert.Equal(ValidationResult.Success, result);
    }

    [Fact]
    public void IsValidInvariant_WhenInvalidInvariant_ShouldReturnValidationError()
    {
        // Act
        var result = ProjectionStoreAdoNetOptions.IsValidInvariant("InvalidDatabaseProvider");

        // Assert
        Assert.NotNull(result);
        Assert.Contains("is not supported", result.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_WhenNoConnectionStringOrConnectionNameOrDataSource_ShouldReturnError()
    {
        // Arrange
        var options = new ProjectionStoreAdoNetOptions
        {
            Invariant = AdoNetInvariants.InvariantNamePostgreSql,
            StorageSerializer = Mock.Of<Filin.Storage.IStorageSerializer>(),
            DataSource = null!
        };

        var context = new ValidationContext(options);

        // Act
        var results = new List<ValidationResult>(options.Validate(context));

        // Assert
        Assert.NotEmpty(results);
        Assert.Contains(results, r => r.ErrorMessage!.Contains("Required 'ConnectionString' or 'ConnectionName' or 'DataSource'", StringComparison.Ordinal));
    }

    [Fact]
    public void IsValidInvariant_WhenValueIsNotString_ShouldReturnValidationError()
    {
        var result = ProjectionStoreAdoNetOptions.IsValidInvariant(123);

        Assert.NotNull(result);
        Assert.Contains("is not supported", result.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_WhenConnectionStringProvided_ReturnsNoErrors()
    {
        var options = new ProjectionStoreAdoNetOptions
        {
            Invariant = AdoNetInvariants.InvariantNamePostgreSql,
            ConnectionString = "Host=localhost;Database=test",
            StorageSerializer = Mock.Of<Filin.Storage.IStorageSerializer>(),
            DataSource = null!
        };

        var results = options.Validate(new ValidationContext(options)).ToArray();

        Assert.Empty(results);
    }

    [Fact]
    public void Validate_WhenDataSourceCreatesUnexpectedConnectionType_ReturnsError()
    {
        var options = new ProjectionStoreAdoNetOptions
        {
            Invariant = AdoNetInvariants.InvariantNamePostgreSql,
            StorageSerializer = Mock.Of<Filin.Storage.IStorageSerializer>(),
            DataSource = new TestDbDataSource()
        };

        var results = options.Validate(new ValidationContext(options)).ToArray();

        Assert.Contains(
            results,
            result => result.ErrorMessage!.Contains("creates connections of type", StringComparison.Ordinal));
    }

    [Fact]
    public void ConnectionNameValidator_WhenOptionsNull_ThrowsArgumentNullException()
    {
        var validator = new ProjectionStoreAdoNetOptionsConnectionNameValidator(
            new ConfigurationBuilder().Build());

        _ = Assert.Throws<ArgumentNullException>(() =>
            validator.Validate(nameof(ProjectionStoreAdoNetOptions), null!));
    }

    [Fact]
    public void ConnectionNameValidator_WhenConnectionNameIsNotConfigured_ReturnsSuccess()
    {
        var validator = new ProjectionStoreAdoNetOptionsConnectionNameValidator(
            new ConfigurationBuilder().Build());
        var options = new ProjectionStoreAdoNetOptions
        {
            StorageSerializer = Mock.Of<Filin.Storage.IStorageSerializer>(),
            DataSource = new TestDbDataSource()
        };

        var result = validator.Validate(nameof(ProjectionStoreAdoNetOptions), options);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void ConnectionNameValidator_WhenConnectionNameNotFound_ShouldReturnFail()
    {
        // Arrange - Empty configuration without requested connection string
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection([])
            .Build();

        var validator = new ProjectionStoreAdoNetOptionsConnectionNameValidator(config);
        var options = new ProjectionStoreAdoNetOptions
        {
            ConnectionName = "NonExistentDb",
            StorageSerializer = Mock.Of<Filin.Storage.IStorageSerializer>(),
            DataSource = null!
        };

        // Act
        var result = validator.Validate(nameof(ProjectionStoreAdoNetOptions), options);

        // Assert
        Assert.True(result.Failed);
        Assert.Contains("not found", result.FailureMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void ConnectionNameValidator_WhenConnectionNameExists_ShouldReturnSuccess()
    {
        // Arrange - Configuration containing valid connection string
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:LocalDev"] = "Host=localhost;Database=test"
            })
            .Build();

        var validator = new ProjectionStoreAdoNetOptionsConnectionNameValidator(config);
        var options = new ProjectionStoreAdoNetOptions
        {
            ConnectionName = "LocalDev",
            StorageSerializer = Mock.Of<Filin.Storage.IStorageSerializer>(),
            DataSource = null!
        };

        // Act
        var result = validator.Validate(nameof(ProjectionStoreAdoNetOptions), options);

        // Assert
        Assert.True(result.Succeeded);
    }
}
