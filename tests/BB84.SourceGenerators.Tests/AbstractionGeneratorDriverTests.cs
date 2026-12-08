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
/// Runtime generator-driver tests for <see cref="AbstractionGenerator"/>. Unlike
/// <c>AbstractionGeneratorTests</c> (which exercises pre-compiled providers), these run the
/// generator in-process so its emitted interface and implementation source can be asserted directly.
/// </summary>
[TestClass]
public sealed class AbstractionGeneratorDriverTests
{
	private static readonly MetadataReference[] References =
	[
		MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
		MetadataReference.CreateFromFile(typeof(Attribute).Assembly.Location),
		MetadataReference.CreateFromFile(Assembly.Load("System.Runtime").Location),
		MetadataReference.CreateFromFile(Assembly.Load("netstandard").Location),
	];

	[TestMethod]
	public void ShouldGenerateInterfaceAndImplementationForStaticClass()
	{
		const string source = @"
using BB84.SourceGenerators.Attributes;

namespace TestNamespace
{
	public static class Calculator
	{
		public static int Value { get; set; }
		public static int Add(int a, int b) => a + b;
	}

	[GenerateAbstraction(typeof(Calculator), typeof(ICalculatorProvider), typeof(CalculatorProvider))]
	internal sealed partial class CalculatorProvider { }

	public partial interface ICalculatorProvider { }
}";
		string[] generated = RunGenerator(source);

		string iface = generated.First(s => s.Contains("partial interface ICalculatorProvider"));
		Assert.Contains("int Value { get; set; }", iface);
		Assert.Contains("int Add(int a, int b);", iface);

		string impl = generated.First(s => s.Contains("partial class CalculatorProvider"));
		Assert.Contains("partial class CalculatorProvider : ICalculatorProvider", impl);
		Assert.Contains("Calculator.Value", impl);
		Assert.Contains("Calculator.Add(a, b)", impl);
	}

	[TestMethod]
	public void ShouldExcludeSpecifiedProperties()
	{
		const string source = @"
using BB84.SourceGenerators.Attributes;

namespace TestNamespace
{
	public static class Settings
	{
		public static int Visible { get; set; }
		public static int Hidden { get; set; }
	}

	[GenerateAbstraction(typeof(Settings), typeof(ISettingsProvider), typeof(SettingsProvider),
		ExcludeProperties = new string[] { ""Hidden"" })]
	internal sealed partial class SettingsProvider { }

	public partial interface ISettingsProvider { }
}";
		string[] generated = RunGenerator(source);

		string iface = generated.First(s => s.Contains("partial interface ISettingsProvider"));
		Assert.Contains("Visible", iface);
		Assert.DoesNotContain("Hidden", iface);
	}

	[TestMethod]
	public void ShouldExcludeSpecifiedMethods()
	{
		const string source = @"
using BB84.SourceGenerators.Attributes;

namespace TestNamespace
{
	public static class Service
	{
		public static void Keep() { }
		public static void Drop() { }
	}

	[GenerateAbstraction(typeof(Service), typeof(IServiceProvider2), typeof(ServiceProvider2),
		ExcludeMethods = new string[] { ""Drop"" })]
	internal sealed partial class ServiceProvider2 { }

	public partial interface IServiceProvider2 { }
}";
		string[] generated = RunGenerator(source);

		string iface = generated.First(s => s.Contains("partial interface IServiceProvider2"));
		Assert.Contains("Keep()", iface);
		Assert.DoesNotContain("Drop()", iface);
	}

	[TestMethod]
	public void ShouldEmitOutParameterModifier()
	{
		const string source = @"
using BB84.SourceGenerators.Attributes;

namespace TestNamespace
{
	public static class Parser
	{
		public static bool TryParse(string text, out int result) { result = 0; return false; }
	}

	[GenerateAbstraction(typeof(Parser), typeof(IParserProvider), typeof(ParserProvider))]
	internal sealed partial class ParserProvider { }

	public partial interface IParserProvider { }
}";
		string[] generated = RunGenerator(source);

		string iface = generated.First(s => s.Contains("partial interface IParserProvider"));
		Assert.Contains("out int result", iface);

		string impl = generated.First(s => s.Contains("partial class ParserProvider"));
		Assert.Contains("out result", impl);
	}

	[TestMethod]
	public void ShouldEmitParamsRefAndInModifiers()
	{
		const string source = @"
using BB84.SourceGenerators.Attributes;

namespace TestNamespace
{
	public static class Modifiers
	{
		public static int Sum(params int[] values) => 0;
		public static void ByRef(ref int x) { }
		public static void ByIn(in int x) { }
	}

	[GenerateAbstraction(typeof(Modifiers), typeof(IModifiersProvider), typeof(ModifiersProvider))]
	internal sealed partial class ModifiersProvider { }

	public partial interface IModifiersProvider { }
}";
		string[] generated = RunGenerator(source);

		string iface = generated.First(s => s.Contains("partial interface IModifiersProvider"));
		Assert.Contains("params int[] values", iface);
		Assert.Contains("ref int x", iface);
		Assert.Contains("in int x", iface);
	}

	[TestMethod]
	public void ReadOnlyStaticPropertyShouldEmitGetterOnly()
	{
		const string source = @"
using BB84.SourceGenerators.Attributes;

namespace TestNamespace
{
	public static class Config
	{
		public static int ReadOnlyValue { get; }
	}

	[GenerateAbstraction(typeof(Config), typeof(IConfigProvider), typeof(ConfigProvider))]
	internal sealed partial class ConfigProvider { }

	public partial interface IConfigProvider { }
}";
		string[] generated = RunGenerator(source);

		string iface = generated.First(s => s.Contains("partial interface IConfigProvider"));
		Assert.Contains("ReadOnlyValue { get; }", iface);
		Assert.DoesNotContain("ReadOnlyValue { get; set;", iface);
	}

	[TestMethod]
	public void PublicImplementationShouldNotReportMissingXmlComments()
	{
		const string source = @"
using BB84.SourceGenerators.Attributes;

namespace TestNamespace
{
	/// <summary>Calculator.</summary>
	public static class Calculator
	{
		/// <summary>Value.</summary>
		public static int Value { get; set; }
		/// <summary>Add.</summary>
		public static int Add(int a, int b) => a + b;
	}

	/// <summary>Calculator provider.</summary>
	[GenerateAbstraction(typeof(Calculator), typeof(ICalculatorProvider), typeof(CalculatorProvider))]
	public sealed partial class CalculatorProvider { }

	/// <summary>Calculator abstraction.</summary>
	public partial interface ICalculatorProvider { }
}";
		CSharpParseOptions parseOptions = new(LanguageVersion.Latest, DocumentationMode.Diagnose);
		SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source, parseOptions);

		CSharpCompilation compilation = CSharpCompilation.Create(
			assemblyName: "AbstractionDriverTestAssembly",
			syntaxTrees: [syntaxTree],
			references: References,
			options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

		IIncrementalGenerator[] generators = [new AttributeSourceGenerator(), new AbstractionGenerator()];

		// The generated trees must be parsed with documentation diagnostics enabled for CS1591 to surface.
		GeneratorDriver driver = CSharpGeneratorDriver.Create(generators.Select(GeneratorExtensions.AsSourceGenerator), parseOptions: parseOptions);
		driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation outputCompilation, out _);

		string impl = driver.GetRunResult().GeneratedTrees.Select(t => t.GetText().ToString()).First(s => s.Contains("partial class CalculatorProvider"));
		Assert.Contains("/// <inheritdoc/>", impl);

		ImmutableArray<Diagnostic> missingDocs = [.. outputCompilation.GetDiagnostics().Where(d => d.Id == "CS1591")];
		Assert.IsEmpty(missingDocs);
	}

	[TestMethod]
	public void GenericMethodShouldKeepTypeParametersAndConstraints()
	{
		const string source = @"
using BB84.SourceGenerators.Attributes;

namespace TestNamespace
{
	/// <summary>Store.</summary>
	public static class Store
	{
		/// <summary>Echo.</summary>
		public static T Echo<T>(T value) where T : class => value;
		/// <summary>Pick.</summary>
		public static TKey Pick<TKey, TValue>(TKey key, TValue value) where TKey : System.IComparable<TKey>, new() where TValue : struct => key;
	}

	/// <summary>Store provider.</summary>
	[GenerateAbstraction(typeof(Store), typeof(IStoreProvider), typeof(StoreProvider))]
	public sealed partial class StoreProvider { }

	/// <summary>Store abstraction.</summary>
	public partial interface IStoreProvider { }
}";
		CSharpParseOptions parseOptions = new(LanguageVersion.Latest, DocumentationMode.Diagnose);
		SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source, parseOptions);

		CSharpCompilation compilation = CSharpCompilation.Create(
			assemblyName: "AbstractionDriverTestAssembly",
			syntaxTrees: [syntaxTree],
			references: References,
			options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

		IIncrementalGenerator[] generators = [new AttributeSourceGenerator(), new AbstractionGenerator()];

		GeneratorDriver driver = CSharpGeneratorDriver.Create(generators.Select(GeneratorExtensions.AsSourceGenerator), parseOptions: parseOptions);
		driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation outputCompilation, out _);

		string[] generated = [.. driver.GetRunResult().GeneratedTrees.Select(t => t.GetText().ToString())];
		string abstraction = generated.First(s => s.Contains("partial interface IStoreProvider"));
		string impl = generated.First(s => s.Contains("partial class StoreProvider"));

		Assert.Contains("/// <inheritdoc cref=\"global::TestNamespace.Store.Echo{T}(T)\"/>", abstraction);
		Assert.Contains("T Echo<T>(T value) where T : class;", abstraction);
		Assert.Contains("TKey Pick<TKey, TValue>(TKey key, TValue value) where TKey : global::System.IComparable<TKey>, new() where TValue : struct;", abstraction);
		Assert.Contains("=> global::TestNamespace.Store.Echo<T>(value);", impl);
		Assert.Contains("=> global::TestNamespace.Store.Pick<TKey, TValue>(key, value);", impl);

		// Only the abstraction output: the injected attributes need references this minimal set lacks on net472.
		// CS1574: unresolvable cref in the generated <inheritdoc>.
		ImmutableArray<Diagnostic> problems = [.. outputCompilation.GetDiagnostics()
			.Where(d => d.Location.SourceTree?.FilePath.Contains("StoreProvider") == true)
			.Where(d => d.Severity == DiagnosticSeverity.Error || d.Id == "CS1574")];
		Assert.IsEmpty(problems, string.Join(Environment.NewLine, problems));
	}

	private static string[] RunGenerator(string source)
	{
		SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source);

		CSharpCompilation compilation = CSharpCompilation.Create(
			assemblyName: "AbstractionDriverTestAssembly",
			syntaxTrees: [syntaxTree],
			references: References,
			options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

		IIncrementalGenerator[] generators = [new AttributeSourceGenerator(), new AbstractionGenerator()];

		GeneratorDriver driver = CSharpGeneratorDriver.Create(generators);
		driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out _);

		GeneratorDriverRunResult runResult = driver.GetRunResult();
		return [.. runResult.GeneratedTrees.Select(t => t.GetText().ToString())];
	}
}
