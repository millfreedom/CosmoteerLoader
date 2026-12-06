using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using NAudio.Wave;

namespace Halfling.Audio.Mac;

internal sealed unsafe class MacMp3WaveStream : WaveStream
{
    private const string AudioToolbox = "/System/Library/Frameworks/AudioToolbox.framework/AudioToolbox";
    private const uint Mp3File = 0x4D504733; // MPG3
    private const uint LinearPcm = 0x6C70636D; // lpcm
    private const uint FileDataFormat = 0x66666D74; // ffmt
    private const uint ClientDataFormat = 0x63666D74; // cfmt
    private const uint FileLengthFrames = 0x2366726D; // #frm
    private const uint SignedPacked = (1 << 2) | (1 << 3);

    private readonly Input _input;
    private readonly long _frames;
    private readonly byte[] _partialFrame;
    private GCHandle _inputHandle;
    private nint _file;
    private nint _decoder;
    private long _position;
    private int _remainingFrameBytes;

    public override WaveFormat WaveFormat { get; }
    public override long Length => _frames * WaveFormat.BlockAlign;

    public override long Position
    {
        get => _position;
        set
        {
            ObjectDisposedException.ThrowIf(_decoder == 0, this);
            long frame = Math.Clamp(value / WaveFormat.BlockAlign, 0, _frames);
            long position = frame * WaveFormat.BlockAlign;
            if (position == _position)
                return;
            if (frame < _frames)
                Check(ExtAudioFileSeek(_decoder, frame));
            _position = position;
            _remainingFrameBytes = 0;
        }
    }

    internal MacMp3WaveStream(Stream stream)
    {
        try
        {
            if (!stream.CanRead || !stream.CanSeek)
                throw new ArgumentException("MP3 decoding requires a readable, seekable stream.", nameof(stream));
            _input = new Input(stream);
            _inputHandle = GCHandle.Alloc(_input);
            Check(AudioFileOpenWithCallbacks(GCHandle.ToIntPtr(_inputHandle), &ReadSource, 0,
                &GetSourceSize, 0, Mp3File, out _file));
            Check(ExtAudioFileWrapAudioFileID(_file, 0, out _decoder));

            AudioFormat encoded = default;
            uint formatBytes = (uint)sizeof(AudioFormat);
            Check(ExtAudioFileGetProperty(_decoder, FileDataFormat, ref formatBytes, &encoded));
            WaveFormat = new WaveFormat(checked((int)encoded.SampleRate), 16, checked((int)encoded.Channels));
            _partialFrame = new byte[WaveFormat.BlockAlign];
            var decoded = new AudioFormat
            {
                SampleRate = encoded.SampleRate,
                FormatId = LinearPcm,
                Flags = SignedPacked,
                BytesPerPacket = (uint)WaveFormat.BlockAlign,
                FramesPerPacket = 1,
                BytesPerFrame = (uint)WaveFormat.BlockAlign,
                Channels = encoded.Channels,
                BitsPerChannel = 16,
            };
            Check(ExtAudioFileSetProperty(_decoder, ClientDataFormat, (uint)sizeof(AudioFormat), &decoded));
            long frames = 0;
            uint frameCountBytes = sizeof(long);
            Check(ExtAudioFileGetProperty(_decoder, FileLengthFrames, ref frameCountBytes, &frames));
            _frames = frames;
        }
        catch
        {
            ReleaseNative();
            throw;
        }
    }

    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    public override int Read(Span<byte> buffer)
    {
        ObjectDisposedException.ThrowIf(_decoder == 0, this);
        buffer = buffer[..(int)Math.Min(buffer.Length, Length - _position)];
        int frameBytes = WaveFormat.BlockAlign;
        int copied = Math.Min(buffer.Length, _remainingFrameBytes);
        if (copied != 0)
        {
            _partialFrame.AsSpan(frameBytes - _remainingFrameBytes, copied).CopyTo(buffer);
            _remainingFrameBytes -= copied;
            _position += copied;
        }

        Span<byte> remaining = buffer[copied..];
        int fullBytes = remaining.Length / frameBytes * frameBytes;
        int decoded = ReadFrames(remaining[..fullBytes]);
        _position += decoded;
        copied += decoded;
        remaining = buffer[copied..];
        if (decoded != fullBytes || remaining.IsEmpty)
            return copied;

        // AudioToolbox reads whole PCM frames. Hold the spare bytes for the next stream read.
        if (ReadFrames(_partialFrame) == frameBytes)
        {
            _partialFrame.AsSpan(0, remaining.Length).CopyTo(remaining);
            _remainingFrameBytes = frameBytes - remaining.Length;
            _position += remaining.Length;
            copied += remaining.Length;
        }
        return copied;
    }

    private int ReadFrames(Span<byte> buffer)
    {
        uint frames = (uint)(buffer.Length / WaveFormat.BlockAlign);
        if (frames == 0)
            return 0;

        fixed (byte* bytes = buffer)
        {
            var audio = new AudioBufferList
            {
                Count = 1,
                Channels = (uint)WaveFormat.Channels,
                ByteCount = frames * (uint)WaveFormat.BlockAlign,
                Data = bytes,
            };
            Check(ExtAudioFileRead(_decoder, ref frames, ref audio));
        }
        return checked((int)frames * WaveFormat.BlockAlign);
    }

    protected override void Dispose(bool disposing)
    {
        ReleaseNative();
        base.Dispose(disposing);
    }

    ~MacMp3WaveStream() => ReleaseNative();

    private void ReleaseNative()
    {
        if (_decoder != 0)
            ExtAudioFileDispose(_decoder);
        if (_file != 0)
            AudioFileClose(_file);
        if (_inputHandle.IsAllocated)
            _inputHandle.Free();
        _decoder = _file = 0;
    }

    private void Check(int status)
    {
        _input.Error?.Throw();
        if (status != 0)
            throw new IOException($"AudioToolbox MP3 decoding failed (OSStatus {status}).");
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static int ReadSource(nint clientData, long position, uint count, void* buffer, uint* actual)
    {
        var input = (Input)GCHandle.FromIntPtr(clientData).Target;
        *actual = 0;
        try
        {
            input.Stream.Position = input.Offset + position;
            var bytes = new Span<byte>(buffer, checked((int)count));
            while (*actual < count)
            {
                int read = input.Stream.Read(bytes[(int)*actual..]);
                if (read == 0)
                    break;
                *actual += (uint)read;
            }
            return 0;
        }
        catch (Exception ex)
        {
            input.Error = ExceptionDispatchInfo.Capture(ex);
            return -50;
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static long GetSourceSize(nint clientData)
    {
        var input = (Input)GCHandle.FromIntPtr(clientData).Target;
        return input.Length;
    }

    private sealed class Input
    {
        internal readonly Stream Stream;
        internal readonly long Offset;
        internal readonly long Length;
        internal ExceptionDispatchInfo Error;

        internal Input(Stream stream)
        {
            Stream = stream;
            Offset = stream.Position;
            Length = stream.Length - Offset;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AudioFormat
    {
        internal double SampleRate;
        internal uint FormatId, Flags, BytesPerPacket, FramesPerPacket, BytesPerFrame, Channels, BitsPerChannel, Reserved;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AudioBufferList
    {
        internal uint Count, Padding, Channels, ByteCount;
        internal byte* Data;
    }

    [DllImport(AudioToolbox)]
    private static extern int AudioFileOpenWithCallbacks(nint clientData,
        delegate* unmanaged[Cdecl]<nint, long, uint, void*, uint*, int> read,
        nint write, delegate* unmanaged[Cdecl]<nint, long> size, nint setSize, uint fileType, out nint file);
    [DllImport(AudioToolbox)] private static extern int AudioFileClose(nint file);
    [DllImport(AudioToolbox)] private static extern int ExtAudioFileWrapAudioFileID(nint file, byte writing, out nint decoder);
    [DllImport(AudioToolbox)] private static extern int ExtAudioFileDispose(nint decoder);
    [DllImport(AudioToolbox)] private static extern int ExtAudioFileGetProperty(nint decoder, uint property, ref uint size, void* value);
    [DllImport(AudioToolbox)] private static extern int ExtAudioFileSetProperty(nint decoder, uint property, uint size, void* value);
    [DllImport(AudioToolbox)] private static extern int ExtAudioFileSeek(nint decoder, long frame);
    [DllImport(AudioToolbox)] private static extern int ExtAudioFileRead(nint decoder, ref uint frames, ref AudioBufferList buffer);
}
