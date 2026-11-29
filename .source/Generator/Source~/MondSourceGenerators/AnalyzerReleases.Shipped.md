; Shipped analyzer releases
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

## Release 0.1.0

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
MOND01 | Mond | Error | MondValue type symbol was not found
MOND02 | Mond | Error | MondState type symbol was not found
MOND03 | Mond | Error | Cannot generate Mond bindings for generic types
MOND04 | Mond | Error | Static classes cannot be bound with MondClassAttribute
MOND05 | Mond | Error | Bound classes and all parent types must have the partial modifier
MOND06 | Mond | Error | Bound members must be public
MOND07 | Mond | Error | Bound methods cannot have both MondFunctionAttribute and MondOperatorAttribute
MOND08 | Mond | Error | Method parameter type is not supported
MOND09 | Mond | Error | Cannot convert type to MondValue
MOND10 | Mond | Error | Cannot convert type from MondValue
MOND11 | Mond | Error | Bound method has overloads which map to the same MondValue types
MOND12 | Mond | Error | Span<T> type symbol was not found
MOND13 | Mond | Error | Bound method using `params` must use Span<MondValue> as its argument type
