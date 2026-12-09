// Copyright: 2026 Robert Peter Meyer
// License: MIT
//
// This source code is licensed under the MIT license found in the
// LICENSE file in the root directory of this source tree.
namespace BB84.SourceGenerators.Attributes;

/// <summary>
/// Specifies how collection properties are formatted in the generated <c>ToString()</c> output.
/// </summary>
internal enum CollectionFormat
{
	/// <summary>
	/// Shows only the element count: <c>Count = 3</c>.
	/// </summary>
	Count = 0,

	/// <summary>
	/// Formats elements inline: <c>[item1, item2]</c> for list-like collections and
	/// <c>{key1: val1, key2: val2}</c> for dictionaries. This is the default.
	/// </summary>
	Elements = 1,

	/// <summary>
	/// Shows the runtime type name and element count: e.g. <c>List`1 (Count = 3)</c>.
	/// </summary>
	TypeAndCount = 2,
}

/// <summary>
/// Indicates that the decorated <c>class</c> or <c>struct</c> should have a <c>ToString()</c> override generated for it.
/// The generated method returns a formatted string containing the type name and all (or selected)
/// public property values in the format <c>TypeName { Prop1 = val1, Prop2 = val2 }</c>.
/// Opt-in option is also available. Then only the properties marked with <see cref="ToStringIncludeAttribute"/> will be
/// included in the <c>ToString()</c> override.
/// </summary>
/// <param name="excludeProperties">The property names to exclude from the generated <c>ToString()</c> output.</param>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false, AllowMultiple = false)]
internal sealed class GenerateToStringAttribute(params string[] excludeProperties) : Attribute
{
	/// <summary>
	/// Initializes a new instance of the <see cref="GenerateToStringAttribute"/> class.
	/// </summary>
	public GenerateToStringAttribute() : this([])
	{ }

	/// <summary>
	/// Gets the property names to exclude from the generated <c>ToString()</c> output.
	/// </summary>
	public string[] ExcludeProperties => excludeProperties;

	/// <summary>
	/// Gets or sets how collection properties are formatted in the generated <c>ToString()</c> output.
	/// Defaults to <see cref="CollectionFormat.Count"/>.
	/// </summary>
	public CollectionFormat CollectionFormat { get; set; } = CollectionFormat.Count;

	/// <summary>
	/// Gets or sets the separator string used between properties in the generated <c>ToString()</c> output.
	/// Defaults to <c>", "</c>.
	/// </summary>
	public string Separator { get; set; } = ", ";

	/// <summary>
	/// Gets or sets a value indicating whether to generate an <see cref="System.IFormattable"/> implementation.
	/// When <see langword="true"/>, the class implements <see cref="System.IFormattable"/> and properties whose types
	/// implement <see cref="System.IFormattable"/> receive the <c>formatProvider</c> parameter.
	/// Defaults to <see langword="false"/>.
	/// </summary>
	public bool Formattable { get; set; }

	/// <summary>
	/// Gets or sets the placeholder string rendered when a nullable property value is <see langword="null"/>.
	/// When <see langword="null"/> (the default), null values produce an empty string (standard interpolation behavior).
	/// Common values: <c>"null"</c>, <c>"&lt;null&gt;"</c>.
	/// </summary>
	public string? NullPlaceholder { get; set; }

	/// <summary>
	/// Gets or sets a value indicating whether to include inherited public properties from base classes
	/// in the generated <c>ToString()</c> output.
	/// When <see langword="true"/>, the generator walks the base type hierarchy and appends inherited properties
	/// after the declared properties. The <c>excludeProperties</c> list applies to inherited members as well.
	/// Defaults to <see langword="false"/>.
	/// </summary>
	public bool IncludeInherited { get; set; }

	/// <summary>
	/// When true, only the Properties marked with <see cref="ToStringIncludeAttribute"/> will be printed.
	/// </summary>
	public bool OptIn { get; set; }
}
