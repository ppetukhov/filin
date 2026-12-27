; Shipped analyzer releases
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

## Release 0.5.0

### New Rules
Rule ID | Category | Severity | Notes
--------|----------|----------|-------
FILIN101 | Usage | Warning | MissingPartialModifier
FILIN201 | Usage | Warning | MissingDeciderAttribute
FILIN202 | Usage | Warning | MissingDeciderInterface
FILIN203 | Usage | Warning | MissingProjectorAttribute
FILIN204 | Usage | Warning | MissingProjectorInterface
FILIN205 | Naming | Warning | InvalidProjectorName
FILIN301 | Design | Warning | UnknownQueryEventType
FILIN302 | Naming | Warning | InvalidEventTypeName
FILIN303 | Design | Warning | UnusedEventType
FILIN304 | Design | Warning | DuplicateEventType
FILIN401 | Design | Warning | UnmatchedQueryTagParameter
FILIN402 | Design | Warning | UnmatchedQueryTag
FILIN403 | Usage | Warning | MissingQueryEventTypes
FILIN404 | Usage | Warning | MissingProjectorQueryEventTypes
FILIN501 | Design | Warning | UnusedCommandQueryEventTag
FILIN502 | Naming | Warning | InvalidTagName

## Release 0.6.0

### New Rules
Rule ID | Category | Severity | Notes
--------|----------|----------|-------
FILIN206 | Design | Warning | InvalidChainedProjector
FILIN207 | Design | Warning | InvalidChainStageTag
FILIN208 | Design | Warning | DuplicateChainStageEventType
