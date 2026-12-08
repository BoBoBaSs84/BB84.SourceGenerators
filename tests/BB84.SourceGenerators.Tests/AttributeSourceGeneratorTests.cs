// Copyright: 2026 Robert Peter Meyer
// License: MIT
//
// This source code is licensed under the MIT license found in the
// LICENSE file in the root directory of this source tree.
using System.Collections.Immutable;
using System.Reflection;

using BB84.SourceGenerators.Attributes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace BB84.SourceGenerators.Tests;

[TestClass]
public sealed class AttributeSourceGeneratorAttributeCoverageTests
{
	private static readonly MetadataReference[] References =
	[
		MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
		MetadataReference.CreateFromFile(typeof(Attribute).Assembly.Location),
		MetadataReference.CreateFromFile(typeof(System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute).Assembly.Location),
		MetadataReference.CreateFromFile(Assembly.Load("System.Runtime").Location),
		MetadataReference.CreateFromFile(Assembly.Load("netstandard").Location),
	];

	private static readonly (string[] Sources, ImmutableArray<Diagnostic> CompilationErrors) GeneratorRun = RunAttributeGenerator();

	private static readonly string[] GeneratedAttributeSources = GeneratorRun.Sources;

	[TestMethod]
	public void AttributeSourceGeneratorShouldGenerateAllEmbeddedAttributes()
	{
		string[] expectedAttributeClassNames =
		[
			nameof(ActionCommandAttribute),
			nameof(AlsoNotifyAttribute),
			nameof(DisposeResourceAttribute),
			nameof(ExcludeFromNotificationAttribute),
			nameof(GenerateAbstractionAttribute),
			nameof(GenerateAssemblyInformationAttribute),
			nameof(GenerateBuilderAttribute),
			nameof(GenerateCloneableAttribute),
			nameof(GenerateCommandArgumentAttribute),
			nameof(GenerateDecoratorAttribute),
			nameof(GenerateDisposableAttribute),
			nameof(EnvironmentVariableNameAttribute),
			nameof(GenerateEnvironmentVariablesAttribute),
			nameof(GenerateEqualityAttribute),
			nameof(GenerateFactoryAttribute),
			nameof(GenerateFactoryKeyAttribute),
			nameof(GenerateEnumeratorExtensionsAttribute),
			nameof(GenerateIniFileAttribute),
			nameof(GenerateNotificationsAttribute),
			nameof(NotifyCanExecuteChangedAttribute),
			nameof(GenerateSingletonAttribute),
			nameof(GenerateIniFileSectionAttribute),
			nameof(GenerateIniFileValueAttribute),
			nameof(GenerateToStringAttribute),
			nameof(GenerateValidatorAttribute),
			nameof(GenerateAutoMapperAttribute),
			nameof(PropertyMappingAttribute),
			nameof(ToStringFormatAttribute),
			nameof(ToStringOrderAttribute),
			nameof(ToStringIncludeAttribute)
		];

		Assert.HasCount(expectedAttributeClassNames.Length, GeneratedAttributeSources,
			$"Expected exactly {expectedAttributeClassNames.Length} generated attribute sources, but found {GeneratedAttributeSources.Length}.");

		foreach (string attributeClassName in expectedAttributeClassNames)
		{
			Assert.Contains(
				source => source.Contains($"class {attributeClassName}"), GeneratedAttributeSources,
				$"Expected generated source for '{attributeClassName}' was not found.");
		}
	}

	[TestMethod]
	public void AttributeSourceGeneratorShouldExcludeAllGeneratedAttributesFromCodeCoverage()
	{
		foreach (string source in GeneratedAttributeSources)
		{
			Assert.Contains("[global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]", source,
				"Every generated attribute must be excluded from code coverage.");
		}
	}

	[TestMethod]
	public void AttributeSourceGeneratorShouldEmitCompilableSourcesWithoutUsings()
	{
		ImmutableArray<Diagnostic> errors = GeneratorRun.CompilationErrors;

		Assert.IsEmpty(errors, string.Join("\n", errors.Take(15)));
	}

	private static (string[] Sources, ImmutableArray<Diagnostic> CompilationErrors) RunAttributeGenerator()
	{
		const string source = "namespace TestNamespace { public sealed class Marker { } }";

		SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source);

		CSharpCompilation compilation = CSharpCompilation.Create(
			assemblyName: "AttributeCoverageTestAssembly",
			syntaxTrees: [syntaxTree],
			references: References,
			options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

		GeneratorDriver driver = CSharpGeneratorDriver.Create(new AttributeSourceGenerator());
		driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation outputCompilation, out ImmutableArray<Diagnostic> diagnostics);

		Assert.IsEmpty(diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));

		GeneratorDriverRunResult runResult = driver.GetRunResult();
		// The test source has no usings, so the emitted sources must not depend on any imported namespace.
		ImmutableArray<Diagnostic> compilationErrors = [.. outputCompilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error)];

		return ([.. runResult.GeneratedTrees.Select(t => t.GetText().ToString())], compilationErrors);
	}
}
