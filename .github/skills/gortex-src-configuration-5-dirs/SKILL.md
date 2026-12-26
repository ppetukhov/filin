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
| `src/Common/AdoNet/AdoNetInvariants.cs` | InvariantNameMySqlConnector, AdoNetInvariants, Invariants, InvariantNameSqlLite, InvariantNamePostgreSql, ... |
| `src/Common/AdoNet/DbConnectionFactory.cs` | GetFactory, invariantName, DbConnectionFactory, Factory, FactoryAssemblyQualifiedNameKey, ... |
| `src/Filin.Abstractions/src/Storage/IProjectionStore.cs` | IProjectionStore |
| `src/Filin.Abstractions/src/Storage/IStorageSerializer.cs` | IStorageSerializer |
| `src/Filin.ProjectionStore.AdoNet/src/Configuration/ProjectionStoreAdoNetOptions.cs` | ProjectionTypes, value, Validate, SerializerKey, validationContext, ... |
| `src/Filin.ProjectionStore.AdoNet/src/Configuration/ProjectionStoreAdoNetOptionsConnectionNameValidator.cs` | Validate, ProjectionStoreAdoNetOptionsConnectionNameValidator, name, options |
| `src/Filin.ProjectionStore.AdoNet/src/Configuration/ProjectionStoreAdoNetOptionsProvider.cs` | name, PostConfigure, ProjectionStoreAdoNetOptionsProvider, options |
| `src/Filin.ProjectionStore.AdoNet/src/ProjectionStore.cs` | _currentOperationalQueries, ProjectionStore, _upsertBatchQueries, _logger, _serializer, ... |
| `src/Filin.ProjectionStore.AdoNet/tests/FilinProjectionStoreServiceCollectionExtensionsTests.cs` | AddProjectionStoreAdoNet_WithSerializerKey_ResolvesKeyedSerializer, AddProjectionStoreAdoNet_BindsConfigurationAndAppliesConfigureAction, AddProjectionStoreAdoNet_WhenDataSourceIsMissing_ThrowsOptionsValidationException, AddProjectionStoreAdoNet_ShouldRegisterServicesAndSingletonStore, FilinProjectionStoreServiceCollectionExtensionsTests, ... |
| `src/Filin.ProjectionStore.AdoNet/tests/ProjectionStoreAdoNetOptionsProviderTests.cs` | PostConfigure_WhenDataSourceAlreadyConfigured_KeepsIt, PostConfigure_WhenConnectionNameConfigured_UsesNamedConnectionString, PostConfigure_WhenSerializerIsNotRegistered_Throws, PostConfigure_ShouldFallbackToDefaultStorageSerializer_WhenSerializerKeyIsNull, ProjectionStoreAdoNetOptionsProviderTests, ... |
| `src/Filin.ProjectionStore.AdoNet/tests/ProjectionStoreAdoNetOptionsTests.cs` | ProjectionStoreAdoNetOptionsTests, ConnectionNameValidator_WhenConnectionNameIsNotConfigured_ReturnsSuccess, ConnectionNameValidator_WhenOptionsNull_ThrowsArgumentNullException, IsValidInvariant_WhenInvalidInvariant_ShouldReturnValidationError, ConnectionNameValidator_WhenConnectionNameNotFound_ShouldReturnFail, ... |
| `src/Filin/tests/FilinServiceCollectionExtensionsTests.cs` | AddFilin_WhenCalledTwice_ShouldNotDuplicateRegistrations, AddFilin_ShouldPreserveCustomStorageSerializer |

## How to Explore

```
analyze(operation:"communities", id:"community-277")
explore(operation:"context", task:"understand src/Configuration +5 dirs", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
