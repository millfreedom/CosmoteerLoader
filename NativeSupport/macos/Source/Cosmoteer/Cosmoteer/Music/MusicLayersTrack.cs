using System;
using Halfling;
using Halfling.Gui.Quick;
using Halfling.Pooling;

namespace Cosmoteer.Music;

/// <summary>
/// A music track the combines multiple sub-layers into a single track.
/// </summary>
internal class MusicLayersTrack : MusicTrack
{
	private readonly MusicTrack[] _layers;

	/// <summary>
	/// Gets the total number of samples in this track, or null if that is unknown or infinite.
	/// </summary>
	public override long? SampleLength
	{
		get
		{
			long ret = 0L;
			MusicTrack[] layers = _layers;
			foreach (MusicTrack layer in layers)
			{
				long? layerLength = layer.SampleLength;
				if (layerLength.HasValue)
				{
					long l = layerLength.GetValueOrDefault();
					ret = Mathx.Max(ret, l);
					continue;
				}
				return null;
			}
			return ret;
		}
	}

	/// <summary>
	/// Gets whether this track is of known finite length.
	/// </summary>
	public override bool IsFiniteLength
	{
		get
		{
			MusicTrack[] layers = _layers;
			foreach (MusicTrack layer in layers)
			{
				if (!layer.IsFiniteLength)
				{
					return false;
				}
			}
			return true;
		}
	}

	/// <summary>
	/// Creates a new MusicLayersTrack.
	/// </summary>
	public MusicLayersTrack(MusicLayersTrackRules rules, MusicParameters parameters, int channelCount, int frequency)
		: base(rules, channelCount, frequency)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		_layers = new MusicTrack[rules.Layers.Length];
		for (int i = 0; i < _layers.Length; i++)
		{
			MusicTrack layer = rules.Layers[i].CreateMusicTrack(parameters, channelCount, frequency);
			_layers[i] = layer;
		}
	}

	/// <summary>
	/// Released any unmanaged resources allocated by this track.
	/// </summary>
	public override void Dispose()
	{
		MusicTrack[] layers = _layers;
		foreach (MusicTrack layer in layers)
		{
			layer.Dispose();
		}
	}

	/// <summary>
	/// Displays information about this track and all sub-tracks in the music debugger.
	/// </summary>
	public override void DoDebuggerGui(QuickGui gui, int indent)
	{
		base.DoDebuggerGui(gui, indent);
		MusicTrack[] layers = _layers;
		foreach (MusicTrack layer in layers)
		{
			layer.DoDebuggerGui(gui, indent + 1);
		}
	}

	/// <summary>
	/// Reads as many samples as possible into the specified buffer.
	/// </summary>
	/// <returns>The number of samples actually merged into the buffer, which may be less than the number of samples requested.</returns>
	protected override int ReadSamplesImpl(Span<float> buf, MusicParameters parameters)
	{
		float[] tempBuf;
		using (TempArray<float>.AllocMin(buf.Length, out tempBuf))
		{
			int totalSamplesRead = 0;
			MusicTrack[] layers = _layers;
			foreach (MusicTrack layer in layers)
			{
				int samplesRead = layer.ReadSamples(tempBuf.AsSpan(0, buf.Length), parameters, out var wasZero);
				if (!wasZero)
				{
					for (int j = 0; j < samplesRead; j++)
					{
						buf[j] += tempBuf[j];
					}
				}
				totalSamplesRead = Mathx.Max(totalSamplesRead, samplesRead);
			}
			return totalSamplesRead;
		}
	}

	/// <summary>
	/// Advances this track by the specified number of samples without actually reading any.
	/// </summary>
	/// <returns>The number of samples actually advanced, which may be less than the number of samples requested.</returns>
	protected override int AdvanceImpl(int samples, MusicParameters parameters)
	{
		int totalSamplesAdvanced = 0;
		MusicTrack[] layers = _layers;
		foreach (MusicTrack layer in layers)
		{
			int samplesAdvanced = layer.Advance(samples, parameters);
			totalSamplesAdvanced = Mathx.Max(totalSamplesAdvanced, samplesAdvanced);
		}
		return totalSamplesAdvanced;
	}

	/// <summary>
	/// Resets this track back to the beginning.
	/// </summary>
	protected override void ResetImpl(MusicParameters parameters)
	{
		MusicTrack[] layers = _layers;
		foreach (MusicTrack layer in layers)
		{
			layer.Reset(parameters);
		}
	}
}
