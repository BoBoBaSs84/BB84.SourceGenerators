// Copyright: 2026 Robert Peter Meyer
// License: MIT
//
// This source code is licensed under the MIT license found in the
// LICENSE file in the root directory of this source tree.
using System.Collections.Immutable;
using System.Reflection;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace BB84.SourceGenerators.Tests;

/// <summary>
/// Runtime generator-driver tests for <see cref="EnumeratorExtensionsGenerator"/>. These run the
/// generator in-process so its emitted extension source and diagnostics can be asserted directly.
/// </summary>
[TestClass]
public sealed class EnumeratorExtensionsGeneratorDriverTests
{
	private static readonly MetadataReference[] References =
	[
		MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
		MetadataReference.CreateFromFile(typeof(Attribute).Assembly.Location),
		MetadataReference.CreateFromFile(typeof(System.ComponentModel.DescriptionAttribute).Assembly.Location),
		MetadataReference.CreateFromFile(Assembly.Load("System.Runtime").Location),
		MetadataReference.CreateFromFile(Assembly.Load("netstandard").Location),
	];

	[TestMethod]
	public void ShouldDetectDescriptionAttributeWhenUnqualified()
	{
		string source = @"
using System.ComponentModel;
using BB84.SourceGenerators.Attributes;

namespace TestNamespace
{
	[GenerateEnumeratorExtensions]
	public enum MyEnum
	{
		[Description(""No value"")]
		None = 0,
		[DescriptionAttribute(""One value"")]
		One = 1,
		[System.ComponentModel.Description(""Two value"")]
		Two = 2,
		Three = 3
	}
}";

		(ImmutableArray<Diagnostic> diagnostics, string[] generatedSources) = RunGenerator(source);

		Assert.IsEmpty(diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));
		Assert.IsNotEmpty(generatedSources);

		string generated = generatedSources.First(s => s.Contains("GetDescriptionFast(this MyEnum value)"));
		Assert.Contains("MyEnum.None => \"No value\"", generated);
		Assert.Contains("MyEnum.One => \"One value\"", generated);
		Assert.Contains("MyEnum.Two => \"Two value\"", generated);
		Assert.Contains("MyEnum.Three => nameof(MyEnum.Three)", generated);
	}

	[TestMethod]
	public void ShouldGenerateSource()
	{
		string source = @"
using BB84.SourceGenerators.Attributes;

namespace TestNamespace
{
  [GenerateEnumeratorExtensions]
  public enum MyEnum
  {
    None = 0,
    One = 1,
    Two = 2
  }
}";

		(ImmutableArray<Diagnostic> diagnostics, string[] generatedSources) = RunGenerator(source);

		Assert.IsEmpty(diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));
		Assert.IsNotEmpty(generatedSources);
		string generated = generatedSources.First(s => s.Contains("MyEnumExtensions"));
		Assert.Contains("public static partial class MyEnumExtensions", generated);
		Assert.Contains("ToStringFast", generated);
		Assert.Contains("IsDefinedFast", generated);
		Assert.Contains("GetNamesFast", generated);
		Assert.Contains("GetValuesFast", generated);
	}

	[TestMethod]
	public void ShouldGenerateTryParseFastWithoutFlagsOverloadForPlainEnum()
	{
		string source = @"
using BB84.SourceGenerators.Attributes;

namespace TestNamespace
{
	[GenerateEnumeratorExtensions]
	public enum MyEnum
	{
		None = 0,
		One = 1
	}
}";

		(ImmutableArray<Diagnostic> diagnostics, string[] generatedSources) = RunGenerator(source);

		Assert.IsEmpty(diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));
		string generated = generatedSources.First(s => s.Contains("MyEnumExtensions"));
		Assert.Contains("#nullable enable", generated);
		Assert.Contains("public static bool TryParseFast(string? value, out MyEnum result)", generated);
		Assert.Contains("case nameof(MyEnum.One):", generated);
		Assert.Contains("result = MyEnum.One;", generated);
		Assert.DoesNotContain("params string[] separators", generated);
		Assert.DoesNotContain("ToStringFast(this MyEnum value, string separator)", generated);
	}

	[TestMethod]
	public void ShouldGenerateTryParseFastSeparatorOverloadForFlagsEnum()
	{
		string source = @"
using System;
using BB84.SourceGenerators.Attributes;

namespace TestNamespace
{
	[Flags]
	[GenerateEnumeratorExtensions]
	public enum MyFlags : long
	{
		None = 0,
		Read = 1,
		Write = 2,
		All = Read | Write
	}
}";

		(ImmutableArray<Diagnostic> diagnostics, string[] generatedSources) = RunGenerator(source);

		Assert.IsEmpty(diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));
		string generated = generatedSources.First(s => s.Contains("MyFlagsExtensions"));
		Assert.Contains("public static bool TryParseFast(string? value, out MyFlags result)", generated);
		Assert.Contains("public static bool TryParseFast(string? value, out MyFlags result, params string[] separators)", generated);
		Assert.Contains("value.Split(separators, StringSplitOptions.RemoveEmptyEntries)", generated);
		Assert.Contains("combined |= flag;", generated);
	}

	[TestMethod]
	public void ShouldGenerateToStringFastSeparatorOverloadForSingleBitMembersOnly()
	{
		string source = @"
using System;
using BB84.SourceGenerators.Attributes;

namespace TestNamespace
{
	[Flags]
	[GenerateEnumeratorExtensions]
	public enum MyFlags
	{
		None = 0,
		Read = 1,
		Write = 2,
		ReadWrite = Read | Write,
		Top = 1 << 31
	}
}";

		(ImmutableArray<Diagnostic> diagnostics, string[] generatedSources) = RunGenerator(source);

		Assert.IsEmpty(diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));
		string generated = generatedSources.First(s => s.Contains("MyFlagsExtensions"));
		Assert.Contains("public static string ToStringFast(this MyFlags value, string separator)", generated);
		Assert.Contains("remaining &= ~MyFlags.Read;", generated);
		Assert.Contains("remaining &= ~MyFlags.Write;", generated);
		Assert.Contains("remaining &= ~MyFlags.Top;", generated);
		Assert.DoesNotContain("remaining &= ~MyFlags.None;", generated);
		Assert.DoesNotContain("remaining &= ~MyFlags.ReadWrite;", generated);
		Assert.Contains(": string.Join(separator, names);", generated);
	}

	[TestMethod]
	public void ShouldDetectFullyQualifiedFlagsAttribute()
	{
		string source = @"
using BB84.SourceGenerators.Attributes;

namespace TestNamespace
{
	[System.FlagsAttribute]
	[GenerateEnumeratorExtensions]
	public enum MyFlags
	{
		None = 0,
		Read = 1
	}
}";

		(ImmutableArray<Diagnostic> diagnostics, string[] generatedSources) = RunGenerator(source);

		Assert.IsEmpty(diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));
		string generated = generatedSources.First(s => s.Contains("MyFlagsExtensions"));
		Assert.Contains("params string[] separators", generated);
	}

	[TestMethod]
	public void ShouldEmitOneValueArmPerDistinctValueForAliases()
	{
		string source = @"
using System.ComponentModel;
using BB84.SourceGenerators.Attributes;

namespace TestNamespace
{
	[GenerateEnumeratorExtensions]
	public enum Status
	{
		[Description(""Active value"")]
		Active = 1,
		[Description(""Enabled value"")]
		Enabled = Active,
		Inactive = 2,
		Disabled = 2
	}
}";

		(ImmutableArray<Diagnostic> diagnostics, string[] generatedSources) = RunGenerator(source);

		Assert.IsEmpty(diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));
		string generated = generatedSources.First(s => s.Contains("StatusExtensions"));
		Assert.Contains("Status.Active => nameof(Status.Active),", generated);
		Assert.DoesNotContain("Status.Enabled => nameof(Status.Enabled),", generated);
		Assert.DoesNotContain("Status.Disabled => nameof(Status.Disabled),", generated);
		Assert.Contains("Status.Active => \"Active value\",", generated);
		Assert.DoesNotContain("Status.Enabled => \"Enabled value\",", generated);
		Assert.DoesNotContain("Status.Enabled => true,", generated);
		Assert.Contains("nameof(Status.Enabled) => true,", generated);
		Assert.Contains("case nameof(Status.Enabled):", generated);
		Assert.Contains("Status.Disabled,", generated);
	}

	[TestMethod]
	public void ShouldCompileFlagsEnumWithAliases()
	{
		string source = @"
using System;
using BB84.SourceGenerators.Attributes;

namespace TestNamespace
{
	[Flags]
	[GenerateEnumeratorExtensions]
	public enum MyFlags : sbyte
	{
		None = 0,
		Empty = None,
		Read = 1,
		CanRead = Read,
		Top = sbyte.MinValue,
		Sign = -128
	}
}";

		(ImmutableArray<Diagnostic> diagnostics, string[] generatedSources) = RunGenerator(source);

		Assert.IsEmpty(diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));
		string generated = generatedSources.First(s => s.Contains("MyFlagsExtensions"));
		Assert.Contains("MyFlags.Top => true,", generated);
		Assert.DoesNotContain("MyFlags.Sign => true,", generated);
		Assert.DoesNotContain("MyFlags.Empty => true,", generated);
		Assert.DoesNotContain("MyFlags.CanRead => true,", generated);
		Assert.DoesNotContain("remaining &= ~MyFlags.CanRead;", generated);
	}

	[TestMethod]
	public void EmptyEnumShouldNotGenerate()
	{
		string source = @"
using BB84.SourceGenerators.Attributes;

namespace TestNamespace
{
  [GenerateEnumeratorExtensions]
  public enum EmptyEnum
  {
  }
}";

		(ImmutableArray<Diagnostic> diagnostics, string[] generatedSources) = RunGenerator(source);

		// Empty enum should not produce generator output (generator returns early)
		string[] nonAttributeSources = [.. generatedSources.Where(s => !s.Contains("class") || s.Contains("Extensions")).Where(s => s.Contains("EmptyEnumExtensions"))];
		Assert.IsEmpty(nonAttributeSources, "Empty enum should not produce extension methods.");
	}

	[TestMethod]
	public void InternalEnumShouldGenerateInternalExtensionsClass()
	{
		string source = @"
using BB84.SourceGenerators.Attributes;

namespace TestNamespace
{
	[GenerateEnumeratorExtensions]
	internal enum Status { Active, Inactive }
}";

		(ImmutableArray<Diagnostic> diagnostics, string[] generatedSources) = RunGenerator(source);

		Assert.IsEmpty(diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));
		string generated = generatedSources.Single(s => s.Contains("StatusExtensions"));
		Assert.Contains("internal static partial class StatusExtensions", generated);
	}

	[TestMethod]
	[DataRow("public class Outer", "public")]
	[DataRow("internal class Outer", "internal")]
	[DataRow("public struct Outer", "public")]
	public void NestedEnumShouldGenerateExtensionsClassWithEffectiveAccessibility(string outerDeclaration, string expectedAccessibility)
	{
		string source = $@"
using BB84.SourceGenerators.Attributes;

namespace TestNamespace
{{
	{outerDeclaration}
	{{
		[GenerateEnumeratorExtensions]
		public enum Color {{ Red, Green }}
	}}

	public class Other
	{{
		[GenerateEnumeratorExtensions]
		public enum Color {{ Blue }}
	}}
}}";

		(ImmutableArray<Diagnostic> diagnostics, string[] generatedSources) = RunGenerator(source);

		Assert.IsEmpty(diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));
		string generated = generatedSources.Single(s => s.Contains("OuterColorExtensions"));
		Assert.Contains($"{expectedAccessibility} static partial class OuterColorExtensions", generated);
		Assert.Contains("public static string ToStringFast(this Outer.Color value)", generated);
		Assert.Contains("Outer.Color.Red => nameof(Outer.Color.Red)", generated);
		Assert.ContainsSingle(generatedSources.Where(s => s.Contains("public static partial class OtherColorExtensions")));
	}

	[TestMethod]
	[DataRow("public class Outer { [GenerateEnumeratorExtensions] private enum Color { Red } }", "Outer.Color")]
	[DataRow("public class Outer { [GenerateEnumeratorExtensions] protected enum Color { Red } }", "Outer.Color")]
	[DataRow("public class Outer { private class Inner { [GenerateEnumeratorExtensions] public enum Color { Red } } }", "Outer.Inner.Color")]
	public void InaccessibleNestedEnumShouldReportDiagnostic(string declaration, string enumName)
	{
		string source = $@"
using BB84.SourceGenerators.Attributes;

namespace TestNamespace
{{
	{declaration}
}}";

		(ImmutableArray<Diagnostic> diagnostics, string[] generatedSources) = RunGenerator(source);

		Diagnostic diagnostic = diagnostics.Single(d => d.Severity == DiagnosticSeverity.Error);
		Assert.AreEqual("BB84SG0044", diagnostic.Id);
		Assert.Contains($"'{enumName}'", diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture));
		Assert.IsFalse(generatedSources.Any(s => s.Contains("ColorExtensions")));
	}

	[TestMethod]
	public void EnumNestedInGenericTypeShouldReportDiagnostic()
	{
		string source = @"
using BB84.SourceGenerators.Attributes;

namespace TestNamespace
{
	public class Outer<T>
	{
		[GenerateEnumeratorExtensions]
		public enum Color { Red }
	}
}";

		(ImmutableArray<Diagnostic> diagnostics, string[] generatedSources) = RunGenerator(source);

		Diagnostic diagnostic = diagnostics.Single(d => d.Severity == DiagnosticSeverity.Error);
		Assert.AreEqual("BB84SG0043", diagnostic.Id);
		Assert.IsFalse(generatedSources.Any(s => s.Contains("ColorExtensions")));
	}

	private static (ImmutableArray<Diagnostic> Diagnostics, string[] GeneratedSources) RunGenerator(string source)
	{
		SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source);

		CSharpCompilation compilation = CSharpCompilation.Create(
			assemblyName: "EnumeratorExtensionsDriverTestAssembly",
			syntaxTrees: [syntaxTree],
			references: References,
			options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

		IIncrementalGenerator[] generators = [new AttributeSourceGenerator(), new EnumeratorExtensionsGenerator()];

		GeneratorDriver driver = CSharpGeneratorDriver.Create(generators);
		driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation outputCompilation, out ImmutableArray<Diagnostic> generatorDiagnostics);

		GeneratorDriverRunResult runResult = driver.GetRunResult();
		string[] generatedSources = [.. runResult.GeneratedTrees.Select(t => t.GetText().ToString())];

		// Include compilation diagnostics so the generated code is verified to compile.
		ImmutableArray<Diagnostic> diagnostics = generatorDiagnostics.AddRange(outputCompilation.GetDiagnostics());

		return (diagnostics, generatedSources);
	}
}
