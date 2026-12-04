using System;
using System.Collections.Generic;
using System.IO;
using Halfling.Timing;

namespace Halfling.Audio;

/// <summary>
/// Base class for reading waveforms from formatted audio streams such as files.
/// </summary>
public abstract class SoundStream : Stream
{
	private static readonly Dictionary<string, Func<string, SoundStream>> _soundStreamFactories;

	/// <summary>
	/// Gets whether this SoundStream supports reading. (true)
	/// </summary>
	public sealed override bool CanRead => true;

	/// <summary>
	/// Gets whether this SoundStream supports seeking. (true)
	/// </summary>
	public sealed override bool CanSeek => true;

	/// <summary>
	/// Gets whether this SoundStream supports writing. (false)
	/// </summary>
	public sealed override bool CanWrite => false;

	/// <summary>
	/// Gets the number of audio channels.
	/// </summary>
	public abstract int ChannelCount { get; }

	/// <summary>
	/// Gets the audio frequency.
	/// </summary>
	public abstract int Frequency { get; }

	/// <summary>
	/// Gets the number of bytes per sample.
	/// </summary>
	public abstract int BytesPerSample { get; }

	/// <summary>
	/// Gets how the samples are encoded.
	/// </summary>
	public abstract SoundStreamEncoding Encoding { get; }

	/// <summary>
	/// Gets the total number of samples in the stream, which is Length / BytesPerSample or
	/// BlockCount * ChannelCount.
	/// </summary>
	public long SampleCount => Length / BytesPerSample;

	/// <summary>
	/// Gets the number of bytes per sample block, which is ChannelCount * BytesPerSample.
	/// </summary>
	public int BytesPerBlock => ChannelCount * BytesPerSample;

	/// <summary>
	/// Gets the total number of blocks in the stream, which is Length / BytesPerBlock.
	/// </summary>
	public long BlockCount => Length / BytesPerBlock;

	/// <summary>
	/// Gets the duration of the sounds.
	/// </summary>
	public Time Duration => (double)BlockCount / (double)Frequency;

	/// <summary>
	/// Static initializer.
	/// </summary>
	static SoundStream()
	{
		_soundStreamFactories = new Dictionary<string, Func<string, SoundStream>>();
		_soundStreamFactories.Add("wav", (string path) => new WavSoundStream(path));
		_soundStreamFactories.Add("ogg", (string path) => new OggVorbisSoundStream(path));
		_soundStreamFactories.Add("mp3", (string path) => new Mp3SoundStream(path));
	}

	/// <summary>
	/// Not supported.
	/// </summary>
	public sealed override void Flush()
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Not supported.
	/// </summary>
	public sealed override void SetLength(long value)
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Not supported.
	/// </summary>
	public sealed override void Write(byte[] buffer, int offset, int count)
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Modifies the current byte position from which data will be read.
	/// </summary>
	/// <returns>The new byte position.</returns>
	public sealed override long Seek(long offset, SeekOrigin origin)
	{
		switch (origin)
		{
		case SeekOrigin.Begin:
			Position = offset;
			break;
		case SeekOrigin.Current:
			Position += offset;
			break;
		case SeekOrigin.End:
			Position = Length - offset;
			break;
		default:
			throw new NotSupportedException($"Unknown SeekOrigin '{origin}'.");
		}
		return Position;
	}

	/// <summary>
	/// Creates a new SoundStream from the specified file.
	/// The actual implementation used will be determined by the file's extension.
	/// </summary>
	public static SoundStream FromFile(string path)
	{
		foreach (var (ext, factory) in _soundStreamFactories)
		{
			if (path.EndsWith("." + ext, StringComparison.OrdinalIgnoreCase))
			{
				return factory(path);
			}
		}
		throw new NotSupportedException("Could not determine SoundStream type from '" + path + "'.");
	}

	/// <summary>
	/// Sets the SoundStream factory callback for the specified file extension.
	/// </summary>
	public static void SetFactoryForExtension(string extension, Func<string, SoundStream> factory)
	{
		_soundStreamFactories[extension] = factory;
	}
}
