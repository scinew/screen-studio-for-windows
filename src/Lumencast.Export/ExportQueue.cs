using System.Collections.Concurrent;
using Lumencast.Project.Model;

namespace Lumencast.Export;

public sealed record ExportJob(
    string Id,
    ProjectModel Project,
    EncoderSettings Encoder,
    string SourceProjectDirectory);

public enum ExportStatus { Pending, Running, Completed, Failed, Cancelled }

public sealed record ExportProgress(
    string JobId,
    ExportStatus Status,
    double Fraction,
    TimeSpan Elapsed,
    TimeSpan? Eta,
    string? Message);

/// <summary>
/// Serial export queue. Only one job runs at a time so the encoder owns the GPU exclusively;
/// concurrent encodes thrash the encoder MFT and hurt total throughput.
/// </summary>
public sealed class ExportQueue : IAsyncDisposable
{
    private readonly Func<ExportJob, IExportPipeline> _pipelineFactory;
    private readonly ConcurrentQueue<ExportJob> _pending = new();
    private readonly ConcurrentDictionary<string, CancellationTokenSource> _running = new();
    private readonly SemaphoreSlim _signal = new(0);
    private readonly Task _worker;
    private readonly CancellationTokenSource _workerCts = new();

    public ExportQueue(Func<ExportJob, IExportPipeline> pipelineFactory)
    {
        _pipelineFactory = pipelineFactory;
        _worker = Task.Run(WorkerLoopAsync);
    }

    public event Action<ExportProgress>? Progress;

    public void Enqueue(ExportJob job)
    {
        _pending.Enqueue(job);
        _signal.Release();
    }

    public bool Cancel(string jobId)
    {
        if (_running.TryGetValue(jobId, out var cts))
        {
            cts.Cancel();
            return true;
        }
        return false;
    }

    private async Task WorkerLoopAsync()
    {
        while (!_workerCts.IsCancellationRequested)
        {
            await _signal.WaitAsync(_workerCts.Token).ConfigureAwait(false);
            if (!_pending.TryDequeue(out var job)) continue;

            var jobCts = CancellationTokenSource.CreateLinkedTokenSource(_workerCts.Token);
            _running[job.Id] = jobCts;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                Progress?.Invoke(new ExportProgress(job.Id, ExportStatus.Running, 0, sw.Elapsed, null, null));
                var pipeline = _pipelineFactory(job);
                await pipeline.RunAsync(
                    new Progress<double>(fraction =>
                    {
                        var eta = fraction > 0
                            ? TimeSpan.FromSeconds(sw.Elapsed.TotalSeconds * (1 - fraction) / fraction)
                            : (TimeSpan?)null;
                        Progress?.Invoke(new ExportProgress(job.Id, ExportStatus.Running, fraction, sw.Elapsed, eta, null));
                    }),
                    jobCts.Token).ConfigureAwait(false);
                Progress?.Invoke(new ExportProgress(job.Id, ExportStatus.Completed, 1, sw.Elapsed, TimeSpan.Zero, null));
            }
            catch (OperationCanceledException)
            {
                Progress?.Invoke(new ExportProgress(job.Id, ExportStatus.Cancelled, 0, sw.Elapsed, null, "Cancelled"));
            }
            catch (Exception ex)
            {
                Progress?.Invoke(new ExportProgress(job.Id, ExportStatus.Failed, 0, sw.Elapsed, null, ex.Message));
            }
            finally
            {
                _running.TryRemove(job.Id, out _);
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        _workerCts.Cancel();
        try { await _worker.ConfigureAwait(false); } catch { }
    }
}

public interface IExportPipeline
{
    Task RunAsync(IProgress<double> progress, CancellationToken ct);
}
