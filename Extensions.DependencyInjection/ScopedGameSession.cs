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
internal sealed class ScopedGameSession : IMatchSession
{
    private bool _isDisposed;

    private readonly AsyncServiceScope _scope;
    private readonly IMatchSession _session;

    /// <inheritdoc/>
    public MatchId MatchId => _session.MatchId;

    /// <inheritdoc/>
    public GameTypeId GameTypeId => _session.GameTypeId;

    /// <inheritdoc/>
    public IReadOnlyMatchState State => _session.State;

    /// <inheritdoc/>
    public MatchVersion Version => _session.Version;

    /// <summary>
    /// Creates a <see cref="ScopedGameSession"/>.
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
    public ScopedGameSession(AsyncServiceScope scope, IMatchSession session)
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
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        ArgumentNullException.ThrowIfNull(command);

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

        _session.Dispose();
        _scope.Dispose();

        _isDisposed = true;
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        if (_isDisposed)
        {
            return;
        }

        await _session.DisposeAsync();
        await _scope.DisposeAsync();

        _isDisposed = true;
    }
}
