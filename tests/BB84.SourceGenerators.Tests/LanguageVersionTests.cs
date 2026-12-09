// Copyright: 2026 Robert Peter Meyer
// License: MIT
//
// This source code is licensed under the MIT license found in the
// LICENSE file in the root directory of this source tree.
using BB84.SourceGenerators.Tests.Helpers;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace BB84.SourceGenerators.Tests;

/// <summary>
/// Locks in the minimum C# language versions documented in the README: every <see cref="SnapshotCases"/>
/// input, compiled at its minimum language version, must not produce errors that the same input does not
/// also produce at <see cref="LanguageVersion.Latest"/>. The injected attributes need C# 12; inputs that
/// declare partial properties need C# 13.
/// </summary>
[TestClass]
public sealed class LanguageVersionTests
{
#if NET
	private const LanguageVersion Minimum = LanguageVersion.CSharp12;
	private const LanguageVersion PartialPropertiesMinimum = LanguageVersion.CSharp13;

	private static readonly HashSet<string> PartialPropertyCases =
	[
		$"{nameof(ActionCommandGenerator)}/NotifyCanExecuteChanged",
		$"{nameof(EnvironmentVariablesGenerator)}/PartialProperties",
		$"{nameof(EnvironmentVariablesGenerator)}/Inheritance",
		$"{nameof(EnvironmentVariablesGenerator)}/Diagnostics",
		$"{nameof(NotificationsGenerator)}/AlsoNotifyExcludeHasChanged",
		$"{nameof(NotificationsGenerator)}/Diagnostics",
		$"{nameof(NotificationsGenerator)}/PartialHooks",
		$"{nameof(NotificationsGenerator)}/PartialProperties",
	];

	internal static readonly Generator[] Generators =
	[
		new(nameof(AbstractionGenerator), SnapshotCases.Abstraction, () => [new AbstractionGenerator()]),
		new(nameof(ActionCommandGenerator), SnapshotCases.ActionCommand, () => [new NotificationsGenerator(), new ActionCommandGenerator()]),
		new(nameof(AssemblyInformationGenerator), SnapshotCases.AssemblyInformation, () => [new AssemblyInformationGenerator()]),
		new(nameof(AutoMapperGenerator), SnapshotCases.AutoMapper, () => [new AutoMapperGenerator()]),
		new(nameof(BuilderGenerator), SnapshotCases.Builder, () => [new BuilderGenerator()]),
		new(nameof(CloneableGenerator), SnapshotCases.Cloneable, () => [new CloneableGenerator()]),
		new(nameof(CommandArgumentGenerator), SnapshotCases.CommandArgument, () => [new CommandArgumentGenerator()]),
		new(nameof(DecoratorGenerator), SnapshotCases.Decorator, () => [new DecoratorGenerator()]),
		new(nameof(DisposableGenerator), SnapshotCases.Disposable, () => [new DisposableGenerator()]),
		new(nameof(EnumeratorExtensionsGenerator), SnapshotCases.EnumeratorExtensions, () => [new EnumeratorExtensionsGenerator()]),
		new(nameof(EnvironmentVariablesGenerator), SnapshotCases.EnvironmentVariables, () => [new EnumeratorExtensionsGenerator(), new EnvironmentVariablesGenerator()]),
		new(nameof(EqualityGenerator), SnapshotCases.Equality, () => [new EqualityGenerator()]),
		new(nameof(FactoryGenerator), SnapshotCases.Factory, () => [new FactoryGenerator()]),
		new(nameof(IniFileGenerator), SnapshotCases.IniFile, () => [new IniFileGenerator()]),
		new(nameof(NotificationsGenerator), SnapshotCases.Notifications, () => [new NotificationsGenerator()]),
		new(nameof(SingletonGenerator), SnapshotCases.Singleton, () => [new SingletonGenerator()]),
		new(nameof(ToStringGenerator), SnapshotCases.ToStringOverride, () => [new ToStringGenerator()]),
		new(nameof(ValidatorGenerator), SnapshotCases.Validator, () => [new ValidatorGenerator()]),
	];

	/// <summary>
	/// Gets every generator and case name pair.
	/// </summary>
	public static IEnumerable<object[]> Cases
		=> Generators.SelectMany(static g => g.Cases.Keys.Select(caseName => new object[] { g.Name, caseName }));

	[TestMethod]
	[DynamicData(nameof(Cases))]
	public void GeneratedSourceCompilesAtMinimumLanguageVersion(string generatorName, string caseName)
	{
		Generator generator = Generators.Single(g => g.Name == generatorName);
		SnapshotCase snapshotCase = generator.Cases[caseName];

		LanguageVersion minimum = PartialPropertyCases.Contains($"{generatorName}/{caseName}") ? PartialPropertiesMinimum : Minimum;

		string[] latestErrors = GetErrors(snapshotCase, generator, LanguageVersion.Latest);
		string[] minimumErrors = GetErrors(snapshotCase, generator, minimum);

		string[] newErrors = [.. minimumErrors.Except(latestErrors)];
		Assert.IsEmpty(newErrors, $"C# {minimum.ToDisplayString()}:{Environment.NewLine}{string.Join(Environment.NewLine, newErrors)}");
	}

	private static string[] GetErrors(SnapshotCase snapshotCase, Generator generator, LanguageVersion languageVersion)
	{
		CSharpCompilation compilation = GeneratorDriverHarness.CreateCompilation(snapshotCase.Source, snapshotCase.Nullable, languageVersion: languageVersion);
		_ = GeneratorDriverHarness.CreateDriver(generator.Create(), languageVersion: languageVersion)
			.RunGeneratorsAndUpdateCompilation(compilation, out Compilation output, out _);

		return [.. output.GetDiagnostics()
			.Where(static d => d.Severity == DiagnosticSeverity.Error)
			.Select(static d => $"{d.Id} {d.Location.GetLineSpan()}: {d.GetMessage(System.Globalization.CultureInfo.InvariantCulture)}")];
	}

	internal sealed record Generator(string Name, IReadOnlyDictionary<string, SnapshotCase> Cases, Func<IIncrementalGenerator[]> Create);
#endif
}
