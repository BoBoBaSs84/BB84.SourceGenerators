# Enumerator Extensions Generator

Generates high-performance extension methods for enumerations, providing faster alternatives to `Enum.ToString()`, `Enum.IsDefined()`, `Enum.TryParse()`, `Enum.GetNames()`, and `Enum.GetValues()`.

[← Back to overview](../README.md) · [All generators](README.md)

## Why

The built-in `Enum` helpers (`ToString()`, `IsDefined()`, `TryParse()`, `GetNames()`, `GetValues()`) rely on reflection and boxing. On hot paths such as logging, serialization or UI binding this adds measurable allocations and CPU time. Reading `[Description]` attributes by hand needs even more reflection code. This generator emits plain `switch`-based extension methods at compile time, so every call is a direct lookup without reflection.

## Benefits

The generated enum extension methods provide significant performance improvements over reflection-based `Enum` methods:

- **ToStringFast()** - Avoids boxing and uses switch expressions
- **IsDefinedFast()** - Compile-time switch instead of runtime reflection
- **TryParseFast()** - Compile-time switch over member names; rejects numeric strings and unintended flag combinations, or opts in to case-insensitive and numeric input without reflection
- **GetNamesFast()/GetValuesFast()** - Returns pre-allocated arrays instead of reflection

## Attributes

```csharp
[GenerateEnumeratorExtensions]
```

## Usage

### Example

```csharp
using BB84.SourceGenerators.Attributes;

[GenerateEnumeratorExtensions]
public enum Status
{
    [System.ComponentModel.Description("Pending approval")]
    Pending = 0,
    Active = 1,
    [System.ComponentModel.Description("Temporarily inactive")]
    Inactive = 2,
    Deleted = 3
}
```

### Generated Methods

The generator creates the following extension methods:

- `ToStringFast()` - Returns the name of the enum value as a string
- `ToStringFast(string separator)` - Returns the member name, or the set single-bit member names joined with `separator`; only generated for `[Flags]` enums
- `IsDefinedFast(this TEnum value)` - Checks if an enum value is defined
- `IsDefinedFast(string name)` - Checks if an enum name is defined
- `TryParseFast(string? value, out TEnum result)` - Parses an exact member name (ordinal, case-sensitive) into the enum value (static method)
- `TryParseFast(string? value, out TEnum result, params string[] separators)` - Parses delimited member names into a combined value; only generated for `[Flags]` enums (static method)
- `TryParseFast(string? value, bool ignoreCase, bool allowNumeric, out TEnum result)` - Parses a trimmed member name, optionally case-insensitive, or a numeric value (static method)
- `TryParseFast(string? value, bool ignoreCase, bool allowNumeric, out TEnum result, params string[] separators)` - Parses delimited member names or numeric values into a combined value; only generated for `[Flags]` enums (static method)
- `GetNamesFast()` - Returns all enum names as an `IEnumerable<string>` (static method)
- `GetValuesFast()` - Returns all enum values as an `IEnumerable<TEnum>` (static method)
- `GetDescriptionFast()` - Returns the description from `[Description]` attribute, or the name if not present

### Usage Example

```csharp
var status = Status.Pending;

// Fast string conversion
string name = status.ToStringFast(); // "Pending"

// Check if defined
bool isDefined = status.IsDefinedFast(); // true
bool isNameDefined = StatusExtensions.IsDefinedFast("Active"); // true

// Parse a member name
bool parsed = StatusExtensions.TryParseFast("Active", out Status active); // true, Status.Active
bool numeric = StatusExtensions.TryParseFast("1", out _); // false, numeric strings are rejected

// Get description
string description = status.GetDescriptionFast(); // "Pending approval"

// Get all names and values
IEnumerable<string> names = StatusExtensions.GetNamesFast();
IEnumerable<Status> values = StatusExtensions.GetValuesFast();
```

### Accessibility and Nested Enums

The extensions class is declared in the namespace of the enum and has its effective accessibility: `public` if the enum and all containing types are public, otherwise `internal`. For a nested enum the class name joins the containing type names, so `Outer.Color` gets `OuterColorExtensions`:

```csharp
public class Outer
{
    [GenerateEnumeratorExtensions]
    public enum Color { Red, Green }
}

[GenerateEnumeratorExtensions]
internal enum Status { Active }  // internal static partial class StatusExtensions

string name = Outer.Color.Red.ToStringFast();            // "Red"
OuterColorExtensions.TryParseFast("Green", out Outer.Color green);
```

An enum that is, or is nested in, a `private` or `protected` type cannot be exposed at namespace level and reports `BB84SG0044`. An enum nested in a generic type reports `BB84SG0043`.

### Aliases

Members that share a value with an earlier member (aliases) are supported. Value-based methods (`ToStringFast()`, `IsDefinedFast(this TEnum value)`, `GetDescriptionFast()`) emit one case per distinct value, and the first declared member wins. Name-based methods (`IsDefinedFast(string name)`, `TryParseFast`) keep every member. `GetNamesFast()` and `GetValuesFast()` list every member, so `GetValuesFast()` contains the duplicate values, like `Enum.GetValues()`.

```csharp
[GenerateEnumeratorExtensions]
public enum State
{
    [System.ComponentModel.Description("Is active")]
    Active = 1,
    Enabled = Active,
    Inactive = 2
}

State.Enabled.ToStringFast();                            // "Active", first declared member
State.Enabled.GetDescriptionFast();                      // "Is active"
StateExtensions.IsDefinedFast("Enabled");                // true
StateExtensions.TryParseFast("Enabled", out State s);    // true, State.Active
StateExtensions.GetValuesFast();                         // Active, Active, Inactive
```

### Case-insensitive and Numeric Parsing

`TryParseFast(string? value, bool ignoreCase, bool allowNumeric, out TEnum result)` accepts the input that `Enum.TryParse(value, true, out result)` combined with `Enum.IsDefined` accepts, without reflection or boxing:

- Surrounding white space is ignored; `null`, empty and white-space values fail.
- With `ignoreCase: false`, the name must match exactly, like `TryParseFast(value, out result)`. With `ignoreCase: true`, names are compared with `StringComparison.OrdinalIgnoreCase` (culture-independent, no allocation). If two members only differ in casing, the first declared member wins.
- With `allowNumeric: true`, a value that is not a member name is parsed as the underlying integral type of the enum (`NumberStyles.Integer`, invariant culture). It is accepted only if it is a defined value (`IsDefinedFast()`). For `[Flags]` enums it is accepted if it only contains bits of defined members, so `"3"` parses as `Read | Write`.

The overloads are used by the [Environment Variables](environment-variables.md) and [Command Argument](command-argument.md) generators for enums that have `[GenerateEnumeratorExtensions]`.

```csharp
StatusExtensions.TryParseFast(" active ", true, false, out Status a);  // true, Status.Active
StatusExtensions.TryParseFast("active", false, false, out Status b);   // false, exact names only
StatusExtensions.TryParseFast("1", true, true, out Status c);          // true, Status.Active
StatusExtensions.TryParseFast("42", true, true, out Status d);         // false, not a defined value
StatusExtensions.TryParseFast("1", true, false, out Status e);         // false, numeric values not allowed
```

### Flags Enums

For enumerations decorated with `[Flags]`, the generator emits two additional overloads that convert combined values to and from separator-delimited member names.

`ToStringFast(string separator)` returns the member name if the value is a defined member (including `0` and composite members such as `All`). Otherwise it joins the names of all set single-bit members with `separator`, in declaration order. If the value contains bits that no single-bit member covers, it falls back to `Enum.ToString()`.

The additional `TryParseFast` overload parses member names delimited by any of the given separators and combines them with a bitwise OR. Each token is trimmed and empty tokens are skipped. The call fails, and `result` is set to `default`, if any token is not an exact member name or if no token remains. Without separators (`null` or empty) the overload behaves like the exact-name `TryParseFast`.

```csharp
[Flags]
[GenerateEnumeratorExtensions]
public enum Permissions
{
    None = 0,
    Read = 1,
    Write = 2,
    Execute = 4,
    All = Read | Write | Execute
}

(Permissions.Read | Permissions.Write).ToStringFast("|");                             // "Read|Write"
(Permissions.Read | Permissions.Write | Permissions.Execute).ToStringFast("|");       // "All", defined member
((Permissions)8).ToStringFast("|");                                                   // "8", uncovered bits

PermissionsExtensions.TryParseFast("Read|Write", out Permissions a, "|");             // true, Read | Write
PermissionsExtensions.TryParseFast("Read, Execute", out Permissions b, ",");          // true, Read | Execute
PermissionsExtensions.TryParseFast("Read | Write; Execute", out Permissions c, "|", ";"); // true, All
PermissionsExtensions.TryParseFast("Read|Unknown", out Permissions d, "|");           // false, None
PermissionsExtensions.TryParseFast("Read, Write", out Permissions e);                 // false, combinations need separators
```

The `TryParseFast(string? value, bool ignoreCase, bool allowNumeric, out TEnum result, params string[] separators)` overload splits the value the same way and parses each token with the case-insensitive and numeric rules above.

```csharp
PermissionsExtensions.TryParseFast("read, write", true, false, out Permissions f, ","); // true, Read | Write
PermissionsExtensions.TryParseFast("1, Execute", true, true, out Permissions g, ",");   // true, Read | Execute
PermissionsExtensions.TryParseFast("3", true, true, out Permissions h, ",");            // true, Read | Write
PermissionsExtensions.TryParseFast("8", true, true, out Permissions i, ",");            // false, undefined bit
```

## Diagnostics

| ID           | Severity | Description                                                         |
| ------------ | -------- | ------------------------------------------------------------------- |
| `BB84SG0043` | Error    | The enum is nested in a generic type                                |
| `BB84SG0044` | Error    | The enum, or a containing type, is `private` or `protected`         |
