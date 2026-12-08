// Copyright: 2026 Robert Peter Meyer
// License: MIT
//
// This source code is licensed under the MIT license found in the
// LICENSE file in the root directory of this source tree.
using System.Text;

using BB84.SourceGenerators.Tests.Helpers;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace BB84.SourceGenerators.Tests;

/// <summary>
/// Locks in that generated code names types with <c>global::</c>: every <see cref="SnapshotCases"/> input is
/// compiled together with consumer declarations that shadow <c>System</c> and the root namespace of every
/// declared namespace, and the generated sources must still compile without errors.
/// </summary>
[TestClass]
public sealed class TypeQualificationTests
{
#if NET
	[TestMethod]
	[DynamicData(nameof(LanguageVersionTests.Cases), typeof(LanguageVersionTests))]
	public void GeneratedSourceCompilesWhenConsumerShadowsNamespaces(string generatorName, string caseName)
	{
		LanguageVersionTests.Generator generator = LanguageVersionTests.Generators.Single(g => g.Name == generatorName);
		SnapshotCase snapshotCase = generator.Cases[caseName];

		CSharpCompilation compilation = GeneratorDriverHarness.CreateCompilation(snapshotCase.Source, snapshotCase.Nullable);
		SyntaxTree shadowingTree = CSharpSyntaxTree.ParseText(CreateShadowingSource(compilation), GeneratorDriverHarness.ParseOptions);

		string[] baselineErrors = GetGeneratedErrors(compilation, generator);
		string[] shadowedErrors = GetGeneratedErrors(compilation.AddSyntaxTrees(shadowingTree), generator);

		// Only errors the shadowing introduces: some cases pin generated output that does not compile on its own.
		string[] newErrors = [.. shadowedErrors.Except(baselineErrors)];
		Assert.IsEmpty(newErrors, string.Join(Environment.NewLine, newErrors));
	}

	private static string[] GetGeneratedErrors(CSharpCompilation compilation, LanguageVersionTests.Generator generator)
	{
		_ = GeneratorDriverHarness.CreateDriver(generator.Create())
			.RunGeneratorsAndUpdateCompilation(compilation, out Compilation output, out _);

		HashSet<SyntaxTree> inputTrees = [.. compilation.SyntaxTrees];
		return [.. output.GetDiagnostics()
			.Where(d => d.Severity == DiagnosticSeverity.Error && d.Location.SourceTree is SyntaxTree tree && !inputTrees.Contains(tree))
			.Select(static d => $"{d.Id} {d.Location.GetLineSpan()}: {d.GetMessage(System.Globalization.CultureInfo.InvariantCulture)}")];
	}

	/// <summary>
	/// Declares, inside every namespace of the input, a type named <c>System</c> and an empty namespace for the
	/// root segment of every declared namespace, so that any type name without <c>global::</c> resolves to them.
	/// </summary>
	private static string CreateShadowingSource(CSharpCompilation compilation)
	{
		SyntaxTree tree = compilation.SyntaxTrees[0];
		SemanticModel model = compilation.GetSemanticModel(tree);

		string[] namespaces = [.. tree.GetRoot().DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>()
			.Select(declaration => model.GetDeclaredSymbol(declaration)!.ToDisplayString())
			.Distinct(StringComparer.Ordinal)];
		string[] roots = [.. namespaces.Select(static ns => ns.Split('.')[0]).Distinct(StringComparer.Ordinal)];

		StringBuilder sb = new();
		foreach (string ns in namespaces)
		{
			sb.Append("namespace ").Append(ns).AppendLine(" { internal class System { } ");
			foreach (string root in roots)
				sb.Append("namespace ").Append(root).AppendLine(" { } ");
			sb.AppendLine("}");
		}

		return sb.ToString();
	}
#endif
}
