// Copyright: 2026 Robert Peter Meyer
// License: MIT
//
// This source code is licensed under the MIT license found in the
// LICENSE file in the root directory of this source tree.
using System.Threading;
using System.Threading.Tasks;

using BB84.SourceGenerators.Attributes;

namespace Smoke;

/// <summary>
/// Uses a generated singleton.
/// </summary>
[GenerateSingleton]
public partial class Service { }

/// <summary>
/// Uses generated notification properties and an async command (C# 12 runtime templates).
/// </summary>
[GenerateNotifications]
public partial class ViewModel
{
	private string _name = string.Empty;

	[ActionCommand]
	private Task LoadAsync(CancellationToken cancellationToken)
		=> Task.Delay(1, cancellationToken);
}

/// <summary>
/// Fails to compile when the generators did not run.
/// </summary>
public static class Program
{
	/// <summary>
	/// Touches the generated members.
	/// </summary>
	/// <returns>The process exit code.</returns>
	public static async Task<int> Main()
	{
		ViewModel viewModel = new() { Name = "smoke" };
		await viewModel.LoadCommand.ExecuteAsync().ConfigureAwait(false);
		return Service.Instance is null || viewModel.Name != "smoke" ? 1 : 0;
	}
}
