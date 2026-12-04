using System;
using Halfling;
using Halfling.Gui;
using Halfling.Gui.Quick;
using Halfling.Timing;

namespace Cosmoteer.Music;

/// <summary>
/// The base class for a single music track.
/// </summary>
public abstract class MusicTrack : IDisposable
{
	private int _loopsLeft;

	private float _curZoomVolume = -1f;

	private float _curDynamicVolume = -1f;

	protected long? _fadingOutSinceBlock;

	private readonly WeakReference<object?> _prevSimRoot = new WeakReference<object>(null);

	private float _debugVolume;

	private bool _debugMute;

	protected bool _debugReset;

	/// <summary>
	/// Gets the rules for this music track.
	/// </summary>
	public MusicTrackRules Rules { get; }

	/// <summary>
	/// Gets the debug name for this track.
	/// </summary>
	public string DebugName => Rules.DebugName ?? Rules.GetDefaultDebugName();

	/// <summary>
	/// Gets the total number of samples in this track, or null if that is unknown or infinite.
	/// </summary>
	public abstract long? SampleLength { get; }

	/// <summary>
	/// Gets whether this track is of known finite length.
	/// </summary>
	public abstract bool IsFiniteLength { get; }

	/// <summary>
	/// Gets the number of audio channels.
	/// </summary>
	public int ChannelCount { get; }

	/// <summary>
	/// Gets the audio frequency.
	/// </summary>
	public int Frequency { get; }

	/// <summary>
	/// Gets the number of samples read from this track.
	/// </summary>
	public long SamplesRead { get; private set; }

	/// <summary>
	/// Gets the number of blocks read from this track.
	/// </summary>
	public long BlocksRead => SamplesRead / ChannelCount;

	/// <summary>
	/// Gets the number of seconds of audio samples that have been read from this track.
	/// </summary>
	public Time SecondsRead => (double)BlocksRead / (double)Frequency;

	/// <summary>
	/// Creates a new MusicTrack.
	/// </summary>
	protected MusicTrack(MusicTrackRules rules, int channelCount, int frequency)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
		ChannelCount = channelCount;
		Frequency = frequency;
		_loopsLeft = ((rules.Loop >= 0) ? rules.Loop : int.MaxValue);
	}

	/// <summary>
	/// Released any unmanaged resources allocated by this track.
	/// </summary>
	public abstract void Dispose();

	/// <summary>
	/// Reads as many samples as possible into the specified buffer.
	/// </summary>
	/// <param name="wasZero">True if all samples should be assumed to be zero. (They will not actually be set to zero.)</param>
	/// <returns>The number of samples actually merged into the buffer, which may be less than the number of samples requested.</returns>
	public int ReadSamples(Span<float> buf, MusicParameters parameters, out bool wasZero)
	{
		if (_debugReset)
		{
			Reset(parameters);
			_debugReset = false;
		}
		float targetZoomVolume = 1f;
		if (Rules.ZoomVolumes != null)
		{
			targetZoomVolume = GetLog2ValueVolume(parameters.Zoom, Rules.ZoomVolumes);
		}
		if (_curZoomVolume < 0f)
		{
			_curZoomVolume = targetZoomVolume;
		}
		float targetDynamicVolume = 1f;
		if (Rules.DynamicCondition != null || Rules.DynamicVolume != null)
		{
			if (Rules.DynamicCondition != null)
			{
				targetDynamicVolume *= (float)(Rules.DynamicCondition.Invoke(parameters) ? 1 : 0);
			}
			if (Rules.DynamicVolume != null)
			{
				targetDynamicVolume *= Rules.DynamicVolume.Invoke(parameters);
			}
		}
		if (_curDynamicVolume < 0f)
		{
			_curDynamicVolume = targetDynamicVolume;
		}
		long blocksRead = BlocksRead;
		if (!_fadingOutSinceBlock.HasValue)
		{
			Time? fadeOutAfter = Rules.FadeOutAfter;
			if (fadeOutAfter.HasValue)
			{
				Time fadeOutAfter2 = fadeOutAfter.GetValueOrDefault();
				if (SecondsRead >= fadeOutAfter2 && (Rules.FadeOutCondition == null || Rules.FadeOutCondition.Invoke(parameters)))
				{
					_fadingOutSinceBlock = blocksRead;
				}
			}
			if (Rules.FadeOutOnSimPop)
			{
				object curSim = parameters.CurSimRoot;
				_prevSimRoot.TryGetTarget(out object prevSimRoot);
				if (prevSimRoot != null && curSim != prevSimRoot)
				{
					_fadingOutSinceBlock = blocksRead;
				}
				_prevSimRoot.SetTarget(curSim);
			}
		}
		long fadeOutStartBlock = long.MaxValue;
		long fadeOutEndBlock = long.MaxValue;
		long fadeOutSilenceEndBlock = long.MaxValue;
		long? fadingOutSinceBlock = _fadingOutSinceBlock;
		if (fadingOutSinceBlock.HasValue)
		{
			long fadingOutSinceBlock2 = fadingOutSinceBlock.GetValueOrDefault();
			Time fadeOutDuration = Rules.FadeOutDuration ?? throw new InvalidOperationException("If FadeOutAfter is specified then FadeOutDuration must also be specified.");
			fadeOutStartBlock = fadingOutSinceBlock2;
			fadeOutEndBlock = fadeOutStartBlock + (long)((float)Frequency * (float)fadeOutDuration);
			fadeOutSilenceEndBlock = fadeOutEndBlock + (long)((float)Frequency * (float)Rules.SilenceAfterFadeOut);
			long blocksLeft = fadeOutSilenceEndBlock - blocksRead;
			long samplesLeft = blocksLeft * ChannelCount;
			buf = buf[..(int)Mathx.Min(buf.Length, samplesLeft)];
		}
		if ((targetZoomVolume == 0f && _curZoomVolume == 0f) || (targetDynamicVolume == 0f && _curDynamicVolume == 0f) || blocksRead >= fadeOutSilenceEndBlock || _debugMute)
		{
			wasZero = true;
			_debugVolume = 0f;
			return Advance(buf.Length, parameters);
		}
		int totalSamplesRead = 0;
		while (totalSamplesRead < buf.Length && _loopsLeft >= 0)
		{
			totalSamplesRead += ReadSamplesImpl(buf.Slice(totalSamplesRead), parameters);
			if (totalSamplesRead < buf.Length)
			{
				_loopsLeft--;
				if (_loopsLeft >= 0)
				{
					ResetImpl(parameters);
				}
			}
		}
		float newDebugVolume = 1f;
		if (Rules.TimeVolumes != null)
		{
			float vol = 1f;
			for (int i = 0; i < totalSamplesRead; i++)
			{
				long block = blocksRead + i / ChannelCount;
				float time = (float)block / (float)Frequency;
				vol = GetValueVolume(time, Rules.TimeVolumes);
				buf[i] *= vol;
			}
			newDebugVolume *= vol;
		}
		if (!_curZoomVolume.Equals(1f) || !targetZoomVolume.Equals(1f))
		{
			float velPerBlock = ((_curZoomVolume < targetZoomVolume) ? Rules.ZoomVolumeVelocityUp : Rules.ZoomVolumeVelocityDown) / (float)Frequency;
			for (int j = 0; j < totalSamplesRead; j++)
			{
				int block2 = j / ChannelCount;
				buf[j] *= Mathx.MoveToward(_curZoomVolume, targetZoomVolume, (float)block2 * velPerBlock);
			}
			int blockCount = totalSamplesRead / ChannelCount;
			_curZoomVolume = Mathx.MoveToward(_curZoomVolume, targetZoomVolume, (float)blockCount * velPerBlock);
			newDebugVolume *= _curZoomVolume;
		}
		if (!_curDynamicVolume.Equals(1f) || !targetDynamicVolume.Equals(1f))
		{
			float velPerBlock2 = ((_curDynamicVolume < targetDynamicVolume) ? Rules.DynamicVolumeVelocityUp : Rules.DynamicVolumeVelocityDown) / (float)Frequency;
			for (int k = 0; k < totalSamplesRead; k++)
			{
				int block3 = k / ChannelCount;
				buf[k] *= Mathx.MoveToward(_curDynamicVolume, targetDynamicVolume, (float)block3 * velPerBlock2);
			}
			int blockCount2 = totalSamplesRead / ChannelCount;
			_curDynamicVolume = Mathx.MoveToward(_curDynamicVolume, targetDynamicVolume, (float)blockCount2 * velPerBlock2);
			newDebugVolume *= _curDynamicVolume;
		}
		if (fadeOutStartBlock < long.MaxValue)
		{
			float vol2 = 1f;
			for (int l = 0; l < totalSamplesRead; l++)
			{
				long block4 = blocksRead + l / ChannelCount;
				vol2 = Mathx.Clamp01(1f - (float)(block4 - fadeOutStartBlock) / (float)(fadeOutEndBlock - fadeOutStartBlock));
				buf[l] *= vol2;
			}
			newDebugVolume *= vol2;
		}
		SamplesRead += totalSamplesRead;
		wasZero = false;
		_debugVolume = newDebugVolume;
		return totalSamplesRead;
	}

	/// <summary>
	/// Advances this track by the specified number of samples without actually reading any.
	/// </summary>
	/// <returns>The number of samples actually advanced, which may be less than the number of samples requested.</returns>
	public int Advance(int samples, MusicParameters parameters)
	{
		int totalSamplesAdvanced = 0;
		while (totalSamplesAdvanced < samples && _loopsLeft >= 0)
		{
			totalSamplesAdvanced += AdvanceImpl(samples, parameters);
			if (totalSamplesAdvanced < samples)
			{
				_loopsLeft--;
				if (_loopsLeft >= 0)
				{
					ResetImpl(parameters);
				}
			}
		}
		SamplesRead += totalSamplesAdvanced;
		return totalSamplesAdvanced;
	}

	/// <summary>
	/// Resets this track back to the beginning.
	/// </summary>
	public void Reset(MusicParameters parameters)
	{
		if (parameters == null)
		{
			throw new ArgumentNullException("parameters");
		}
		ResetImpl(parameters);
		_loopsLeft = ((Rules.Loop >= 0) ? Rules.Loop : int.MaxValue);
		_curZoomVolume = -1f;
		_curDynamicVolume = -1f;
		SamplesRead = 0L;
	}

	/// <summary>
	/// Displays information about this track and all sub-tracks in the music debugger.
	/// </summary>
	public virtual void DoDebuggerGui(QuickGui gui, int indent)
	{
		ContextMenuRef contextMenu = null;
		bool open;
		using (gui.ContextMenu(out contextMenu, out open))
		{
			if (open)
			{
				OnDebuggerContextMenu(gui);
			}
		}
		using (gui.LayoutRegion(null, QuickWidgetModifiers.Height(28f), QuickWidgetModifiers.DisableAutoHeight, contextMenu))
		{
			if (indent > 0)
			{
				gui.EmptySpace(20 * indent, QuickWidgetModifiers.Dock(DockMode.Left));
			}
			bool unmute = !_debugMute;
			gui.ToggleButton(ToggleButton.Style.Check, "", ref unmute, QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(28f));
			_debugMute = !unmute;
			int volPerc = (int)Mathx.Round(_debugVolume * 100f);
			TimeSpan time = TimeSpan.FromSeconds(SecondsRead);
			string text = ((_debugVolume > 0f && !_debugMute) ? $" {DebugName} - <good>{volPerc}%</good> - <white>{time:m\\:ss}</white>" : $" <gray>{DebugName} - {volPerc}% - {time:m\\:ss}</gray>");
			gui.Label(text, QuickWidgetModifiers.TextAlignLeft, QuickWidgetModifiers.XmlFormatting);
		}
	}

	/// <summary>
	/// Reads as many samples as possible into the specified buffer.
	/// </summary>
	/// <returns>The number of samples actually merged into the buffer, which may be less than the number of samples requested.</returns>
	protected abstract int ReadSamplesImpl(Span<float> buf, MusicParameters parameters);

	/// <summary>
	/// Advances this track by the specified number of samples without actually reading any.
	/// </summary>
	/// <returns>The number of samples actually advanced, which may be less than the number of samples requested.</returns>
	protected abstract int AdvanceImpl(int samples, MusicParameters parameters);

	/// <summary>
	/// Resets this track back to the beginning.
	/// </summary>
	protected abstract void ResetImpl(MusicParameters parameters);

	/// <summary>
	/// Returns the target volume based on a current value and graph of values to volumes.
	/// </summary>
	protected static float GetValueVolume(float value, (float Value, float Volume)[] volumes)
	{
		if (value <= volumes[0].Value)
		{
			return volumes[0].Volume;
		}
		for (int i = 0; i < volumes.Length - 1; i++)
		{
			if (value <= volumes[i + 1].Value)
			{
				float t = Mathx.InverseLerp(volumes[i].Value, volumes[i + 1].Value, value);
				return Mathx.Lerp(volumes[i].Volume, volumes[i + 1].Volume, t);
			}
		}
		return volumes[^1].Volume;
	}

	/// <summary>
	/// Returns the target volume based on a current value and graph of values to volumes.
	/// </summary>
	protected static float GetLog2ValueVolume(float value, (float Value, float Volume)[] volumes)
	{
		if (value <= volumes[0].Value)
		{
			return volumes[0].Volume;
		}
		for (int i = 0; i < volumes.Length - 1; i++)
		{
			if (value <= volumes[i + 1].Value)
			{
				float zoom = Mathx.Log2(value);
				float minZoom = Mathx.Log2(volumes[i].Value);
				float maxZoom = Mathx.Log2(volumes[i + 1].Value);
				float t = Mathx.InverseLerp(minZoom, maxZoom, zoom);
				return Mathx.Lerp(volumes[i].Volume, volumes[i + 1].Volume, t);
			}
		}
		return volumes[^1].Volume;
	}

	/// <summary>
	/// Called to populate the debugger context menu for this track.
	/// </summary>
	protected virtual void OnDebuggerContextMenu(QuickGui gui)
	{
		if (gui.MenuItem("Reset"))
		{
			_debugReset = true;
		}
		if (Rules.FadeOutDuration.HasValue && gui.MenuItem("Trigger Fade Out"))
		{
			_fadingOutSinceBlock = BlocksRead;
		}
	}
}
