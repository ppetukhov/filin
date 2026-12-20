# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

### Added

- `QueryTagParametersAttribute` has a new optional `From` property. The source generator uses `From` to map source tag prefixes to target tag prefixes in projector queries.
- If `From` is `old-bike`, the generator maps the source tag `old-bike:123` to the target tag `bike:123`. This rule applies to `GetQuery` and `GetProjectionId`.
- `From` applies to all tag parameters in the same attribute.
- If `From` is not set, the generator keeps the current behavior.
- If a source tag is missing, `GetQuery` and `GetProjectionId` throw `ArgumentException`. A direct target tag does not satisfy the requirement when `From` is set.
