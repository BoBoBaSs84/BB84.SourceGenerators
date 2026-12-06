// Copyright: 2026 Robert Peter Meyer
// License: MIT
//
// This source code is licensed under the MIT license found in the
// LICENSE file in the root directory of this source tree.
namespace BB84.SourceGenerators.Models;

/// <summary>
/// The cacheable description of an outer (containing) type declaration that a generated partial
/// declaration is nested in.
/// </summary>
/// <param name="Name">The name of the type, used for hint names; generic types carry their arity (e.g. <c>Outer`1</c>).</param>
/// <param name="Declaration">
/// The partial declaration header, matching the declared type: its modifiers, type keyword and type
/// parameters (e.g. <c>public readonly partial record struct Outer&lt;T&gt;</c>).
/// </param>
internal sealed record OuterTypeInfo(string Name, string Declaration);
