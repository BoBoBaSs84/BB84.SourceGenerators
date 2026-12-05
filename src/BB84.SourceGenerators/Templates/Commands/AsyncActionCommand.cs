// Copyright: 2026 Robert Peter Meyer
// License: MIT
//
// This source code is licensed under the MIT license found in the
// LICENSE file in the root directory of this source tree.
using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

namespace BB84.SourceGenerators.Commands
{
	/// <summary>
	/// Provides the shared execution pipeline for asynchronous commands: execution tracking,
	/// cancellation, exception routing and <see cref="ICommand.CanExecuteChanged"/> notification.
	/// </summary>
	[ExcludeFromCodeCoverage]
	public abstract class AsyncActionCommandBase
	{
		private readonly ActionCommand _cancelCommand;
		private readonly Action<Exception>? _onException;
		private CancellationTokenSource _cancellation = new();
		private readonly bool _allowConcurrentExecutions;
		private bool _isCancellationRequested;
		private int _executionCount;

		/// <summary>
		/// Initializes a new instance of the <see cref="AsyncActionCommandBase"/> class.
		/// </summary>
		/// <param name="onException">
		/// The optional handler that receives exceptions thrown by the command. When <see langword="null"/>, exceptions are rethrown.
		/// </param>
		/// <param name="allowConcurrentExecutions">
		/// Indicates whether the command can be executed again while a previous execution is still running.
		/// </param>
		protected AsyncActionCommandBase(Action<Exception>? onException, bool allowConcurrentExecutions)
		{
			_cancelCommand = new ActionCommand(Cancel, () => IsExecuting);
			_onException = onException;
			_allowConcurrentExecutions = allowConcurrentExecutions;
		}

		/// <summary>
		/// Occurs when changes occur that affect whether or not the command should execute.
		/// </summary>
		public event EventHandler? CanExecuteChanged;

		/// <summary>
		/// Gets a value indicating whether the command is currently executing.
		/// </summary>
		public bool IsExecuting => Volatile.Read(ref _executionCount) > 0;

		/// <summary>
		/// Gets a value indicating whether cancellation has been requested for the currently executing operation.
		/// </summary>
		public bool IsCancellationRequested { get => IsExecuting && _isCancellationRequested; private set => _isCancellationRequested = value; }

		/// <summary>
		/// Gets a command that, when executed, cancels the currently running operation.
		/// </summary>
		public IActionCommand CancelCommand => _cancelCommand;

		/// <summary>
		/// Gets a value indicating whether a new execution may be started with respect to concurrency.
		/// </summary>
		protected bool CanStartExecution => _allowConcurrentExecutions || !IsExecuting;

		/// <summary>
		/// Requests cancellation of the currently executing operation.
		/// </summary>
		public void Cancel()
		{
			if (!IsExecuting)
				return;

			IsCancellationRequested = true;
			CancellationTokenSource previous =
				Interlocked.Exchange(ref _cancellation, new CancellationTokenSource());
			previous.Cancel();
			RaiseCanExecuteChanged();
		}

		/// <summary>
		/// Raises the <see cref="CanExecuteChanged"/> event for this command and its <see cref="CancelCommand"/>.
		/// </summary>
		public void RaiseCanExecuteChanged()
		{
			CanExecuteChanged?.Invoke(this, EventArgs.Empty);
			_cancelCommand.RaiseCanExecuteChanged();
		}

		/// <summary>
		/// Runs the specified body with a token linked to <see cref="Cancel"/> and the given external token.
		/// </summary>
		/// <param name="body">The asynchronous operation to run.</param>
		/// <param name="cancellationToken">The external token to link with.</param>
		/// <returns>A task that represents the asynchronous operation.</returns>
		protected async Task ExecuteCoreAsync(
			Func<CancellationToken, Task> body,
			CancellationToken cancellationToken)
		{
			using CancellationTokenSource linked =
				CancellationTokenSource.CreateLinkedTokenSource(_cancellation.Token, cancellationToken);
			Interlocked.Increment(ref _executionCount);
			RaiseCanExecuteChanged();

			try
			{
				await body(linked.Token);
			}
			catch (OperationCanceledException) when (linked.IsCancellationRequested)
			{
			}
			catch (Exception exception) when (_onException != null)
			{
				_onException?.Invoke(exception);
			}
			finally
			{
				if (Interlocked.Decrement(ref _executionCount) == 0)
					IsCancellationRequested = false;

				RaiseCanExecuteChanged();
			}
		}
	}

	/// <summary>
	/// An asynchronous, cancellable command that delegates its execution and execution guard to the provided delegates.
	/// </summary>
	/// <param name="execute">The asynchronous operation to invoke when the command is executed.</param>
	/// <param name="canExecute">The optional guard that determines whether the command can execute.</param>
	/// <param name="onException">The optional handler that receives exceptions thrown by <paramref name="execute"/>.</param>
	/// <param name="allowConcurrentExecutions">Indicates whether concurrent executions are allowed.</param>
	[ExcludeFromCodeCoverage]
	public sealed class AsyncActionCommand(
		Func<CancellationToken, Task> execute,
		Func<bool>? canExecute = null,
		Action<Exception>? onException = null,
		bool allowConcurrentExecutions = false) : AsyncActionCommandBase(onException, allowConcurrentExecutions), IAsyncActionCommand
	{
		private readonly Func<CancellationToken, Task> _execute = execute ?? throw new ArgumentNullException(nameof(execute));

		/// <inheritdoc/>
		public bool CanExecute()
			=> CanStartExecution && (canExecute?.Invoke() ?? true);

		/// <inheritdoc/>
		public bool CanExecute(object? parameter)
			=> CanExecute();

		/// <inheritdoc/>
		public Task ExecuteAsync()
			=> ExecuteAsync(CancellationToken.None);

		/// <inheritdoc/>
		public Task ExecuteAsync(CancellationToken cancellationToken)
			=> CanExecute()
				? ExecuteCoreAsync(_execute, cancellationToken)
				: Task.CompletedTask;

		/// <inheritdoc/>
		public async void Execute(object? parameter)
			=> await ExecuteAsync();
	}

	/// <summary>
	/// An asynchronous, cancellable command with a parameter of type <typeparamref name="T"/> that delegates
	/// its execution and execution guard to the provided delegates.
	/// </summary>
	/// <typeparam name="T">The type of the command parameter.</typeparam>
	/// <param name="execute">The asynchronous operation to invoke when the command is executed.</param>
	/// <param name="canExecute">The optional guard that determines whether the command can execute.</param>
	/// <param name="onException">The optional handler that receives exceptions thrown by <paramref name="execute"/>.</param>
	/// <param name="allowConcurrentExecutions">Indicates whether concurrent executions are allowed.</param>
	[ExcludeFromCodeCoverage]
	public sealed class AsyncActionCommand<T>(
		Func<T, CancellationToken, Task> execute,
		Func<T, bool>? canExecute = null,
		Action<Exception>? onException = null,
		bool allowConcurrentExecutions = false) : AsyncActionCommandBase(onException, allowConcurrentExecutions), IAsyncActionCommand<T>
	{
		private readonly Func<T, CancellationToken, Task> _execute = execute ?? throw new ArgumentNullException(nameof(execute));

		/// <inheritdoc/>
		public bool CanExecute(T parameter)
			=> CanStartExecution && (canExecute?.Invoke(parameter) ?? true);

		/// <inheritdoc/>
		public bool CanExecute(object? parameter)
			=> CommandParameter.TryConvert(parameter, out T value) && CanExecute(value);

		/// <inheritdoc/>
		public Task ExecuteAsync(T parameter)
			=> ExecuteAsync(parameter, CancellationToken.None);

		/// <inheritdoc/>
		public Task ExecuteAsync(T parameter, CancellationToken cancellationToken)
			=> CanExecute(parameter)
				? ExecuteCoreAsync(token => _execute(parameter, token), cancellationToken)
				: Task.CompletedTask;

		/// <inheritdoc/>
		public async void Execute(object? parameter)
		{
			if (CommandParameter.TryConvert(parameter, out T value))
				await ExecuteAsync(value);
		}
	}
}
