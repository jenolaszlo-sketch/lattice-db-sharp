using System.Runtime.InteropServices;
using LatticeDbSharp.Interop;

namespace LatticeDbSharp;

/// <summary>Application progress, scoped by consumer and source. Revision starts at one.</summary>
public sealed record LatticeChangeCheckpoint(string ConsumerId, ulong Revision, LatticeChangeToken Token);

/// <summary>Caller-owned durable compare-and-swap store. Implementations must serialize each key.</summary>
public interface ILatticeChangeCheckpointStore
{
    /// <summary>Linearizable read. Null means never registered. Deletion or corruption must fail closed.</summary>
    ValueTask<LatticeChangeCheckpoint?> LoadAsync(string consumerId, CancellationToken cancellationToken);

    /// <summary>Atomically persist next only if expected still matches in full (null for create).
    /// False means conflict. Throw on failure or uncertain outcome. True requires durable acknowledgement.</summary>
    ValueTask<bool> TrySaveAsync(LatticeChangeCheckpoint? expected, LatticeChangeCheckpoint next,
        CancellationToken cancellationToken);
}

/// <summary>Handler may throw this exception only for a replay-safe transient fault.</summary>
public sealed class LatticeChangeRetryException : Exception
{
    /// <summary>Mark a failed attempt for bounded replay, preserving the cause.</summary>
    public LatticeChangeRetryException(string message, Exception? inner = null)
        : base(message, inner) { }
}

/// <summary>Start token applies only when the key is absent. Existing history must agree.</summary>
public sealed record LatticeChangeSubscriptionOptions(string ConsumerId, ILatticeChangeCheckpointStore Store,
    LatticeChangeToken Start)
{
    /// <summary>Shared reader semantics. Through is prohibited on subscriptions.</summary>
    public LatticeChangeReaderOptions Reader { get; init; } = new();

    /// <summary>Additional attempts per replay-safe operation, 0..10.</summary>
    public int MaxRetries { get; init; } = 3;
}

/// <summary>Observable lifecycle. Stopping waits for retirement.</summary>
public enum LatticeChangeSubscriptionState
{
    Created, Starting, Running, Waiting, Processing, Checkpointing, Retrying, Stopping, Stopped, Faulted, Disposed
}

/// <summary>Concurrent observers and stop callers are safe. Never await your own stop from a handler.</summary>
public sealed class LatticeChangeSubscription : IAsyncDisposable
{
    private readonly LatticeDatabase _database;
    private readonly Func<LatticeChangeBatch, CancellationToken, ValueTask> _handler;
    private readonly LatticeChangeSubscriptionOptions _options;
    private readonly Task _completion;
    private readonly CancellationTokenSource _stopCts = new();
    private volatile LatticeChangeSubscriptionState _state = LatticeChangeSubscriptionState.Created;
    private LatticeChangeCheckpoint? _checkpoint;

    internal LatticeChangeSubscription(LatticeDatabase database,
        Func<LatticeChangeBatch, CancellationToken, ValueTask> handler,
        LatticeChangeSubscriptionOptions options)
    {
        _database = database;
        _handler = handler;
        _options = options;
        _completion = RunAsync();
    }

    /// <summary>Latest state, intermediate states may be missed.</summary>
    public LatticeChangeSubscriptionState State => _state;

    /// <summary>Last known durable store value, null until learned.</summary>
    public LatticeChangeCheckpoint? Checkpoint => _checkpoint;

    /// <summary>Stable task. Completes on clean retirement, faults with original cause on failure.</summary>
    public Task Completion => _completion;

    private async Task RunAsync()
    {
        _state = LatticeChangeSubscriptionState.Starting;
        var token = _options.Start;
        var reader = _database.ChangeFeed.CreateReader(token, _options.Reader);
        _state = LatticeChangeSubscriptionState.Running;

        try
        {
            while (!_stopCts.Token.IsCancellationRequested)
            {
                _state = LatticeChangeSubscriptionState.Waiting;
                var read = await reader.ReadNextAsync(_stopCts.Token);

                if (read.Kind == LatticeChangeReadKind.End)
                {
                    _state = LatticeChangeSubscriptionState.Stopping;
                    break;
                }

                if (read.Kind == LatticeChangeReadKind.Empty) continue;

                _state = LatticeChangeSubscriptionState.Processing;
                var batch = read.Batch!;
                int attempt = 0;
                while (true)
                {
                    try
                    {
                        await _handler(batch, _stopCts.Token);
                        break;
                    }
                    catch (LatticeChangeRetryException) when (attempt < _options.MaxRetries)
                    {
                        attempt++;
                        continue;
                    }
                }

                _state = LatticeChangeSubscriptionState.Checkpointing;
                var nextCheckpoint = new LatticeChangeCheckpoint(
                    _options.ConsumerId,
                    _checkpoint?.Revision + 1 ?? 1,
                    batch.ResumeToken);
                var saved = await _options.Store.TrySaveAsync(_checkpoint, nextCheckpoint, _stopCts.Token);
                if (!saved)
                {
                    throw new InvalidOperationException("Checkpoint conflict - concurrent modification detected.");
                }
                _checkpoint = nextCheckpoint;
            }
        }
        catch (OperationCanceledException)
        {
            _state = LatticeChangeSubscriptionState.Stopped;
        }
        catch (Exception)
        {
            _state = LatticeChangeSubscriptionState.Faulted;
            throw;
        }
        finally
        {
            _state = LatticeChangeSubscriptionState.Disposed;
            reader.Dispose();
        }
    }

    /// <summary>Request graceful drain. Token cancels this caller's wait only. Propagates Completion faults.</summary>
    public Task StopAsync(CancellationToken cancellationToken = default)
    {
        _stopCts.Cancel();
        return _completion.WaitAsync(cancellationToken);
    }

    /// <summary>Request cooperative abort including handler, then await retirement and propagate faults.</summary>
    public async ValueTask DisposeAsync()
    {
        if (_state == LatticeChangeSubscriptionState.Disposed) return;
        await StopAsync();
    }
}