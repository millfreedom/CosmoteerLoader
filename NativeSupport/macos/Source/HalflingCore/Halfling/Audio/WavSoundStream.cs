using System;
using System.IO;
using NAudio.Wave;

namespace Halfling.Audio;

/// <summary>
/// Reads waveforms from wav-formatted streams.
/// </summary>
public sealed class WavSoundStream : SoundStream
{
	private readonly WaveFileReader _reader;

	private readonly Stream? _stream;

	private readonly bool _closeStreamOnDispose;

	/// <summary>
	/// Gets the length in bytes of the stream.
	/// </summary>
	public override long Length => _reader.Length;

	/// <summary>
	/// Gets or sets the byte position within the stream.
	/// If the specified position is not a multiple of the block size, then it will be rounded down to a
	/// multiple of the block size.
	/// </summary>
	public override long Position
	{
		get
		{
			return _reader.Position;
		}
		set
		{
			_reader.Position = value / BytesPerBlock * BytesPerBlock;
		}
	}

	/// <summary>
	/// Gets the number of audio channels.
	/// </summary>
	public override int ChannelCount => _reader.WaveFormat.Channels;

	/// <summary>
	/// Gets the audio frequency.
	/// </summary>
	public override int Frequency => _reader.WaveFormat.SampleRate;

	/// <summary>
	/// Gets the number of bytes per sample.
	/// </summary>
	public override int BytesPerSample => _reader.WaveFormat.BitsPerSample / 8;

	/// <summary>
	/// Gets how the samples are encoded.
	/// </summary>
	public override SoundStreamEncoding Encoding => _reader.WaveFormat.Encoding switch
	{
		WaveFormatEncoding.Pcm => SoundStreamEncoding.Pcm, 
		WaveFormatEncoding.IeeeFloat => SoundStreamEncoding.Float, 
		_ => throw new NotSupportedException($"WAV file encoding '{_reader.WaveFormat.Encoding}' is not supported."), 
	};

	/// <summary>
	/// Creates a new WavSoundStream that reads data from the specified wav-formatted stream.
	/// </summary>
	public WavSoundStream(Stream stream, bool closeStreamOnDispose)
	{
		if (stream == null)
		{
			throw new ArgumentNullException("stream");
		}
		_stream = stream;
		_closeStreamOnDispose = closeStreamOnDispose;
		_reader = new WaveFileReader(stream);
	}

	/// <summary>
	/// Creates a new WavSoundStream that reads data from the specified wav-formatted file.
	/// </summary>
	public WavSoundStream(string path)
	{
		if (path == null)
		{
			throw new ArgumentNullException("path");
		}
		_reader = new WaveFileReader(App.Platform?.ResolveAssetPath(path) ?? path);
	}

	/// <summary>
	/// Releases the underlying stream if disposing is true.
	/// </summary>
	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			_reader.Dispose();
			if (_closeStreamOnDispose)
			{
				_stream.Close();
			}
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
		return _reader.Read(buffer, offset, count);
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
		return _reader.Read(buffer);
	}
}
