using System;
using System.Runtime.InteropServices;
using Halfling.Audio;
using Halfling.Gui.Quick;

namespace Cosmoteer.Music;

/// <summary>
/// Implements SoundStream using a hierarchy of music tracks than can play in sequence/parallel and at various volumes depending on the state of the game.
/// </summary>
public sealed class MusicStream : SoundStream
{
	private MusicTrack _rootTrack;

	private long _position;

	/// <summary>
	/// Gets the length of this stream in bytes.
	/// </summary>
	public override long Length => 9223372036854775804L;

	/// <summary>
	/// Gets the position of this stream in bytes.
	/// </summary>
	public override long Position
	{
		get
		{
			return _position;
		}
		set
		{
		}
	}

	/// <summary>
	/// Gets the number of audio channels.
	/// </summary>
	public override int ChannelCount => _rootTrack.ChannelCount;

	/// <summary>
	/// Gets the audio frequency.
	/// </summary>
	public override int Frequency => _rootTrack.Frequency;

	/// <summary>
	/// Gets the number of bytes per sample.
	/// </summary>
	public override int BytesPerSample => 4;

	/// <summary>
	/// Gets how the samples are encoded.
	/// </summary>
	public override SoundStreamEncoding Encoding => SoundStreamEncoding.Float;

	/// <summary>
	/// Gets the parameters that govern how the music is played.
	/// </summary>
	public MusicParameters Parameters { get; }

	/// <summary>
	/// Creates a new MusicStream with the specified root music track.
	/// </summary>
	public MusicStream(MusicTrackRules rootTrack, MusicParameters parameters, int channelCount, int frequency)
	{
		if (rootTrack == null)
		{
			throw new ArgumentNullException("rootTrack");
		}
		if (parameters == null)
		{
			throw new ArgumentNullException("parameters");
		}
		Parameters = parameters;
		_rootTrack = rootTrack.CreateMusicTrack(parameters, channelCount, frequency);
	}

	/// <summary>
	/// Reads bytes of sound waveform data into the specified buffer.
	/// </summary>
	/// <returns>The total number of bytes read.</returns>
	public override int Read(byte[] buffer, int offset, int count)
	{
		return Read(buffer.AsSpan(offset, count));
	}

	/// <summary>
	/// Reads bytes of sound waveform data into the specified buffer.
	/// </summary>
	/// <returns>The total number of bytes read.</returns>
	public override int Read(Span<byte> buffer)
	{
		lock (_rootTrack)
		{
			Span<float> sampleBuf = MemoryMarshal.Cast<byte, float>(buffer);
			sampleBuf.Clear();
			int totalSamplesRead = 0;
			while (!sampleBuf.IsEmpty)
			{
				int samplesRead = _rootTrack.ReadSamples(sampleBuf, Parameters, out var _);
				totalSamplesRead += samplesRead;
				sampleBuf = sampleBuf.Slice(samplesRead);
				if (!sampleBuf.IsEmpty)
				{
					_rootTrack.Reset(Parameters);
				}
			}
			int bytesRead = totalSamplesRead * BytesPerSample;
			_position += bytesRead;
			return bytesRead;
		}
	}

	/// <summary>
	/// Displays information about this MusicStream and all its tracks in the music debugger.
	/// </summary>
	public void DoDebuggerGui(QuickGui gui)
	{
		_rootTrack.DoDebuggerGui(gui, 0);
	}

	/// <summary>
	/// Reloads the music stream from the beginning using a new root track.
	/// </summary>
	public void Reload(MusicTrackRules rootTrack)
	{
		if (rootTrack == null)
		{
			throw new ArgumentNullException("rootTrack");
		}
		lock (_rootTrack)
		{
			_rootTrack.Dispose();
			_rootTrack = rootTrack.CreateMusicTrack(Parameters, _rootTrack.ChannelCount, _rootTrack.Frequency);
		}
	}
}
