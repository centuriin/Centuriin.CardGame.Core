using Centuriin.CardGame.Core.Application.Models;
using Centuriin.CardGame.Core.Engine.Models;
using Centuriin.CardGame.Core.Engine.Models.Commands;
using Centuriin.CardGame.Core.Engine.Models.Engine.State;

using Microsoft.Extensions.DependencyInjection;

namespace Centuriin.CardGame.Core.Extensions.DependencyInjection;

// Todo: maybe need to create other DI collection for match 
/// <summary>
/// Owns a match session and its service scope.
/// </summary>
internal sealed class ScopedMatchSession : IOwnedMatchSession
{
    private bool _isDisposed;

    private readonly AsyncServiceScope _scope;
    private readonly IOwnedMatchSession _session;

    /// <inheritdoc/>
    public MatchId MatchId => _session.MatchId;

    /// <inheritdoc/>
    public MatchSessionId Id => _session.Id;

    /// <inheritdoc/>
    public IReadOnlyMatchState State => _session.State;

    /// <inheritdoc/>
    public MatchVersion Version => _session.Version;

    /// <inheritdoc/>
    public bool IsFailed => _session.IsFailed;

    /// <summary>
    /// Creates a <see cref="ScopedMatchSession"/>.
    /// </summary>
    /// <param name="scope">
    /// The dependency injection scope owned by the session.
    /// </param>
    /// <param name="session">
    /// The match session.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="session"/> is <see langword="null"/>.
    /// </exception>
    public ScopedMatchSession(AsyncServiceScope scope, IOwnedMatchSession session)
    {
        _scope = scope;

        ArgumentNullException.ThrowIfNull(session);
        _session = session;
    }

    /// <inheritdoc/>
    public async Task StartAsync(CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        token.ThrowIfCancellationRequested();

        await _session.StartAsync(token);
    }

    /// <inheritdoc/>
    public async Task<CommandResult> ExecuteAsync(
        ICommand command,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(command);

        ObjectDisposedException.ThrowIf(_isDisposed, this);

        token.ThrowIfCancellationRequested();

        return await _session.ExecuteAsync(command, token);
    }

    /// <inheritdoc/>
    public async Task SynchronizeAsync(CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        token.ThrowIfCancellationRequested();

        await _session.SynchronizeAsync(token);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;

        _session.Dispose();
        _scope.Dispose();
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;

        await _session.DisposeAsync();
        await _scope.DisposeAsync();
    }
}
