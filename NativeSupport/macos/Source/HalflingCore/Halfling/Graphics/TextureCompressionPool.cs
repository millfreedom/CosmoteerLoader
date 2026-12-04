using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;
using TeximpNet.Compression;

namespace Halfling.Graphics;

internal sealed class TextureCompressionPool : IDisposable
{
	private readonly Thread[] _workers;
	private readonly Queue<Batch> _pending = new();
	private int _startedWorkers;
	private ExceptionDispatchInfo? _startupError;
	private bool _stopping;

	public int WorkerCount => _workers.Length;

	internal static Compressor CreateCompressor()
	{
		var compressor = new Compressor();
		try
		{
			compressor.Input.GenerateMipmaps = false;
			compressor.Output.OutputHeader = false;
			compressor.Compression.Quality = CompressionQuality.Production;
			return compressor;
		}
		catch
		{
			compressor.Dispose();
			throw;
		}
	}

	public TextureCompressionPool(int workerCount)
	{
		ArgumentOutOfRangeException.ThrowIfNegativeOrZero(workerCount);
		_workers = new Thread[workerCount];
		try
		{
			for (int i = 0; i < workerCount; i++)
			{
				var worker = new Thread(Work)
				{
					IsBackground = true,
					Name = $"Texture Compression {i + 1}",
				};
				worker.Start();
				_workers[i] = worker;
			}

			lock (_pending)
			{
				while (_startedWorkers < workerCount)
				{
					Monitor.Wait(_pending);
				}
			}
			_startupError?.Throw();
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Run(int chunkCount, Action<Compressor, int> compressChunk)
	{
		ArgumentOutOfRangeException.ThrowIfNegativeOrZero(chunkCount);
		ArgumentNullException.ThrowIfNull(compressChunk);
		var batch = new Batch(chunkCount, compressChunk);

		lock (_pending)
		{
			while (!_stopping && _pending.Count == WorkerCount)
			{
				Monitor.Wait(_pending);
			}
			ObjectDisposedException.ThrowIf(_stopping, this);
			_pending.Enqueue(batch);
			Monitor.PulseAll(_pending);
		}

		batch.Wait();
	}

	public void Dispose()
	{
		lock (_pending)
		{
			_stopping = true;
			Monitor.PulseAll(_pending);
		}
		foreach (Thread? worker in _workers)
		{
			worker?.Join();
		}
	}

	private void Work()
	{
		Compressor? compressor = null;
		ExceptionDispatchInfo? startupError = null;
		try
		{
			compressor = CreateCompressor();
		}
		catch (Exception error)
		{
			startupError = ExceptionDispatchInfo.Capture(error);
		}
		lock (_pending)
		{
			_startupError ??= startupError;
			_startedWorkers++;
			Monitor.PulseAll(_pending);
		}

		using (compressor)
		{
			if (startupError != null || compressor == null)
			{
				return;
			}

			bool hasInput = false;
			while (true)
			{
				Batch batch;
				int chunk;
				lock (_pending)
				{
					while (_pending.Count == 0)
					{
						if (_stopping)
						{
							return;
						}
						if (hasInput)
						{
							// Keep the compressor but release the last chunk's native pixel buffer.
							compressor.Input.ClearTextureLayout();
							hasInput = false;
						}
						Monitor.Wait(_pending);
					}
					batch = _pending.Peek();
					chunk = batch.NextChunk++;
					if (batch.NextChunk == batch.ChunkCount)
					{
						_pending.Dequeue();
						Monitor.PulseAll(_pending);
					}
				}
				batch.Execute(compressor, chunk);
				hasInput = true;
			}
		}
	}

	private sealed class Batch(int chunkCount, Action<Compressor, int> compressChunk)
	{
		private int _remaining = chunkCount;
		private ExceptionDispatchInfo? _error;

		public int ChunkCount { get; } = chunkCount;
		public int NextChunk { get; set; }

		public void Execute(Compressor compressor, int chunk)
		{
			try
			{
				compressChunk(compressor, chunk);
			}
			catch (Exception error)
			{
				Interlocked.CompareExchange(ref _error, ExceptionDispatchInfo.Capture(error), null);
			}
			finally
			{
				if (Interlocked.Decrement(ref _remaining) == 0)
				{
					lock (this)
					{
						Monitor.Pulse(this);
					}
				}
			}
		}

		public void Wait()
		{
			ExceptionDispatchInfo? interruption = null;
			lock (this)
			{
				while (Volatile.Read(ref _remaining) > 0)
				{
					try
					{
						Monitor.Wait(this);
					}
					catch (ThreadInterruptedException error)
					{
						// The caller still owns buffers used by the accepted batch.
						interruption ??= ExceptionDispatchInfo.Capture(error);
					}
				}
			}
			_error?.Throw();
			interruption?.Throw();
		}
	}
}
