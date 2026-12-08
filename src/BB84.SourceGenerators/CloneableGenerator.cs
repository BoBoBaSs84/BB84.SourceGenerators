// Copyright: 2026 Robert Peter Meyer
// License: MIT
//
// This source code is licensed under the MIT license found in the
// LICENSE file in the root directory of this source tree.
using System.Collections.Immutable;

using BB84.SourceGenerators.Attributes;
using BB84.SourceGenerators.Extensions;
using BB84.SourceGenerators.Helpers;
using BB84.SourceGenerators.Models;
using BB84.SourceGenerators.Requests;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace BB84.SourceGenerators;

/// <summary>
/// Responsible for generating clone methods for classes and structs marked
/// with the <see cref="GenerateCloneableAttribute"/> attribute. The generated code includes
/// a <c>Clone()</c> method for shallow copying and a <c>DeepClone()</c> method that
/// recursively deep clones reference-type properties also marked with
/// <see cref="GenerateCloneableAttribute"/> and collection properties, implementing <c>ICloneable</c>.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class CloneableGenerator : IIncrementalGenerator
{
	private const string FeatureName = "Cloneable";

	private static readonly (string MetadataName, string TypeName, string ShortName) AttributeNames =
		GeneratorHelpers.GetAttributeNames<GenerateCloneableAttribute>();

	/// <inheritdoc/>
	public void Initialize(IncrementalGeneratorInitializationContext context)
	{
		// Register for classes
		GeneratorHelpers.RegisterRequestGenerator<CloneableRequest>(context, AttributeNames.MetadataName, GeneratorHelpers.IsClassNode, Transform, TrackingNames.CloneableClass, ExecuteClass);

		// Register for structs
		GeneratorHelpers.RegisterRequestGenerator<CloneableRequest>(context, AttributeNames.MetadataName, GeneratorHelpers.IsStructNode, Transform, TrackingNames.CloneableStruct, ExecuteStruct);
	}

	private static GeneratorResult<CloneableRequest>? Transform(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken)
	{
		if (context.TargetNode is not TypeDeclarationSyntax typeDeclaration || context.TargetSymbol is not INamedTypeSymbol typeSymbol)
			return null;

		HashSet<string> excludedProperties = AttributeHelpers.GetExcludedProperties(context.Attributes[0]);
		ImmutableArray<PropertyDescriptor> properties = GeneratorHelpers.GetPropertyDescriptors(typeSymbol, excludedProperties, requireSetter: true, cloneableAttributeName: AttributeNames.MetadataName);

		return GeneratorResult<CloneableRequest>.FromRequest(new CloneableRequest(TypeTargetInfo.Create(typeDeclaration, typeSymbol), properties.ToEquatableArray()));
	}

	private static void ExecuteClass(SourceProductionContext context, CloneableRequest request)
	{
		TypeTargetInfo type = request.Type;
		ImmutableArray<PropertyDescriptor> properties = request.Properties.AsImmutableArray();

		SourceBuilder sb = new();

		sb.BeginTypeFile(GeneratorNames.CloneableGeneratorFullName, type.NamespaceName, type.OuterClasses, GetUsings(properties));

		AppendPartialClass(sb, type.Name, type.Accessibility, properties);

		sb.EndTypeFile(type.OuterClasses);

		GeneratorHelpers.AddTypeSource(context, type.NamespaceName, type.OuterClasses, type.Name, FeatureName, sb);
	}

	private static void ExecuteStruct(SourceProductionContext context, CloneableRequest request)
	{
		TypeTargetInfo type = request.Type;
		ImmutableArray<PropertyDescriptor> properties = request.Properties.AsImmutableArray();

		SourceBuilder sb = new();

		sb.BeginTypeFile(GeneratorNames.CloneableGeneratorFullName, type.NamespaceName, type.OuterClasses, GetUsings(properties));

		AppendPartialStruct(sb, type.Name, type.Accessibility, properties);

		sb.EndTypeFile(type.OuterClasses);

		GeneratorHelpers.AddTypeSource(context, type.NamespaceName, type.OuterClasses, type.Name, FeatureName, sb);
	}

	private static List<string> GetUsings(ImmutableArray<PropertyDescriptor> properties)
	{
		bool needsGeneric = false;
		bool needsImmutable = false;
		bool needsLinq = false;

		foreach (PropertyDescriptor property in properties)
		{
			if (property.CollectionKind is CollectionKind.List or CollectionKind.Dictionary or CollectionKind.ReadOnlyCollection)
				needsGeneric = true;
			if (property.CollectionKind == CollectionKind.ImmutableArray)
				needsImmutable = true;
			if (property.CollectionKind != CollectionKind.None && (property.IsElementCloneable || property.IsDictionaryValueCloneable))
				needsLinq = true;
		}

		List<string> usings = [NamespaceNames.System];

		if (needsGeneric)
			usings.Add(NamespaceNames.SystemCollectionsGeneric);
		if (needsImmutable)
			usings.Add(NamespaceNames.SystemCollectionsImmutable);
		if (needsLinq)
			usings.Add(NamespaceNames.SystemLinq);

		return usings;
	}

	private static void AppendPartialClass(SourceBuilder sb, string className, string accessibility, ImmutableArray<PropertyDescriptor> properties)
	{
		sb.OpenClass(accessibility, className, TypeNames.ICloneableShortName);

		AppendCloneMethod(sb, className, properties, isStruct: false);
		sb.AppendLine();
		AppendDeepCloneMethod(sb, className, properties, isStruct: false);
		sb.AppendLine();
		AppendICloneableClone(sb);

		sb.CloseClass();
	}

	private static void AppendPartialStruct(SourceBuilder sb, string structName, string accessibility, ImmutableArray<PropertyDescriptor> properties)
	{
		sb.OpenStruct(accessibility, structName, TypeNames.ICloneableShortName);

		AppendCloneMethod(sb, structName, properties, isStruct: true);
		sb.AppendLine();
		AppendDeepCloneMethod(sb, structName, properties, isStruct: true);
		sb.AppendLine();
		AppendICloneableClone(sb);

		sb.CloseStruct();
	}

	private static void AppendCloneMethod(SourceBuilder sb, string typeName, ImmutableArray<PropertyDescriptor> properties, bool isStruct)
	{
		sb.AppendSummary($"Creates a shallow copy of this <see cref=\"{typeName}\"/> instance.");
		sb.AppendLine($"/// <returns>A new <see cref=\"{typeName}\"/> instance with the same property values.</returns>");
		sb.AppendLine($"public {typeName} Clone()");
		sb.OpenBrace();

		if (isStruct)
			sb.AppendLine("return this;");
		else
			AppendInitializer(sb, $"new {typeName}", properties, static p => $"this.{p.Name}");

		sb.CloseBrace();
	}

	private static void AppendDeepCloneMethod(SourceBuilder sb, string typeName, ImmutableArray<PropertyDescriptor> properties, bool isStruct)
	{
		sb.AppendLine("/// <summary>");
		sb.AppendLine($"/// Creates a deep copy of this <see cref=\"{typeName}\"/> instance.");
		sb.AppendLine("/// Reference-type properties marked with <c>[GenerateCloneable]</c> are recursively deep cloned.");
		sb.AppendLine("/// Collection properties are deep copied with their elements.");
		sb.AppendLine("/// </summary>");
		sb.AppendLine($"/// <returns>A new <see cref=\"{typeName}\"/> instance with deeply cloned property values.</returns>");
		sb.AppendLine($"public {typeName} DeepClone()");
		sb.OpenBrace();

		// init-only and required members can only be set in an object initializer or with expression
		AppendInitializer(sb, isStruct ? "this with" : $"new {typeName}", properties, GetDeepCloneExpression);

		sb.CloseBrace();
	}

	private static void AppendInitializer(SourceBuilder sb, string creation, ImmutableArray<PropertyDescriptor> properties, Func<PropertyDescriptor, string> expression)
	{
		sb.AppendLine($"return {creation}");
		sb.OpenBrace();

		foreach (PropertyDescriptor property in properties)
			sb.AppendLine($"{property.Name} = {expression(property)},");

		sb.Outdent();
		sb.AppendLine("};");
	}

	private static string GetDeepCloneExpression(PropertyDescriptor property)
	{
		string src = $"this.{property.Name}";
		DeepCloneRule rule = DeepCloneRules.TryGetValue(property.CollectionKind, out DeepCloneRule? kindRule) ? kindRule : DefaultDeepCloneRule;
		bool nullAware = rule.SupportsNullable && property.IsNullable;

		return rule.IsCloneable(property)
			? $"{src}{(nullAware ? "?" : string.Empty)}{rule.CloneSuffix(src)}"
			: nullAware
				? $"{src} is not null ? {rule.Copy(property, src)} : null"
				: rule.Copy(property, src);
	}

	private static readonly DeepCloneRule DefaultDeepCloneRule =
		new(static p => p.IsCloneable, static _ => "?.DeepClone()", static (_, src) => src, SupportsNullable: false);

	private static readonly Dictionary<CollectionKind, DeepCloneRule> DeepCloneRules = new()
	{
		[CollectionKind.List] = new(
			static p => p.IsElementCloneable,
			static _ => ".Select(x => x.DeepClone()).ToList()",
			static (p, src) => $"new List<{p.ElementTypeName}>({src})",
			SupportsNullable: true),
		[CollectionKind.Dictionary] = new(
			static p => p.IsDictionaryValueCloneable,
			// pass the comparer so the clone keeps the original key semantics
			static src => $".ToDictionary(kvp => kvp.Key, kvp => kvp.Value.DeepClone(), {src}.Comparer)",
			static (p, src) => $"new Dictionary<{p.ElementTypeName}, {p.DictionaryValueTypeName}>({src}, {src}.Comparer)",
			SupportsNullable: true),
		[CollectionKind.Array] = new(
			static p => p.IsElementCloneable,
			static _ => ".Select(x => x.DeepClone()).ToArray()",
			static (p, src) => $"({p.TypeName}){src}.Clone()",
			SupportsNullable: true),
		// ImmutableArray is a value type; shallow copy is fine for non-cloneable elements
		[CollectionKind.ImmutableArray] = new(
			static p => p.IsElementCloneable,
			static _ => ".Select(x => x.DeepClone()).ToImmutableArray()",
			static (_, src) => src,
			SupportsNullable: false),
		[CollectionKind.ReadOnlyCollection] = new(
			static p => p.IsElementCloneable,
			static _ => ".Select(x => x.DeepClone()).ToList().AsReadOnly()",
			static (p, src) => $"new List<{p.ElementTypeName}>({src}).AsReadOnly()",
			SupportsNullable: true),
	};

	private static void AppendICloneableClone(SourceBuilder sb)
	{
		sb.AppendLine("/// <inheritdoc/>");
		sb.AppendLine($"object {TypeNames.ICloneableShortName}.Clone()");
		sb.Indent();
		sb.AppendLine("=> DeepClone();");
		sb.Outdent();
	}

	/// <summary>
	/// Describes how a property of a given collection kind is deep cloned.
	/// </summary>
	/// <param name="IsCloneable">Determines whether the property's elements (or the property itself) are deep cloned.</param>
	/// <param name="CloneSuffix">Builds the expression appended to the source expression to deep clone it.</param>
	/// <param name="Copy">Builds the copy expression from the property and the source expression when not deep cloned.</param>
	/// <param name="SupportsNullable">Indicates whether nullable properties are guarded against <see langword="null"/>.</param>
	private sealed record DeepCloneRule(
		Func<PropertyDescriptor, bool> IsCloneable,
		Func<string, string> CloneSuffix,
		Func<PropertyDescriptor, string, string> Copy,
		bool SupportsNullable);
}
