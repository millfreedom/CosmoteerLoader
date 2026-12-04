using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;
using Halfling.Geometry;

namespace Halfling.Graphics.Mac;

internal sealed class MetalAsyncPresenter : IDisposable
{
    internal sealed class Snapshot
    {
        internal nint Texture;
        internal IntVector2 Size;
        internal bool Busy;
    }

    private readonly nint _layer;
    private readonly nint _device;
    private readonly nint _queue;
    private readonly Thread _worker;
    private readonly object _gate = new();
    private readonly Snapshot[] _snapshots = [new(), new(), new()];
    private readonly Queue<(Snapshot Snapshot, nint Producer)> _jobs = new(3);
    private Snapshot _lastFrame;
    private ExceptionDispatchInfo _failure;
    private int _outstanding;
    private bool _shutdown;

    internal MetalAsyncPresenter(nint layer, nint device)
    {
        _layer = layer;
        _device = device;
        _queue = MetalNative.Require(MetalNative.MakeQueue(device), "create a presentation command queue");
        try
        {
            _worker = new Thread(Work) { Name = "Metal presentation", IsBackground = true };
            _worker.Start();
        }
        catch
        {
            MetalNative.Release(_queue);
            throw;
        }
    }

    internal Snapshot Reserve(IntVector2 size)
    {
        Snapshot snapshot = null;
        lock (_gate)
        {
            while (snapshot == null)
            {
                _failure?.Throw();
                foreach (Snapshot candidate in _snapshots)
                {
                    if (candidate.Busy || candidate == _lastFrame)
                        continue;
                    snapshot = candidate;
                    snapshot.Busy = true;
                    _outstanding++;
                    break;
                }
                if (snapshot == null)
                    Monitor.Wait(_gate);
            }
        }
        try
        {
            if (snapshot.Texture == 0 || snapshot.Size != size)
            {
                nint replacement = MetalTextureNative.CreateTexture2D(_device, MetalTextureNative.Bgra8, size,
                    1, MetalTextureNative.RenderTargetUsage, cpuAccessible: false);
                MetalNative.Release(snapshot.Texture);
                snapshot.Texture = replacement;
                snapshot.Size = size;
            }
            return snapshot;
        }
        catch
        {
            Complete(snapshot, false);
            throw;
        }
    }

    internal void Publish(Snapshot snapshot, nint producer)
    {
        lock (_gate)
        {
            _jobs.Enqueue((snapshot, producer));
            Monitor.PulseAll(_gate);
        }
    }

    internal void Complete(Snapshot snapshot, bool presented)
    {
        lock (_gate)
        {
            if (presented)
                _lastFrame = snapshot;
            snapshot.Busy = false;
            _outstanding--;
            Monitor.PulseAll(_gate);
        }
    }

    internal Snapshot GetLastFrame()
    {
        lock (_gate)
            return _lastFrame;
    }

    internal void Drain()
    {
        lock (_gate)
        {
            while (_outstanding != 0)
                Monitor.Wait(_gate);
            _failure?.Throw();
        }
    }

    private void Work()
    {
        while (true)
        {
            (Snapshot Snapshot, nint Producer) job;
            lock (_gate)
            {
                while (!_jobs.TryDequeue(out job))
                {
                    if (_shutdown)
                        return;
                    Monitor.Wait(_gate);
                }
            }

            bool presented = false;
            try
            {
                using var pool = MetalNative.AutoreleasePool();
                bool shouldPresent;
                lock (_gate)
                    shouldPresent = !_shutdown && _failure == null;
                nint drawable = shouldPresent ? MetalNative.NextDrawable(_layer) : 0;
                MetalNative.CheckCommand(job.Producer, wait: true);
                nint display = drawable == 0 ? 0 : MetalNative.DrawableTexture(drawable);
                if (display == 0 || !MetalNative.TextureMatchesSize(display, job.Snapshot.Size))
                    continue;

                nint command = MetalNative.Require(MetalNative.MakeCommandBuffer(_queue, false), "create a presentation command");
                nint blit = MetalNative.Require(MetalNative.MakeBlitEncoder(command), "create a presentation blit");
                var bounds = new IntRect(IntVector2.Zero, job.Snapshot.Size);
                MetalTextureNative.CopyRegion(blit, job.Snapshot.Texture, 0, bounds, display, IntVector2.Zero);
                MetalNative.EndEncoder(blit);
                MetalNative.Present(command, drawable);
                MetalNative.Commit(command);
                MetalNative.CheckCommand(command, wait: true);
                presented = true;
            }
            catch (Exception error)
            {
                lock (_gate)
                    _failure ??= ExceptionDispatchInfo.Capture(error);
            }
            finally
            {
                MetalNative.Release(job.Producer);
                Complete(job.Snapshot, presented);
            }
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _shutdown = true;
            Monitor.PulseAll(_gate);
        }
        _worker.Join();
        foreach (Snapshot snapshot in _snapshots)
            MetalNative.Release(snapshot.Texture);
        MetalNative.Release(_queue);
    }
}
