using System;
using System.Runtime.InteropServices;
using Halfling;
using Halfling.Audio;
using Halfling.IO;
using Halfling.Pooling;

namespace Cosmoteer.Music;

/// <summary>
/// A music track that simply reads from a single audio file.
/// </summary>
internal class MusicFileTrack : MusicTrack
{
	public static AbsolutePath? DebugReadingPath;

	public static long? DebugReadingStartSample;

	public static long? DebugReadingSampleCount;

	private readonly SoundStream _stream;

	/// <summary>
	/// Gets the rules for this MusicFileTrack.
	/// </summary>
	public new MusicFileTrackRules Rules { get; }

	/// <summary>
	/// Gets the total number of samples in this track, or null if that is unknown or infinite.
	/// </summary>
	public override long? SampleLength => _stream.SampleCount;

	/// <summary>
	/// Gets whether this track is of known finite length.
	/// </summary>
	public override bool IsFiniteLength => true;

	/// <summary>
	/// Creates a new MusicFileTrack.
	/// </summary>
	public MusicFileTrack(MusicFileTrackRules rules, int channelCount, int frequency)
		: base(rules, channelCount, frequency)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
		_stream = SoundStream.FromFile(rules.File);
		if (_stream.ChannelCount != ChannelCount)
		{
			throw new InvalidOperationException($"The channel count of the audio file {rules.File} does not match the channel count specified for the music stream.");
		}
		if (_stream.Frequency != Frequency)
		{
			throw new InvalidOperationException($"The frequency (sample rate) of the audio file {rules.File} does not match the frequency specified for the music stream.");
		}
	}

	/// <summary>
	/// Released any unmanaged resources allocated by this track.
	/// </summary>
	public override void Dispose()
	{
		_stream.Dispose();
	}

	/// <summary>
	/// Reads as many samples as possible into the specified buffer.
	/// </summary>
	/// <returns>The number of samples actually merged into the buffer, which may be less than the number of samples requested.</returns>
	protected override int ReadSamplesImpl(Span<float> buf, MusicParameters parameters)
	{
		switch (_stream.Encoding)
		{
		case SoundStreamEncoding.Float:
		{
			DebugReadingPath = Rules.File;
			DebugReadingStartSample = _stream.Position / 4;
			DebugReadingSampleCount = buf.Length;
			int bytesRead5 = _stream.Read(MemoryMarshal.Cast<float, byte>(buf));
			DebugReadingPath = null;
			DebugReadingStartSample = null;
			DebugReadingSampleCount = null;
			return bytesRead5 / 4;
		}
		case SoundStreamEncoding.Pcm:
			switch (_stream.BytesPerSample)
			{
			case 1:
			{
				sbyte[] tempBuf4;
				using (TempArray<sbyte>.AllocMin(buf.Length, out tempBuf4))
				{
					int bytesRead4 = _stream.Read(MemoryMarshal.Cast<sbyte, byte>(tempBuf4.AsSpan()).Slice(0, buf.Length));
					int samplesRead4 = bytesRead4 / 1;
					for (int l = 0; l < samplesRead4; l++)
					{
						buf[l] = (float)tempBuf4[l] / 127f;
					}
					return samplesRead4;
				}
			}
			case 2:
			{
				short[] tempBuf3;
				using (TempArray<short>.AllocMin(buf.Length, out tempBuf3))
				{
					int bytesRead3 = _stream.Read(MemoryMarshal.Cast<short, byte>(tempBuf3.AsSpan()).Slice(0, buf.Length));
					int samplesRead3 = bytesRead3 / 2;
					for (int k = 0; k < samplesRead3; k++)
					{
						buf[k] = (float)tempBuf3[k] / 32767f;
					}
					return samplesRead3;
				}
			}
			case 4:
			{
				int[] tempBuf2;
				using (TempArray<int>.AllocMin(buf.Length, out tempBuf2))
				{
					int bytesRead2 = _stream.Read(MemoryMarshal.Cast<int, byte>(tempBuf2.AsSpan()).Slice(0, buf.Length));
					int samplesRead2 = bytesRead2 / 4;
					for (int j = 0; j < samplesRead2; j++)
					{
						buf[j] = (float)tempBuf2[j] / 2.1474836E+09f;
					}
					return samplesRead2;
				}
			}
			case 8:
			{
				long[] tempBuf;
				using (TempArray<long>.AllocMin(buf.Length, out tempBuf))
				{
					int bytesRead = _stream.Read(MemoryMarshal.Cast<long, byte>(tempBuf.AsSpan()).Slice(0, buf.Length));
					int samplesRead = bytesRead / 8;
					for (int i = 0; i < samplesRead; i++)
					{
						buf[i] = (float)tempBuf[i] / 9.223372E+18f;
					}
					return samplesRead;
				}
			}
			default:
				throw new ArgumentOutOfRangeException();
			}
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Advances this track by the specified number of samples without actually reading any.
	/// </summary>
	/// <returns>The number of samples actually advanced, which may be less than the number of samples requested.</returns>
	protected override int AdvanceImpl(int samples, MusicParameters parameters)
	{
		int bytes = samples * _stream.BytesPerSample;
		long newPos = Mathx.Min(_stream.Position + bytes, Rules.ByteLength);
		bytes = (int)(newPos - _stream.Position);
		_stream.Position = newPos;
		return bytes / _stream.BytesPerSample;
	}

	/// <summary>
	/// Resets this track back to the beginning.
	/// </summary>
	protected override void ResetImpl(MusicParameters parameters)
	{
		_stream.Position = 0L;
	}
}
