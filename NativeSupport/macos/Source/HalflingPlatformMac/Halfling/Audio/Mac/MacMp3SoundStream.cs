using System;
using System.IO;
using Halfling.Platforms.Mac;

namespace Halfling.Audio.Mac;

public sealed class MacMp3SoundStream : SoundStream
{
    private readonly FileStream _source;
    private readonly MacMp3WaveStream _reader;

    public MacMp3SoundStream(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        _source = File.OpenRead(MacPlatform.ResolveAssetPath(path));
        try
        {
            _reader = new MacMp3WaveStream(_source);
        }
        catch
        {
            _source.Dispose();
            throw;
        }
    }

    public override long Length => _reader.Length;

    public override long Position
    {
        get => _reader.Position;
        set => _reader.Position = value;
    }

    public override int ChannelCount => _reader.WaveFormat.Channels;
    public override int Frequency => _reader.WaveFormat.SampleRate;
    public override int BytesPerSample => _reader.WaveFormat.BitsPerSample / 8;
    public override SoundStreamEncoding Encoding => SoundStreamEncoding.Pcm;
    public override int Read(byte[] buffer, int offset, int count) => _reader.Read(buffer, offset, count);
    public override int Read(Span<byte> buffer) => _reader.Read(buffer);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _reader.Dispose();
            _source.Dispose();
        }
        base.Dispose(disposing);
    }
}
