// Copyright: 2026 Robert Peter Meyer
// License: MIT
//
// This source code is licensed under the MIT license found in the
// LICENSE file in the root directory of this source tree.
using System.Collections.Immutable;
using System.Text;

using BB84.SourceGenerators.Attributes;
using BB84.SourceGenerators.Helpers;
using BB84.SourceGenerators.Models;
using BB84.SourceGenerators.Requests;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace BB84.SourceGenerators;

/// <summary>
/// Responsible for generating equality members for classes and structs marked
/// with the <see cref="GenerateEqualityAttribute"/> attribute. The generated code includes
/// <c>Equals(object)</c>, <c>Equals(T)</c>, <c>GetHashCode()</c>,
/// <c>operator ==</c>, and <c>operator !=</c>, implementing <c>IEquatable&lt;T&gt;</c>.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class EqualityGenerator : IIncrementalGenerator
{
	private const int HashSeed = 17;
	private const int HashFactor = 31;

	private static readonly (string MetadataName, string TypeName, string ShortName) AttributeNames =
		GeneratorHelpers.GetAttributeNames<GenerateEqualityAttribute>();

	private static readonly string[] FileUsings =
	[
		NamespaceNames.System,
	];

	/// <inheritdoc/>
	public void Initialize(IncrementalGeneratorInitializationContext context)
	{
		// Register for classes
		GeneratorHelpers.RegisterRequestGenerator<EqualityRequest>(context, AttributeNames.MetadataName, GeneratorHelpers.IsClassNode, Transform, TrackingNames.Equality, ExecuteClass);

		// Register for structs
		GeneratorHelpers.RegisterRequestGenerator<EqualityRequest>(context, AttributeNames.MetadataName, GeneratorHelpers.IsStructNode, Transform, TrackingNames.EqualityStruct, ExecuteStruct);
	}

	private static GeneratorResult<EqualityRequest>? Transform(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken)
	{
		if (context.TargetNode is not TypeDeclarationSyntax typeDeclaration || context.TargetSymbol is not INamedTypeSymbol typeSymbol)
			return null;

		AttributeData attribute = context.Attributes[0];
		bool includeInherited = GetIncludeInherited(attribute);
		HashSet<string> excludedProperties = AttributeHelpers.GetExcludedProperties(attribute);
		ImmutableArray<PropertyDescriptor> properties = GeneratorHelpers.GetPropertyDescriptors(typeSymbol, excludedProperties, detectCollections: true, includeInherited: includeInherited);

		return GeneratorResult<EqualityRequest>.FromRequest(new EqualityRequest(TypeTargetInfo.Create(typeDeclaration, typeSymbol), properties.ToEquatableArray()));
	}

	private static void ExecuteClass(SourceProductionContext context, EqualityRequest request)
		=> Execute(context, request, isStruct: false);

	private static void ExecuteStruct(SourceProductionContext context, EqualityRequest request)
		=> Execute(context, request, isStruct: true);

	private static void Execute(SourceProductionContext context, EqualityRequest request, bool isStruct)
	{
		TypeTargetInfo type = request.Type;
		SourceBuilder sb = new();

		sb.BeginTypeFile(GeneratorNames.EqualityGeneratorFullName, type.NamespaceName, type.OuterClasses, FileUsings);

		AppendPartialType(sb, type.Name, type.Accessibility, request.Properties.AsImmutableArray(), isStruct);

		sb.EndTypeFile(type.OuterClasses);

		GeneratorHelpers.AddTypeSource(context, type.NamespaceName, type.OuterClasses, type.Name, "Equality", sb);
	}

	private static void AppendPartialType(SourceBuilder sb, string typeName, string accessibility, ImmutableArray<PropertyDescriptor> properties, bool isStruct)
	{
		string baseTypes = $"{TypeNames.IEquatableShortName}<{typeName}>";

		if (isStruct)
			sb.OpenStruct(accessibility, typeName, baseTypes);
		else
			sb.OpenClass(accessibility, typeName, baseTypes);

		AppendEqualsObject(sb, typeName, isStruct);
		sb.AppendLine();
		AppendEqualsT(sb, typeName, properties, isStruct);
		sb.AppendLine();
		AppendGetHashCode(sb, properties, isStruct);
		sb.AppendLine();
		AppendOperatorEquals(sb, typeName, isStruct);
		sb.AppendLine();
		AppendOperatorNotEquals(sb, typeName, isStruct);

		if (properties.Any(static p => GetStrategy(p) is EqualityStrategy.Sequence or EqualityStrategy.NullableImmutableArray))
			AppendSequenceHelpers(sb);

		if (properties.Any(static p => GetStrategy(p) is EqualityStrategy.Dictionary))
			AppendDictionaryHelpers(sb);

		if (isStruct)
			sb.CloseStruct();
		else
			sb.CloseClass();
	}

	/// <summary>
	/// Determines how the given property is compared and hashed.
	/// A non-nullable <c>ImmutableArray&lt;T&gt;</c> converts implicitly to a sequence, while a
	/// nullable one (<see cref="PropertyDescriptor.IsValueType"/> is <see langword="false"/>) does not.
	/// </summary>
	private static EqualityStrategy GetStrategy(PropertyDescriptor property) => property.CollectionKind switch
	{
		CollectionKind.Dictionary => EqualityStrategy.Dictionary,
		CollectionKind.ImmutableArray when !property.IsValueType => EqualityStrategy.NullableImmutableArray,
		CollectionKind.List or CollectionKind.Array or CollectionKind.ImmutableArray or CollectionKind.ReadOnlyCollection => EqualityStrategy.Sequence,
		_ => EqualityStrategy.Direct
	};

	private static void AppendEqualsObject(SourceBuilder sb, string typeName, bool isStruct)
	{
		sb.AppendLine("/// <inheritdoc/>");
		sb.AppendLine("public override bool Equals(object? obj)");
		sb.Indent();
		sb.AppendLine(isStruct ? $"=> obj is {typeName} other && Equals(other);" : $"=> Equals(obj as {typeName});");
		sb.Outdent();
	}

	private static void AppendEqualsT(SourceBuilder sb, string typeName, ImmutableArray<PropertyDescriptor> properties, bool isStruct)
	{
		sb.AppendLine("/// <inheritdoc/>");
		sb.AppendLine(isStruct ? $"public bool Equals({typeName} other)" : $"public bool Equals({typeName}? other)");
		sb.OpenBrace();

		// A struct is never null nor reference-equal, so the guards only apply to classes.
		if (!isStruct)
		{
			sb.AppendLine("if (other is null)");
			sb.Indent();
			sb.AppendLine("return false;");
			sb.Outdent();
			sb.AppendLine();
			sb.AppendLine("if (ReferenceEquals(this, other))");
			sb.Indent();
			sb.AppendLine("return true;");
			sb.Outdent();
			sb.AppendLine();

			// Instances of different runtime types are never equal, which keeps Equals symmetric across derived classes.
			sb.AppendLine("if (other.GetType() != GetType())");
			sb.Indent();
			sb.AppendLine("return false;");
			sb.Outdent();
			sb.AppendLine();
		}

		if (properties.Length > 0)
		{

			StringBuilder returnExpr = new();
			returnExpr.Append("return ");

			for (int i = 0; i < properties.Length; i++)
			{
				if (i > 0)
					returnExpr.Append("\n" + new string(' ', (sb.IndentLevel + 1) * 2) + "&& ");

				returnExpr.Append(BuildEqualsExpression(properties[i]));
			}

			returnExpr.Append(';');
			sb.AppendLine(returnExpr.ToString());
		}
		else
		{
			sb.AppendLine("return true;");
		}

		sb.CloseBrace();
	}

	private static void AppendGetHashCode(SourceBuilder sb, ImmutableArray<PropertyDescriptor> properties, bool isStruct)
	{
		sb.AppendLine("/// <inheritdoc/>");
		sb.AppendLine("public override int GetHashCode()");
		sb.OpenBrace();

		if (properties.Length == 0)
		{
			// All instances of a struct without properties are equal, and its base implementation is reflection-based.
			sb.AppendLine(isStruct ? "return 0;" : "return base.GetHashCode();");
		}
		else
		{
			sb.AppendLine("unchecked");
			sb.OpenBrace();
			sb.AppendLine($"int hash = {HashSeed};");

			foreach (PropertyDescriptor property in properties)
				sb.AppendLine($"hash = hash * {HashFactor} + {BuildHashCodeExpression(property)};");

			sb.AppendLine("return hash;");
			sb.CloseBrace();
		}

		sb.CloseBrace();
	}

	private static void AppendOperatorEquals(SourceBuilder sb, string typeName, bool isStruct)
	{
		string nullable = isStruct ? string.Empty : "?";
		sb.AppendSummary($"Determines whether two <see cref=\"{typeName}\"/> instances are equal.");
		sb.AppendLine($"public static bool operator ==({typeName}{nullable} left, {typeName}{nullable} right)");
		sb.Indent();
		sb.AppendLine(isStruct ? "=> left.Equals(right);" : "=> Equals(left, right);");
		sb.Outdent();
	}

	private static void AppendOperatorNotEquals(SourceBuilder sb, string typeName, bool isStruct)
	{
		string nullable = isStruct ? string.Empty : "?";
		sb.AppendSummary($"Determines whether two <see cref=\"{typeName}\"/> instances are not equal.");
		sb.AppendLine($"public static bool operator !=({typeName}{nullable} left, {typeName}{nullable} right)");
		sb.Indent();
		sb.AppendLine(isStruct ? "=> !left.Equals(right);" : "=> !Equals(left, right);");
		sb.Outdent();
	}

	private static string BuildEqualsExpression(PropertyDescriptor property) => GetStrategy(property) switch
	{
		EqualityStrategy.Dictionary => $"DictionaryEquals({property.Name}, other.{property.Name})",
		EqualityStrategy.Sequence => $"CollectionEquals({property.Name}, other.{property.Name})",
		EqualityStrategy.NullableImmutableArray => $"CollectionEquals({NullableImmutableArrayAsSequence(property, string.Empty)}, {NullableImmutableArrayAsSequence(property, "other.")})",
		// EqualityComparer<T>.Default avoids boxing value types, unlike object.Equals(object, object).
		_ => $"{GlobalTypeNames.EqualityComparer}<{property.TypeName}>.Default.Equals({property.Name}, other.{property.Name})"
	};

	private static string BuildHashCodeExpression(PropertyDescriptor property) => GetStrategy(property) switch
	{
		EqualityStrategy.Dictionary => $"DictionaryHashCode({property.Name})",
		EqualityStrategy.Sequence => $"CollectionHashCode({property.Name})",
		EqualityStrategy.NullableImmutableArray => $"CollectionHashCode({NullableImmutableArrayAsSequence(property, string.Empty)})",
		_ => property.IsValueType
			? $"{property.Name}.GetHashCode()"
			: $"({property.Name}?.GetHashCode() ?? 0)"
	};

	private static string NullableImmutableArrayAsSequence(PropertyDescriptor property, string prefix)
		=> $"({prefix}{property.Name}.HasValue ? ({GlobalTypeNames.IEnumerable}<{property.ElementTypeName}>){prefix}{property.Name}.Value : null)";

	private static void AppendSequenceHelpers(SourceBuilder sb)
	{
		sb.AppendLine();
		sb.AppendLine($"private static bool CollectionEquals<T>({GlobalTypeNames.IEnumerable}<T>? left, {GlobalTypeNames.IEnumerable}<T>? right)");
		sb.OpenBrace();
		sb.AppendLine("if (ReferenceEquals(left, right))");
		sb.Indent();
		sb.AppendLine("return true;");
		sb.Outdent();
		sb.AppendLine("if (left is null || right is null)");
		sb.Indent();
		sb.AppendLine("return false;");
		sb.Outdent();
		sb.AppendLine($"return {GlobalTypeNames.Enumerable}.SequenceEqual(left, right);");
		sb.CloseBrace();

		sb.AppendLine();
		sb.AppendLine($"private static int CollectionHashCode<T>({GlobalTypeNames.IEnumerable}<T>? sequence)");
		sb.OpenBrace();
		sb.AppendLine("if (sequence is null)");
		sb.Indent();
		sb.AppendLine("return 0;");
		sb.Outdent();
		sb.AppendLine("unchecked");
		sb.OpenBrace();
		sb.AppendLine($"int hash = {HashSeed};");
		sb.AppendLine("foreach (T item in sequence)");
		sb.Indent();
		sb.AppendLine($"hash = hash * {HashFactor} + (item?.GetHashCode() ?? 0);");
		sb.Outdent();
		sb.AppendLine("return hash;");
		sb.CloseBrace();
		sb.CloseBrace();
	}

	private static void AppendDictionaryHelpers(SourceBuilder sb)
	{
		sb.AppendLine();
		sb.AppendLine($"private static bool DictionaryEquals<TKey, TValue>({GlobalTypeNames.IReadOnlyDictionary}<TKey, TValue>? left, {GlobalTypeNames.IReadOnlyDictionary}<TKey, TValue>? right)");
		sb.OpenBrace();
		sb.AppendLine("if (ReferenceEquals(left, right))");
		sb.Indent();
		sb.AppendLine("return true;");
		sb.Outdent();
		sb.AppendLine("if (left is null || right is null || left.Count != right.Count)");
		sb.Indent();
		sb.AppendLine("return false;");
		sb.Outdent();
		sb.AppendLine($"foreach ({GlobalTypeNames.KeyValuePair}<TKey, TValue> pair in left)");
		sb.OpenBrace();
		sb.AppendLine("if (!right.ContainsKey(pair.Key) || !Equals(pair.Value, right[pair.Key]))");
		sb.Indent();
		sb.AppendLine("return false;");
		sb.Outdent();
		sb.CloseBrace();
		sb.AppendLine("return true;");
		sb.CloseBrace();

		sb.AppendLine();
		sb.AppendLine($"private static int DictionaryHashCode<TKey, TValue>({GlobalTypeNames.IReadOnlyDictionary}<TKey, TValue>? dictionary)");
		sb.OpenBrace();
		sb.AppendLine("if (dictionary is null)");
		sb.Indent();
		sb.AppendLine("return 0;");
		sb.Outdent();
		sb.AppendLine("unchecked");
		sb.OpenBrace();
		// Order-independent: entry hashes are combined with XOR, so the seed must be 0.
		sb.AppendLine("int hash = 0;");
		sb.AppendLine($"foreach ({GlobalTypeNames.KeyValuePair}<TKey, TValue> pair in dictionary)");
		sb.Indent();
		sb.AppendLine($"hash ^= (pair.Key?.GetHashCode() ?? 0) * {HashFactor} + (pair.Value?.GetHashCode() ?? 0);");
		sb.Outdent();
		sb.AppendLine("return hash;");
		sb.CloseBrace();
		sb.CloseBrace();
	}

	private static bool GetIncludeInherited(AttributeData attribute)
		=> AttributeHelpers.GetNamedArgument(attribute, nameof(GenerateEqualityAttribute.IncludeInherited), false);

	/// <summary>
	/// Describes how a property is compared and hashed in the generated members.
	/// </summary>
	private enum EqualityStrategy
	{
		/// <summary>Compared with <c>EqualityComparer&lt;T&gt;.Default.Equals(left, right)</c>.</summary>
		Direct,
		/// <summary>Compared element-wise as a sequence.</summary>
		Sequence,
		/// <summary>A nullable <c>ImmutableArray&lt;T&gt;</c>, compared element-wise after conversion to a sequence.</summary>
		NullableImmutableArray,
		/// <summary>Compared key/value-wise as a dictionary.</summary>
		Dictionary
	}
}
