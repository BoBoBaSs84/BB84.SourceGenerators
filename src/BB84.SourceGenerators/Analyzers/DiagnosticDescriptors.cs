// Copyright: 2026 Robert Peter Meyer
// License: MIT
//
// This source code is licensed under the MIT license found in the
// LICENSE file in the root directory of this source tree.
using Microsoft.CodeAnalysis;

namespace BB84.SourceGenerators.Analyzers;

/// <summary>
/// Represents a collection of <see cref="DiagnosticDescriptor"/> instances used by the source generator analyzers
/// </summary>
internal static class DiagnosticDescriptors
{
	/// <summary>
	/// The category shared by all diagnostics of the source generators.
	/// </summary>
	private const string Category = "BB84.SourceGenerators";

	/// <summary>
	/// Represents a diagnostic error indicating that the [GenerateValidator] attribute has been applied to
	/// an abstract class, which is not supported.
	/// </summary>
	internal static readonly DiagnosticDescriptor AbstractClassDiagnostic = Error(
		id: "BB84SG0001",
		title: "GenerateValidator cannot be applied to abstract classes",
		messageFormat: "The [GenerateValidator] attribute cannot be applied to abstract class '{0}'");

	/// <summary>
	/// Represents a diagnostic error indicating that the [GenerateSingleton] attribute has been applied to
	/// a class that cannot be parameterlessly instantiated due to required fields or properties.
	/// </summary>
	internal static readonly DiagnosticDescriptor SingletonRequiresParameterlessInitializationDiagnostic = Error(
		id: "BB84SG0002",
		title: "GenerateSingleton requires parameterless initialization",
		messageFormat: "The [GenerateSingleton] attribute cannot be applied to class '{0}' because it contains required member '{1}' that prevents parameterless initialization");

	/// <summary>
	/// Represents a diagnostic error indicating that the [GenerateDecorator] attribute has been applied to
	/// a class that does not implement any interface.
	/// </summary>
	internal static readonly DiagnosticDescriptor DecoratorRequiresInterfaceDiagnostic = Error(
		id: "BB84SG0003",
		title: "GenerateDecorator requires at least one interface",
		messageFormat: "The [GenerateDecorator] attribute cannot be applied to class '{0}' because it does not implement any interface");

	/// <summary>
	/// Represents a diagnostic error indicating that the [GenerateFactory] attribute has been applied
	/// with a type argument that is not an interface.
	/// </summary>
	internal static readonly DiagnosticDescriptor FactoryRequiresInterfaceTypeDiagnostic = Error(
		id: "BB84SG0004",
		title: "GenerateFactory requires an interface type",
		messageFormat: "The [GenerateFactory] attribute on class '{0}' requires an interface type, but '{1}' is not an interface");

	/// <summary>
	/// Represents a diagnostic error indicating that duplicate factory keys were detected
	/// among implementations of the target interface.
	/// </summary>
	internal static readonly DiagnosticDescriptor FactoryDuplicateKeyDiagnostic = Error(
		id: "BB84SG0005",
		title: "Duplicate factory key detected",
		messageFormat: "Duplicate factory key '{0}' detected among implementations of '{1}'");

	/// <summary>
	/// Represents a diagnostic warning indicating that the [GenerateDisposable] attribute was applied
	/// with <c>async: true</c> but the target framework does not support <c>IAsyncDisposable</c>.
	/// </summary>
	internal static readonly DiagnosticDescriptor AsyncDisposableNotSupportedDiagnostic = Warning(
		id: "BB84SG0006",
		title: "IAsyncDisposable is not available in the target framework",
		messageFormat: "The [GenerateDisposable] attribute on class '{0}' requested async disposal, but 'IAsyncDisposable' is not available in the target framework. Async disposal code will not be generated.");

	/// <summary>
	/// Represents a diagnostic warning indicating that a target property has no matching source property.
	/// </summary>
	internal static readonly DiagnosticDescriptor AutoMapperUnmappedPropertyDiagnostic = Warning(
		id: "BB84SG0007",
		title: "Unmapped target property in AutoMapper",
		messageFormat: "Target property '{0}' on type '{1}' has no matching source property and will not be mapped");

	/// <summary>
	/// Represents a diagnostic error indicating that a property type mismatch was detected between source and target.
	/// </summary>
	internal static readonly DiagnosticDescriptor AutoMapperTypeMismatchDiagnostic = Error(
		id: "BB84SG0008",
		title: "Type mismatch in AutoMapper property mapping",
		messageFormat: "Property '{0}' on target type '{1}' cannot be assigned from source property '{2}' due to a type mismatch");

	/// <summary>
	/// Represents a diagnostic error indicating that the [GenerateAutoMapper] attribute was applied to a method
	/// whose containing type is not declared as partial.
	/// </summary>
	internal static readonly DiagnosticDescriptor AutoMapperRequiresPartialClassDiagnostic = Error(
		id: "BB84SG0009",
		title: "GenerateAutoMapper requires a partial class",
		messageFormat: "The [GenerateAutoMapper] attribute on method '{0}' requires the containing class '{1}' to be declared as partial");

	/// <summary>
	/// Represents a diagnostic error indicating that the [GenerateAutoMapper] attribute was applied to a method
	/// that is not declared as partial.
	/// </summary>
	internal static readonly DiagnosticDescriptor AutoMapperRequiresPartialMethodDiagnostic = Error(
		id: "BB84SG0010",
		title: "GenerateAutoMapper requires a partial method",
		messageFormat: "The [GenerateAutoMapper] attribute can only be applied to a partial method, but method '{0}' is not declared as partial");

	/// <summary>
	/// Represents a diagnostic error indicating that a property decorated with [GenerateIniFileSection]
	/// has a nullable type, which is not supported.
	/// </summary>
	internal static readonly DiagnosticDescriptor IniFileSectionNullablePropertyDiagnostic = Error(
		id: "BB84SG0011",
		title: "IniFile section property must not be nullable",
		messageFormat: "The property '{0}' on class '{1}' decorated with [GenerateIniFileSection] must not be nullable");

	/// <summary>
	/// Represents a diagnostic error indicating that a property decorated with [GenerateIniFileSection]
	/// is not initialized.
	/// </summary>
	internal static readonly DiagnosticDescriptor IniFileSectionUninitializedPropertyDiagnostic = Error(
		id: "BB84SG0012",
		title: "IniFile section property must be initialized",
		messageFormat: "The property '{0}' on class '{1}' decorated with [GenerateIniFileSection] must be initialized");

	/// <summary>
	/// Represents a diagnostic error indicating that a property decorated with [GenerateIniFileSection]
	/// does not have a public getter.
	/// </summary>
	internal static readonly DiagnosticDescriptor IniFileSectionNoPublicGetterDiagnostic = Error(
		id: "BB84SG0013",
		title: "IniFile section property must have a public getter",
		messageFormat: "The property '{0}' on class '{1}' decorated with [GenerateIniFileSection] must have a public getter");

	/// <summary>
	/// Represents a diagnostic error indicating that the [GenerateNotifications] attribute has been applied to
	/// a positional record, which has no body-declared fields to convert into notification properties.
	/// </summary>
	internal static readonly DiagnosticDescriptor NotificationsPositionalRecordNotSupportedDiagnostic = Error(
		id: "BB84SG0014",
		title: "GenerateNotifications cannot be applied to positional records",
		messageFormat: "The [GenerateNotifications] attribute cannot be applied to positional record '{0}' because it has no body-declared fields to convert into notification properties");

	/// <summary>
	/// Represents a diagnostic error indicating that a partial property in a [GenerateNotifications] type
	/// does not declare both a <c>get</c> and a <c>set</c> accessor.
	/// </summary>
	internal static readonly DiagnosticDescriptor NotificationsPartialPropertyRequiresSetterDiagnostic = Error(
		id: "BB84SG0015",
		title: "GenerateNotifications partial property requires get and set accessors",
		messageFormat: "The partial property '{0}' must declare both a 'get' and a 'set' accessor to raise change notifications");

	/// <summary>
	/// Represents a diagnostic error indicating that the generated backing field for a partial property
	/// in a [GenerateNotifications] type collides with an existing member.
	/// </summary>
	internal static readonly DiagnosticDescriptor NotificationsBackingFieldConflictDiagnostic = Error(
		id: "BB84SG0016",
		title: "GenerateNotifications backing field name conflict",
		messageFormat: "The backing field '{1}' for partial property '{0}' collides with an existing member");

	/// <summary>
	/// Represents a diagnostic error indicating that a static partial property has been declared in a
	/// [GenerateNotifications] type, which is not supported.
	/// </summary>
	internal static readonly DiagnosticDescriptor NotificationsStaticPartialPropertyDiagnostic = Error(
		id: "BB84SG0017",
		title: "GenerateNotifications does not support static partial properties",
		messageFormat: "The static partial property '{0}' is not supported by the [GenerateNotifications] attribute");

	/// <summary>
	/// Represents a diagnostic error indicating that the [ActionCommand] attribute has been applied to a method
	/// whose containing type is not a partial class or record class.
	/// </summary>
	internal static readonly DiagnosticDescriptor ActionCommandContainingTypeNotPartialDiagnostic = Error(
		id: "BB84SG0018",
		title: "Action command requires a partial class or record class",
		messageFormat: "The method '{0}' has an [ActionCommand] attribute, but its containing type '{1}' is not a partial class or record class");

	/// <summary>
	/// Represents a diagnostic error indicating that a method with the [ActionCommand] attribute has a
	/// signature that cannot be mapped to a command.
	/// </summary>
	internal static readonly DiagnosticDescriptor ActionCommandUnsupportedSignatureDiagnostic = Error(
		id: "BB84SG0019",
		title: "Action command method has an unsupported signature",
		messageFormat: "The method '{0}' has an unsupported signature for [ActionCommand]; expected 'void M()', 'void M(T)', 'Task M([CancellationToken])' or 'Task M(T[, CancellationToken])'");

	/// <summary>
	/// Represents a diagnostic error indicating that the CanExecute member of an [ActionCommand] attribute
	/// was not found or is not compatible with the command.
	/// </summary>
	internal static readonly DiagnosticDescriptor ActionCommandInvalidCanExecuteDiagnostic = Error(
		id: "BB84SG0020",
		title: "Action command CanExecute member is invalid",
		messageFormat: "The CanExecute member '{1}' of command method '{0}' was not found or is not a bool property, field or compatible method");

	/// <summary>
	/// Represents a diagnostic error indicating that the ExceptionHandler of an [ActionCommand] attribute
	/// was not found or does not have a compatible signature.
	/// </summary>
	internal static readonly DiagnosticDescriptor ActionCommandInvalidExceptionHandlerDiagnostic = Error(
		id: "BB84SG0021",
		title: "Action command exception handler is invalid",
		messageFormat: "The ExceptionHandler '{1}' of command method '{0}' was not found or does not have the signature 'void M(Exception)'");

	/// <summary>
	/// Represents a diagnostic warning indicating that an option that only applies to asynchronous commands
	/// has been set on a synchronous [ActionCommand] method.
	/// </summary>
	internal static readonly DiagnosticDescriptor ActionCommandAsyncOptionOnSyncCommandDiagnostic = Warning(
		id: "BB84SG0022",
		title: "Action command option only applies to asynchronous commands",
		messageFormat: "The option '{1}' of command method '{0}' only applies to asynchronous commands and is ignored");

	/// <summary>
	/// Represents a diagnostic error indicating that the command property or backing field generated for an
	/// [ActionCommand] method collides with an existing member.
	/// </summary>
	internal static readonly DiagnosticDescriptor ActionCommandNameConflictDiagnostic = Error(
		id: "BB84SG0023",
		title: "Action command name conflict",
		messageFormat: "The command '{1}' generated for method '{0}' collides with an existing member");

	/// <summary>
	/// Represents a diagnostic warning indicating that a [NotifyCanExecuteChanged] attribute references a
	/// command that is neither an existing member nor a generated command.
	/// </summary>
	internal static readonly DiagnosticDescriptor NotifyCanExecuteChangedUnknownCommandDiagnostic = Warning(
		id: "BB84SG0024",
		title: "NotifyCanExecuteChanged references an unknown command",
		messageFormat: "The member '{0}' references command '{1}' in [NotifyCanExecuteChanged], but no such member or generated command exists");

	/// <summary>
	/// Represents a diagnostic error indicating that a base type of a [GenerateNotifications] type implements a
	/// notification interface but does not expose an accessible raise method the generated setters can call.
	/// </summary>
	internal static readonly DiagnosticDescriptor NotificationsBaseRaiseMethodMissingDiagnostic = Error(
		id: "BB84SG0025",
		title: "GenerateNotifications base type has no accessible raise method",
		messageFormat: "The base type '{1}' of '{0}' implements '{2}' but has no accessible '{3}(string)' method");

	/// <summary>
	/// Represents a diagnostic error indicating that the [GenerateEnvironmentVariables] attribute has been
	/// applied to a type that is not partial.
	/// </summary>
	internal static readonly DiagnosticDescriptor EnvironmentVariablesTypeNotPartialDiagnostic = Error(
		id: "BB84SG0026",
		title: "GenerateEnvironmentVariables requires a partial class or record class",
		messageFormat: "The type '{0}' has a [GenerateEnvironmentVariables] attribute, but it is not partial");

	/// <summary>
	/// Represents a diagnostic error indicating that the prefix or a resolved environment variable name of a
	/// [GenerateEnvironmentVariables] type is empty or contains a character that is not allowed.
	/// </summary>
	internal static readonly DiagnosticDescriptor EnvironmentVariablesInvalidNameDiagnostic = Error(
		id: "BB84SG0027",
		title: "Invalid environment variable name",
		messageFormat: "The environment variable name '{0}' of '{1}' is invalid; names and prefixes must not be empty and must not contain '=' or '\\0'");

	/// <summary>
	/// Represents a diagnostic error indicating that a property of a [GenerateEnvironmentVariables] type has a
	/// type that cannot be converted from an environment variable value.
	/// </summary>
	internal static readonly DiagnosticDescriptor EnvironmentVariablesUnsupportedTypeDiagnostic = Error(
		id: "BB84SG0028",
		title: "Unsupported environment variable property type",
		messageFormat: "The property '{0}' has the type '{1}', which cannot be read from an environment variable");

	/// <summary>
	/// Represents a diagnostic error indicating that a property of a [GenerateEnvironmentVariables] type cannot
	/// be assigned in an object initializer because it has no accessible init or set accessor.
	/// </summary>
	internal static readonly DiagnosticDescriptor EnvironmentVariablesPropertyNotAssignableDiagnostic = Error(
		id: "BB84SG0029",
		title: "Environment variable property is not assignable",
		messageFormat: "The property '{0}' has no init or set accessor that '{1}' can access; add one, make the property partial or exclude it");

	/// <summary>
	/// Represents a diagnostic error indicating that a non-abstract [GenerateEnvironmentVariables] type has no
	/// parameterless constructor the generated object initializer can call.
	/// </summary>
	internal static readonly DiagnosticDescriptor EnvironmentVariablesNoParameterlessConstructorDiagnostic = Error(
		id: "BB84SG0030",
		title: "GenerateEnvironmentVariables requires a parameterless constructor",
		messageFormat: "The type '{0}' has no parameterless constructor; positional records and types with only parameterized constructors are not supported");

	/// <summary>
	/// Represents a diagnostic error indicating that two properties of a [GenerateEnvironmentVariables] type map
	/// to the same environment variable name.
	/// </summary>
	internal static readonly DiagnosticDescriptor EnvironmentVariablesDuplicateNameDiagnostic = Error(
		id: "BB84SG0031",
		title: "Duplicate environment variable name",
		messageFormat: "The properties '{0}' and '{1}' map to the same environment variable name '{2}'");

	/// <summary>
	/// Represents a diagnostic error indicating that a partial property of a [GenerateEnvironmentVariables] type
	/// declares a setter although the attribute does not allow writing environment variables.
	/// </summary>
	internal static readonly DiagnosticDescriptor EnvironmentVariablesSetterNotWritableDiagnostic = Error(
		id: "BB84SG0032",
		title: "Partial environment variable property setter requires Writable",
		messageFormat: "The partial property '{0}' declares a setter, but the [GenerateEnvironmentVariables] attribute of '{1}' does not set 'Writable = true'");

	/// <summary>
	/// Represents a diagnostic error indicating that a required member of a [GenerateEnvironmentVariables] type is
	/// not read from an environment variable, so the generated object initializer cannot set it.
	/// </summary>
	internal static readonly DiagnosticDescriptor EnvironmentVariablesRequiredMemberNotReadDiagnostic = Error(
		id: "BB84SG0033",
		title: "Required member is not read from an environment variable",
		messageFormat: "The required member '{0}' of '{1}' is excluded, inherited without 'IncludeInherited = true' or not a public property");

	/// <summary>
	/// Represents a diagnostic error indicating that an init-only or required property of a
	/// [GenerateEnvironmentVariables] type has an initializer that is not a constant.
	/// </summary>
	internal static readonly DiagnosticDescriptor EnvironmentVariablesNonConstantInitializerDiagnostic = Error(
		id: "BB84SG0034",
		title: "Init-only environment variable property requires a constant initializer",
		messageFormat: "The property '{0}' is init-only or required, so its initializer must be a constant to serve as the fallback value; use a constant or a set accessor");

	/// <summary>
	/// Represents a diagnostic error indicating that the [GenerateCommandArgument] attribute has been
	/// applied to a type that is not partial.
	/// </summary>
	internal static readonly DiagnosticDescriptor CommandArgumentTypeNotPartialDiagnostic = Error(
		id: "BB84SG0035",
		title: "GenerateCommandArgument requires a partial class or record class",
		messageFormat: "The type '{0}' has a [GenerateCommandArgument] attribute, but it is not partial");

	/// <summary>
	/// Represents a diagnostic error indicating that a [GenerateCommandArgument] type declares a constructor,
	/// including the primary constructor of a positional record, that is not private.
	/// </summary>
	internal static readonly DiagnosticDescriptor CommandArgumentNonPrivateConstructorDiagnostic = Error(
		id: "BB84SG0036",
		title: "GenerateCommandArgument type declares a non-private constructor",
		messageFormat: "The type '{0}' declares a constructor that is not private; instances must be created by the generated Parse method");

	/// <summary>
	/// Represents a diagnostic error indicating that a property of a [GenerateCommandArgument] type has a
	/// type that cannot be converted from a command line argument.
	/// </summary>
	internal static readonly DiagnosticDescriptor CommandArgumentUnsupportedTypeDiagnostic = Error(
		id: "BB84SG0037",
		title: "Unsupported command line option property type",
		messageFormat: "The property '{0}' has the type '{1}', which cannot be read from a command line argument");

	/// <summary>
	/// Represents a diagnostic error indicating that two properties of a [GenerateCommandArgument] type map
	/// to the same option name.
	/// </summary>
	internal static readonly DiagnosticDescriptor CommandArgumentDuplicateOptionNameDiagnostic = Error(
		id: "BB84SG0038",
		title: "Duplicate command line option name",
		messageFormat: "The properties '{0}' and '{1}' map to the same option name '{2}'");

	/// <summary>
	/// Represents a diagnostic error indicating that a property of a [GenerateCommandArgument] type has an
	/// initializer that is not a constant.
	/// </summary>
	internal static readonly DiagnosticDescriptor CommandArgumentNonConstantInitializerDiagnostic = Error(
		id: "BB84SG0039",
		title: "Command line option property requires a constant initializer",
		messageFormat: "The property '{0}' has an initializer that is not a constant; only constants can serve as the default value of an option");

	/// <summary>
	/// Represents a diagnostic info indicating that a property is converted with the reflection-based
	/// <c>Enum</c> APIs, but its enum could use [GenerateEnumeratorExtensions] for reflection-free parsing.
	/// </summary>
	internal static readonly DiagnosticDescriptor EnumCouldUseEnumeratorExtensionsDiagnostic = Info(
		id: "BB84SG0040",
		title: "Enum could use GenerateEnumeratorExtensions",
		messageFormat: "Enum '{0}' used by property '{1}' could use [GenerateEnumeratorExtensions] for reflection-free parsing");

	/// <summary>
	/// Represents a diagnostic error indicating that parameterless ToString method is already present.
	/// If the Generator creates another one it will break the build.
	/// </summary>
	internal static readonly DiagnosticDescriptor ExistingToStringDiagnostic = Error(
		id: "BB84SG0041",
		title: "ToString() is already defined",
		messageFormat: "Type '{0}' is marked with [GenerateToString] but already declares a parameterless ToString() method");

	/// <summary>
	/// Represents a diagnostic warning indicating that both OptIn and excludeParameters are set.
	/// In that case the OptIn wins.
	/// </summary>
	internal static readonly DiagnosticDescriptor BothOptInAndExcludeDiagnostic = Warning(
		id: "BB84SG0042",
		title: "When OptIn is true excludeProperties is ignored",
		messageFormat: "Type '{0}' using [GenerateToString] with OptIn = true, so excludeProperties will be ignored");

	/// <summary>
	/// Represents a diagnostic error indicating that a generator attribute has been applied to a generic type,
	/// or to a member of one. The generated partial declarations do not repeat the type parameters.
	/// </summary>
	internal static readonly DiagnosticDescriptor GenericTypeNotSupportedDiagnostic = Error(
		id: "BB84SG0043",
		title: "Generic types are not supported",
		messageFormat: "The [{0}] attribute cannot be used on or in generic type '{1}'");

	/// <summary>
	/// Represents a diagnostic error indicating that an enumeration marked with <c>[GenerateEnumeratorExtensions]</c>,
	/// or one of its containing types, is private or protected. The extensions class is declared at namespace level
	/// and cannot expose such an enumeration.
	/// </summary>
	internal static readonly DiagnosticDescriptor EnumeratorExtensionsInaccessibleEnumDiagnostic = Error(
		id: "BB84SG0044",
		title: "Enumeration is not accessible from its namespace",
		messageFormat: "Enumeration '{0}' is marked with [GenerateEnumeratorExtensions] but it, or a containing type, is private or protected");

	/// <summary>
	/// Creates an enabled-by-default error descriptor in the <see cref="Category"/> category.
	/// </summary>
	/// <param name="id">The diagnostic identifier.</param>
	/// <param name="title">The diagnostic title.</param>
	/// <param name="messageFormat">The diagnostic message format.</param>
	/// <returns>The created <see cref="DiagnosticDescriptor"/>.</returns>
	private static DiagnosticDescriptor Error(string id, string title, string messageFormat)
		=> new(id, title, messageFormat, Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

	/// <summary>
	/// Creates an enabled-by-default warning descriptor in the <see cref="Category"/> category.
	/// </summary>
	/// <param name="id">The diagnostic identifier.</param>
	/// <param name="title">The diagnostic title.</param>
	/// <param name="messageFormat">The diagnostic message format.</param>
	/// <returns>The created <see cref="DiagnosticDescriptor"/>.</returns>
	private static DiagnosticDescriptor Warning(string id, string title, string messageFormat)
		=> new(id, title, messageFormat, Category, DiagnosticSeverity.Warning, isEnabledByDefault: true);

	/// <summary>
	/// Creates an enabled-by-default info descriptor in the <see cref="Category"/> category.
	/// </summary>
	/// <param name="id">The diagnostic identifier.</param>
	/// <param name="title">The diagnostic title.</param>
	/// <param name="messageFormat">The diagnostic message format.</param>
	/// <returns>The created <see cref="DiagnosticDescriptor"/>.</returns>
	private static DiagnosticDescriptor Info(string id, string title, string messageFormat)
		=> new(id, title, messageFormat, Category, DiagnosticSeverity.Info, isEnabledByDefault: true);
}
