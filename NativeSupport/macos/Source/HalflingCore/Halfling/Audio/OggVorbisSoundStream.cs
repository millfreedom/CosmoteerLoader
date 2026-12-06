using System;
using System.IO;
using System.Runtime.InteropServices;
using NVorbis;

namespace Halfling.Audio;

/// <summary>
/// Reads waveforms from oggvorbis-formatted streams.
/// </summary>
public sealed class OggVorbisSoundStream : SoundStream
{
	private readonly VorbisReader _reader;
	private readonly bool _canSeek = true;

	/// <summary>
	/// Gets the length in bytes of the stream.
	/// </summary>
	public override long Length => _reader.TotalSamples * BytesPerBlock;

	/// <summary>
	/// Gets or sets the byte position within the stream.
	/// If the specified position is not a multiple of the block size, then it will be rounded down to a
	/// multiple of the block size.
	/// </summary>
	public override long Position
	{
		get
		{
			return _reader.SamplePosition * BytesPerBlock;
		}
		set
		{
			long position = value / BytesPerBlock;
			if (position != _reader.SamplePosition)
			{
				if (_canSeek)
				{
					// Index the stream's end before seeking. NVorbis can otherwise
					// try to seek past the final page when the target is exactly EOF.
					_ = _reader.TotalSamples;
				}
				_reader.SamplePosition = position;
				if (_reader.SamplePosition != position)
				{
					FinishSeek(position);
				}
			}
		}
	}

	/// <summary>
	/// Gets the number of audio channels.
	/// </summary>
	public override int ChannelCount => _reader.Channels;

	/// <summary>
	/// Gets the audio frequency.
	/// </summary>
	public override int Frequency => _reader.SampleRate;

	/// <summary>
	/// Gets the number of bytes per sample.
	/// </summary>
	public override int BytesPerSample => 4;

	/// <summary>
	/// Gets how the samples are encoded.
	/// </summary>
	public override SoundStreamEncoding Encoding => SoundStreamEncoding.Float;

	/// <summary>
	/// Creates a new OggVorbisSoundStream that reads data from the specified oggvorbis-formatted stream.
	/// </summary>
	public OggVorbisSoundStream(Stream stream, bool closeStreamOnDispose)
	{
		if (stream == null)
		{
			throw new ArgumentNullException("stream");
		}
		_canSeek = stream.CanSeek;
		_reader = new VorbisReader(stream, closeStreamOnDispose);
	}

	/// <summary>
	/// Creates a new OggVorbisSoundStream that reads data from the specified oggvorbis-formatted file.
	/// </summary>
	public OggVorbisSoundStream(string path)
	{
		if (path == null)
		{
			throw new ArgumentNullException("path");
		}
		_reader = new VorbisReader(App.Platform?.ResolveAssetPath(path) ?? path);
	}

	/// <summary>
	/// Releases the underlying stream if disposing is true.
	/// </summary>
	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			_reader.Dispose();
		}
		base.Dispose(disposing);
	}

	/// <summary>
	/// Reads a sequence of bytes starting from the current position.
	/// </summary>
	/// <returns>
	/// The total number of bytes read into the buffer.
	/// This can be less than the number of bytes requested if that many bytes are not currently
	/// available, or zero (0) if the end of the stream has been reached.
	/// </returns>
	public override int Read(byte[] buffer, int offset, int count)
	{
		return Read(buffer.AsSpan(offset, count));
	}

	/// <summary>
	/// Reads a sequence of bytes starting from the current position.
	/// </summary>
	/// <returns>
	/// The total number of bytes read into the buffer.
	/// This can be less than the number of bytes requested if that many bytes are not currently
	/// available, or zero (0) if the end of the stream has been reached.
	/// </returns>
	public override int Read(Span<byte> buffer)
	{
		Span<float> samples = MemoryMarshal.Cast<byte, float>(buffer);
		if (_canSeek)
		{
			int channels = ChannelCount;
			long framesRemaining = Math.Max(0, _reader.TotalSamples - _reader.SamplePosition);
			int framesToRead = (int)Math.Min(samples.Length / channels, framesRemaining);
			samples = samples[..(framesToRead * channels)];
		}
		int sampleCount = samples.IsEmpty ? 0 : _reader.ReadSamples(samples);
		return sampleCount * BytesPerSample;
	}

	private void FinishSeek(long position)
	{
		// Seeking inside a cropped final page can land after the requested frame.
		// Resume decoding from a position before it to preserve the exact cursor.
		long seekStart = position;
		while (_reader.SamplePosition > position && seekStart > 0)
		{
			seekStart = Math.Max(0, seekStart - Frequency);
			_reader.SamplePosition = seekStart;
		}

		Span<float> discard = stackalloc float[1024];
		int channels = ChannelCount;
		while (_reader.SamplePosition < position)
		{
			long previous = _reader.SamplePosition;
			int frames = (int)Math.Min(discard.Length / channels, position - previous);
			if (_reader.ReadSamples(discard[..(frames * channels)]) == 0 || _reader.SamplePosition <= previous)
			{
				break;
			}
		}
		if (_reader.SamplePosition != position)
		{
			throw new IOException($"Could not seek to Vorbis frame {position}.");
		}
	}
}
