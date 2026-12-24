; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
NEID0001 | Usage | Error | ID type must be partial
NEID0002 | Usage | Error | ID type must be a plain struct
NEID0003 | Usage | Error | ID type must not be generic
NEID0004 | Usage | Error | Containing type of an ID must be partial
NEID0005 | Usage | Error | ID attribute must be applied once
NEID0006 | Usage | Warning | ID must not be created without a value
NEID0007 | Usage | Error | ID type must be public or internal
NEID0008 | Usage | Warning | Integration attribute is redundant
NEID0009 | Usage | Error | Integration library is not referenced
NEID0010 | Usage | Error | Backing type is not supported
NEID0011 | Usage | Info | ID is created inside an EF Core query
NEID0012 | Usage | Error | Type is not an ID of a referenced assembly
NEID0013 | Usage | Warning | Hook method has the wrong signature
NEID0014 | Usage | Warning | Own constructor bypasses the hook
NEID0015 | Usage | Error | Value of an instance does not fit the backing type
NEID0016 | Usage | Error | Name of an instance cannot be used
NEID0017 | Usage | Warning | ID is not sent as a Refit query value
NEIDFIX | Usage | Hidden | Not a rule, marks the place of a code fix
