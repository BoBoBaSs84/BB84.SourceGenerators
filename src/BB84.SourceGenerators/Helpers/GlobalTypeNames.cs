// Copyright: 2026 Robert Peter Meyer
// License: MIT
//
// This source code is licensed under the MIT license found in the
// LICENSE file in the root directory of this source tree.
namespace BB84.SourceGenerators.Helpers;

/// <summary>
/// Contains the <c>global::</c>-qualified names of framework types that the generators emit into consumer code.
/// </summary>
/// <remarks>
/// Emitted code always names types with <c>global::</c> so that consumer types or namespaces with the same
/// name as the first segment (e.g. a type named <c>System</c>) cannot shadow them. The unqualified names in
/// <see cref="TypeNames"/> stay in use for symbol comparison, metadata lookup, hint names and diagnostics.
/// </remarks>
internal static class GlobalTypeNames
{
	internal const string Prefix = "global::";

	internal const string ArgumentException = Prefix + TypeNames.ArgumentException;
	internal const string ArgumentNullException = Prefix + TypeNames.ArgumentNullException;
	internal const string DescriptionAttribute = Prefix + TypeNames.DescriptionAttribute;
	internal const string Encoding = Prefix + NamespaceNames.SystemText + ".Encoding";
	internal const string Enum = Prefix + NamespaceNames.System + ".Enum";
	internal const string Enumerable = Prefix + TypeNames.Enumerable;
	internal const string EqualityComparer = Prefix + TypeNames.EqualityComparer;
	internal const string ExcludeFromCodeCoverage = Prefix + TypeNames.ExcludeFromCodeCoverage;
	internal const string IEnumerable = Prefix + TypeNames.IEnumerable;
	internal const string IReadOnlyDictionary = Prefix + TypeNames.IReadOnlyDictionary;
	internal const string KeyValuePair = Prefix + TypeNames.KeyValuePair;
	internal const string Lazy = Prefix + NamespaceNames.System + ".Lazy";
	internal const string NotSupportedException = Prefix + NamespaceNames.System + ".NotSupportedException";
	internal const string SetsRequiredMembers = Prefix + NamespaceNames.SystemDiagnosticsCodeAnalysis + ".SetsRequiredMembers";
	internal const string StringBuilder = Prefix + TypeNames.StringBuilder;
}
