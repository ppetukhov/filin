---
name: gortex-src-configuration-5-dirs
description: "Work in the src/Configuration +5 dirs area — 88 symbols across 12 files (81% cohesion)"
---

# src/Configuration +5 dirs

88 symbols | 12 files | 81% cohesion

## When to Use

Use this skill when working on files in:
- `src/Common/AdoNet/AdoNetInvariants.cs`
- `src/Common/AdoNet/DbConnectionFactory.cs`
- `src/Filin.Abstractions/src/Storage/IProjectionStore.cs`
- `src/Filin.Abstractions/src/Storage/IStorageSerializer.cs`
- `src/Filin.ProjectionStore.AdoNet/src/Configuration/ProjectionStoreAdoNetOptions.cs`
- `src/Filin.ProjectionStore.AdoNet/src/Configuration/ProjectionStoreAdoNetOptionsConnectionNameValidator.cs`
- `src/Filin.ProjectionStore.AdoNet/src/Configuration/ProjectionStoreAdoNetOptionsProvider.cs`
- `src/Filin.ProjectionStore.AdoNet/src/ProjectionStore.cs`
- `src/Filin.ProjectionStore.AdoNet/tests/FilinProjectionStoreServiceCollectionExtensionsTests.cs`
- `src/Filin.ProjectionStore.AdoNet/tests/ProjectionStoreAdoNetOptionsProviderTests.cs`
- `src/Filin.ProjectionStore.AdoNet/tests/ProjectionStoreAdoNetOptionsTests.cs`
- `src/Filin/tests/FilinServiceCollectionExtensionsTests.cs`

## Key Files

| File | Symbols |
|------|---------|
| `src/Common/AdoNet/AdoNetInvariants.cs` | AdoNetInvariants, InvariantNameMySqlConnector, InvariantNamePostgreSql, InvariantNameSqlServer, InvariantNameMySql, ... |
| `src/Common/AdoNet/DbConnectionFactory.cs` | invariantName, dataSource, invariantName, FactoryAssemblyQualifiedNameKey, CreateConnection, ... |
| `src/Filin.Abstractions/src/Storage/IProjectionStore.cs` | IProjectionStore |
| `src/Filin.Abstractions/src/Storage/IStorageSerializer.cs` | IStorageSerializer |
| `src/Filin.ProjectionStore.AdoNet/src/Configuration/ProjectionStoreAdoNetOptions.cs` | ProjectionStoreAdoNetOptions, Invariant, ConnectionName, ConnectionString, DataSource, ... |
| `src/Filin.ProjectionStore.AdoNet/src/Configuration/ProjectionStoreAdoNetOptionsConnectionNameValidator.cs` | name, options, ProjectionStoreAdoNetOptionsConnectionNameValidator, Validate |
| `src/Filin.ProjectionStore.AdoNet/src/Configuration/ProjectionStoreAdoNetOptionsProvider.cs` | ProjectionStoreAdoNetOptionsProvider, PostConfigure, name, options |
| `src/Filin.ProjectionStore.AdoNet/src/ProjectionStore.cs` | ProjectionStore, _serializer, _upsertBatchQueries, _ordinals, _logger, ... |
| `src/Filin.ProjectionStore.AdoNet/tests/FilinProjectionStoreServiceCollectionExtensionsTests.cs` | AddProjectionStoreAdoNet_BindsConfigurationAndAppliesConfigureAction, AddProjectionStoreAdoNet_ShouldRegisterServicesAndSingletonStore, AddProjectionStoreAdoNet_WhenDataSourceIsMissing_ThrowsOptionsValidationException, AddProjectionStoreAdoNet_WithSerializerKey_ResolvesKeyedSerializer, AddProjectionStoreAdoNet_WhenConfigureIsNull_ThrowsArgumentNullException, ... |
| `src/Filin.ProjectionStore.AdoNet/tests/ProjectionStoreAdoNetOptionsProviderTests.cs` | PostConfigure_WhenConnectionNameConfigured_UsesNamedConnectionString, PostConfigure_WhenSerializerIsNotRegistered_Throws, PostConfigure_WhenSerializerKeyConfigured_UsesKeyedSerializer, PostConfigure_WhenConnectionStringConfigured_CreatesNpgsqlDataSource, PostConfigure_ShouldCopyProjectionTypesFromTypeManifestOptions, ... |
| `src/Filin.ProjectionStore.AdoNet/tests/ProjectionStoreAdoNetOptionsTests.cs` | Validate_WhenDataSourceCreatesUnexpectedConnectionType_ReturnsError, ConnectionNameValidator_WhenConnectionNameExists_ShouldReturnSuccess, ConnectionNameValidator_WhenConnectionNameIsNotConfigured_ReturnsSuccess, Validate_WhenConnectionStringProvided_ReturnsNoErrors, Validate_WhenNoConnectionStringOrConnectionNameOrDataSource_ShouldReturnError, ... |
| `src/Filin/tests/FilinServiceCollectionExtensionsTests.cs` | AddFilin_ShouldPreserveCustomStorageSerializer, AddFilin_WhenCalledTwice_ShouldNotDuplicateRegistrations |

## How to Explore

```
analyze(operation:"communities", id:"community-275")
explore(operation:"context", task:"understand src/Configuration +5 dirs", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
