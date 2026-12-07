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
/// Runtime generator-driver tests for <see cref="FactoryGenerator"/>. These run the generator
/// in-process so its emitted source and diagnostics can be asserted directly.
/// </summary>
[TestClass]
public sealed class FactoryGeneratorDriverTests
{
	private static readonly MetadataReference[] References =
	[
		MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
		MetadataReference.CreateFromFile(typeof(Attribute).Assembly.Location),
		MetadataReference.CreateFromFile(Assembly.Load("System.Runtime").Location),
		MetadataReference.CreateFromFile(Assembly.Load("netstandard").Location),
	];

	// Inaccessible type, unknown type parameter, missing type arguments: the errors an invalid 'new X()' produces.
	private static readonly string[] InvalidConstructionIds = ["CS0122", "CS0246", "CS0305"];

	[TestMethod]
	public void ShouldGenerateSource()
	{
		string source = @"
using BB84.SourceGenerators.Attributes;

namespace TestNamespace
{
	public interface IAnimal { }

	public class Dog : IAnimal { }
	public class Cat : IAnimal { }

	[GenerateFactory(typeof(IAnimal))]
	public static partial class AnimalFactory
	{
	}
}";

		(ImmutableArray<Diagnostic> diagnostics, string[] generatedSources) = RunGenerator(source);

		Assert.IsEmpty(diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));
		Assert.IsNotEmpty(generatedSources);
		string generated = generatedSources.First(s => s.Contains("partial class AnimalFactory"));
		Assert.Contains("Create(string key)", generated);
		Assert.Contains("Dog", generated);
		Assert.Contains("Cat", generated);
		Assert.Contains("GetKeys()", generated);
	}

	[TestMethod]
	public void ShouldUseCustomKey()
	{
		string source = @"
using BB84.SourceGenerators.Attributes;

namespace TestNamespace
{
	public interface IVehicle { }

	[GenerateFactoryKey(""sedan"")]
	public class Car : IVehicle { }

	[GenerateFactory(typeof(IVehicle))]
	public static partial class VehicleFactory
	{
	}
}";

		(ImmutableArray<Diagnostic> diagnostics, string[] generatedSources) = RunGenerator(source);

		Assert.IsEmpty(diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));
		Assert.IsNotEmpty(generatedSources);
		string generated = generatedSources.First(s => s.Contains("partial class VehicleFactory"));
		Assert.Contains("sedan", generated);
	}

	[TestMethod]
	public void ShouldReportDiagnosticForNonInterfaceType()
	{
		string source = @"
using BB84.SourceGenerators.Attributes;

namespace TestNamespace
{
	public class NotAnInterface { }

	[GenerateFactory(typeof(NotAnInterface))]
	public static partial class BadFactory
	{
	}
}";

		(ImmutableArray<Diagnostic> diagnostics, string[] generatedSources) = RunGenerator(source);

		Assert.IsNotEmpty(diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error && d.Id == "BB84SG0004"));
	}

	[TestMethod]
	public void ShouldReportDiagnosticForDuplicateKeys()
	{
		string source = @"
using BB84.SourceGenerators.Attributes;

namespace TestNamespace
{
	public interface IService { }

	[GenerateFactoryKey(""same"")]
	public class ServiceA : IService { }

	[GenerateFactoryKey(""same"")]
	public class ServiceB : IService { }

	[GenerateFactory(typeof(IService))]
	public static partial class ServiceFactory
	{
	}
}";

		(ImmutableArray<Diagnostic> diagnostics, string[] generatedSources) = RunGenerator(source);

		Assert.IsNotEmpty(diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error && d.Id == "BB84SG0005"));
	}

	[TestMethod]
	public void NoImplementationsShouldGenerateSource()
	{
		string source = @"
using BB84.SourceGenerators.Attributes;

namespace TestNamespace
{
	public interface IEmpty { }

	[GenerateFactory(typeof(IEmpty))]
	public static partial class EmptyFactory
	{
	}
}";

		(ImmutableArray<Diagnostic> diagnostics, string[] generatedSources) = RunGenerator(source);

		Assert.IsEmpty(diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));
		Assert.IsNotEmpty(generatedSources);
	}

	[TestMethod]
	public void GenericAndInaccessibleImplementationsShouldBeSkipped()
	{
		string source = @"
using BB84.SourceGenerators.Attributes;

namespace TestNamespace
{
	public interface IShape { }

	public class Circle : IShape { }
	public class Box<T> : IShape { }

	public class Outer<T>
	{
		public class InnerOfGeneric : IShape { }
	}

	public class Container
	{
		private class Hidden : IShape { }
	}

	[GenerateFactory(typeof(IShape))]
	public static partial class ShapeFactory
	{
		private class Own : IShape { }
	}
}";

		(ImmutableArray<Diagnostic> diagnostics, string[] generatedSources, Compilation output) = RunGeneratorWithOutput(source, References);

		Assert.IsEmpty(diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));
		Assert.IsEmpty(output.GetDiagnostics().Where(d => InvalidConstructionIds.Contains(d.Id)));
		string generated = generatedSources.First(s => s.Contains("partial class ShapeFactory"));
		Assert.Contains("\"Circle\"", generated);
		Assert.Contains("\"Own\"", generated);
		Assert.DoesNotContain("Box", generated);
		Assert.DoesNotContain("InnerOfGeneric", generated);
		Assert.DoesNotContain("Hidden", generated);
	}

	[TestMethod]
	public void ImplementationsFromReferencedAssembliesShouldBeSkipped()
	{
		CSharpCompilation library = CSharpCompilation.Create(
			assemblyName: "FactoryDriverTestLibrary",
			syntaxTrees: [CSharpSyntaxTree.ParseText(@"
namespace Library
{
	public interface IPlugin { }
	public class PublicPlugin : IPlugin { }
	internal class InternalPlugin : IPlugin { }
}")],
			references: References,
			options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

		string source = @"
using BB84.SourceGenerators.Attributes;

namespace TestNamespace
{
	public class LocalPlugin : Library.IPlugin { }

	[GenerateFactory(typeof(Library.IPlugin))]
	public static partial class PluginFactory
	{
	}
}";

		(ImmutableArray<Diagnostic> diagnostics, string[] generatedSources, Compilation output) = RunGeneratorWithOutput(source, [.. References, library.ToMetadataReference()]);

		Assert.IsEmpty(diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));
		Assert.IsEmpty(output.GetDiagnostics().Where(d => InvalidConstructionIds.Contains(d.Id)));
		string generated = generatedSources.First(s => s.Contains("partial class PluginFactory"));
		Assert.Contains("\"LocalPlugin\"", generated);
		Assert.DoesNotContain("PublicPlugin", generated);
		Assert.DoesNotContain("InternalPlugin", generated);
	}

	private static (ImmutableArray<Diagnostic> Diagnostics, string[] GeneratedSources) RunGenerator(string source)
	{
		(ImmutableArray<Diagnostic> diagnostics, string[] generatedSources, _) = RunGeneratorWithOutput(source, References);
		return (diagnostics, generatedSources);
	}

	private static (ImmutableArray<Diagnostic> Diagnostics, string[] GeneratedSources, Compilation Output) RunGeneratorWithOutput(string source, MetadataReference[] references)
	{
		SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source);

		CSharpCompilation compilation = CSharpCompilation.Create(
			assemblyName: "FactoryDriverTestAssembly",
			syntaxTrees: [syntaxTree],
			references: references,
			options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

		IIncrementalGenerator[] generators = [new AttributeSourceGenerator(), new FactoryGenerator()];

		GeneratorDriver driver = CSharpGeneratorDriver.Create(generators);
		driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation output, out ImmutableArray<Diagnostic> diagnostics);

		GeneratorDriverRunResult runResult = driver.GetRunResult();
		string[] generatedSources = [.. runResult.GeneratedTrees.Select(t => t.GetText().ToString())];

		return (diagnostics, generatedSources, output);
	}
}
