#nullable enable

using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Threading;
using Halfling.IO;
using Halfling.Timing;

namespace Halfling.Audio.Mac;

internal sealed class SdlSoundFactory : SoundFactory
{
    protected override Sound CreateSound(SoundStream stream, bool ownsStream, AbsolutePath? filepath,
        ref StreamingMode streamingMode, StreamingSoundConfig? streamingConfig)
    {
        if (streamingMode == StreamingMode.Auto)
            streamingMode = stream.Duration < Time.FromSeconds(10) ? StreamingMode.None : StreamingMode.Streaming;

        return new SdlSound(stream, ownsStream, new Sound.CreationParameters(filepath, streamingMode),
            streamingConfig);
    }
}

internal sealed class SdlSound : Sound
{
    private const int MaxBufferSegments = 64;
    private const int DecoderIdleMilliseconds = 2000;
    private const double BufferedLeadSeconds = 0.3;
    private readonly object _streamLock = new();
    private readonly object _decodeGate = new();
    private Reader[] _readers = [];
    private long _decodeRequestVersion;
    private readonly SoundStream? _stream;
    private readonly bool _ownsStream;
    private readonly int _sampleBytes;
    private readonly SoundStreamEncoding _encoding;
    private readonly int _bufferSegments;
    private float[]? _samples;
    private volatile bool _disposed;
    private bool _decoderRunning;

    internal long FrameCount { get; private set; }
    internal int Frequency { get; private set; }
    internal int Channels { get; private set; }
    internal int PageFrames { get; }
    internal bool IsContinuousStream { get; }
    public override Time Duration => (double)FrameCount / Frequency;

    internal SdlSound(SoundStream stream, bool ownsStream, CreationParameters parameters, StreamingSoundConfig? config)
        : base(parameters)
    {
        bool keepStream = false;
        try
        {
            Channels = stream.ChannelCount;
            _sampleBytes = stream.BytesPerSample;
            _encoding = stream.Encoding;
            Frequency = stream.Frequency;
            bool validSamples = _encoding switch
            {
                SoundStreamEncoding.Pcm => _sampleBytes is >= 1 and <= 4,
                SoundStreamEncoding.Float => _sampleBytes is 4 or 8,
                _ => false,
            };
            if (Channels is < 1 or > SdlChannelMatrix.MaxChannels || Frequency <= 0 || stream.Length < 0 || !validSamples)
            {
                throw new NotSupportedException("This audio format cannot be mixed.");
            }
            FrameCount = stream.BlockCount;

            if (parameters.StreamingMode == StreamingMode.Streaming)
            {
                ArgumentNullException.ThrowIfNull(config);
                // The procedural soundtrack reports the largest representable frame count.
                IsContinuousStream = FrameCount == long.MaxValue / stream.BytesPerBlock;
                _stream = stream;
                _ownsStream = ownsStream;
                _bufferSegments = Math.Clamp(config.BufferSegments, 1, MaxBufferSegments);
                double frames = config.BufferTime.Seconds * Frequency / _bufferSegments;
                PageFrames = double.IsFinite(frames) ? (int)Math.Clamp(frames, 256, 65536) : 4096;
                keepStream = true;
            }
            else
            {
                long position = stream.Position;
                if (position < 0 || position > stream.Length)
                    throw new IOException("The audio stream position is outside its declared length.");
                FrameCount = (stream.Length - position) / stream.BytesPerBlock;
                _samples = new float[checked((int)(FrameCount * Channels))];
                byte[] buffer = new byte[4096 * Channels * _sampleBytes];
                for (int i = 0; i < _samples.Length;)
                {
                    int sampleCount = Math.Min(4096 * Channels, _samples.Length - i);
                    ReadFrames(stream, buffer, _samples.AsSpan(i, sampleCount));
                    i += sampleCount;
                }
            }
        }
        finally
        {
            if (ownsStream && !keepStream)
                stream.Dispose();
        }
    }

    internal Reader CreateReader(bool buffered, bool decode = true)
    {
        if (_stream == null)
        {
            lock (_streamLock)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                return new Reader(this, buffered, decode);
            }
        }

        // Stream format is immutable. Register its reader without waiting for a decoder read.
        lock (_decodeGate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            var reader = new Reader(this, buffered, decode);
            if (reader.NeedsDecoder)
            {
                StartDecoder();
                _readers = _readers.Append(reader).ToArray();
                SignalDecoderLocked();
            }
            return reader;
        }
    }

    public override void Reload(SoundStream stream)
    {
        if (CreateParams.StreamingMode == StreamingMode.Streaming)
            throw new NotSupportedException("Reloading streaming sounds is not supported.");

        using var replacement = new SdlSound(stream, ownsStream: false, CreateParams, config: null);
        lock (_streamLock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _samples = replacement._samples;
            Frequency = replacement.Frequency;
            FrameCount = replacement.FrameCount;
            Channels = replacement.Channels;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            lock (_streamLock)
            {
                lock (_decodeGate)
                {
                    if (_disposed)
                        return;
                    _disposed = true;
                    SignalDecoderLocked();
                }
                _samples = null;
                if (_ownsStream)
                    _stream!.Dispose();
            }
        }
        base.Dispose(disposing);
    }

    private void RemoveReader(Reader reader)
    {
        lock (_decodeGate)
        {
            _readers = _readers.Where(existing => existing != reader).ToArray();
            SignalDecoderLocked();
        }
    }

    private void RequestDecode()
    {
        lock (_decodeGate)
            SignalDecoderLocked();
    }

    private void SignalDecoderLocked()
    {
        _decodeRequestVersion++;
        Monitor.Pulse(_decodeGate);
    }

    private void StartDecoder()
    {
        if (_decoderRunning)
            return;
        var thread = new Thread(Decode)
        {
            IsBackground = true,
            Name = "Halfling Audio Decoder",
            Priority = ThreadPriority.AboveNormal,
        };
        thread.UnsafeStart();
        _decoderRunning = true;
    }

    private void Decode()
    {
        // A sound's instances share its stream cursor. Refill one page per instance in turn.
        // Capture the request version before refilling so newer requests cannot be lost before a wait.
        while (true)
        {
            Reader[] readers;
            long version;
            lock (_decodeGate)
            {
                if (_disposed)
                {
                    _decoderRunning = false;
                    return;
                }
                readers = _readers;
                version = _decodeRequestVersion;
            }

            bool refilled = false;
            foreach (var reader in readers)
            {
                try
                {
                    refilled |= reader.DecodePage();
                }
                catch (Exception error)
                {
                    reader.SetDecodeError(error);
                }
            }
            if (refilled)
                continue;

            lock (_decodeGate)
            {
                if (_disposed || _decodeRequestVersion != version)
                    continue;
                int timeout = readers.Length == 0 ? DecoderIdleMilliseconds : Timeout.Infinite;
                if (!Monitor.Wait(_decodeGate, timeout) && _decodeRequestVersion == version)
                {
                    _decoderRunning = false;
                    return;
                }
            }
        }
    }

    private void DecodePage(long frame, byte[] buffer, Span<float> output)
    {
        lock (_streamLock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            long offset = frame * Channels * _sampleBytes;
            var stream = _stream!;
            if (stream.Position != offset)
            {
                stream.Position = offset;
                if (stream.Position != offset)
                    throw new IOException($"Could not seek to audio frame {frame}.");
            }
            ReadFrames(stream, buffer, output);
        }
    }

    private void ReadFrames(SoundStream stream, byte[] buffer, Span<float> output)
    {
        stream.ReadExactly(buffer, 0, output.Length * _sampleBytes);
        for (int i = 0; i < output.Length; i++)
            output[i] = ReadSample(buffer.AsSpan(i * _sampleBytes, _sampleBytes));
    }

    private float ReadSample(ReadOnlySpan<byte> sample)
    {
        float value = _encoding == SoundStreamEncoding.Float
            ? (_sampleBytes == 4 ? BinaryPrimitives.ReadSingleLittleEndian(sample)
                : (float)BinaryPrimitives.ReadDoubleLittleEndian(sample))
            : _sampleBytes switch
            {
                1 => (sample[0] - 128) / 128f,
                2 => BinaryPrimitives.ReadInt16LittleEndian(sample) / 32768f,
                3 => (sample[0] << 8 | sample[1] << 16 | sample[2] << 24) / 2147483648f,
                _ => BinaryPrimitives.ReadInt32LittleEndian(sample) / 2147483648f,
            };
        return float.IsFinite(value) ? value : 0f;
    }

    internal sealed class Reader
    {
        private sealed class Page(long number, float[] samples)
        {
            internal long Number = number;
            internal float[] Samples = samples;
        }

        private readonly SdlSound _sound;
        private float[]? _samples;
        private readonly Lock _gate = new();
        private readonly Page[]? _pages;
        private readonly long _pageCount;
        private readonly int _bufferSegments;
        private byte[]? _decodeBuffer;
        private float[]? _spareSamples;
        private Page? _lastPage;
        private int _cachedPages;
        private bool _decoding;
        private long _firstRequestedPage = -1;
        private int _requestedPages;
        private bool _loop;
        private bool _priming = true;
        private bool _closed;
        private Exception? _decodeError;

        internal long FrameCount { get; }
        internal int Frequency { get; }
        internal int Channels { get; }
        internal bool IsStreaming => _pages != null;
        internal bool NeedsDecoder { get; }

        internal Reader(SdlSound sound, bool buffered, bool decode)
        {
            _sound = sound;
            _samples = sound._samples;
            FrameCount = sound.FrameCount;
            Frequency = sound.Frequency;
            Channels = sound.Channels;
            if (sound._stream != null)
            {
                NeedsDecoder = decode && FrameCount > 0;
                _pageCount = FrameCount == 0 ? 0 : (FrameCount - 1) / sound.PageFrames + 1;
                _pages = new Page[(int)Math.Min(_pageCount, MaxBufferSegments + 1)];
                int minimum = buffered ? (int)Math.Ceiling(BufferedLeadSeconds * Frequency / sound.PageFrames) : 0;
                _bufferSegments = Math.Max(sound._bufferSegments, minimum);
            }
        }

        internal Lock.Scope LockSamples() => _gate.EnterScope();

        // Prepare publishes the wanted range and TryRead consumes prepared pages. Neither does stream I/O.
        internal bool Prepare(long frame, double step, bool loop)
        {
            if (_pages == null)
                return true;
            if (_closed)
                return false;
            if (_decodeError is { } error)
                throw new IOException("Could not read the audio stream.", error);
            ObjectDisposedException.ThrowIf(_sound._disposed, _sound);

            long firstPage = frame / _sound.PageFrames;
            double speed = step * SdlAudioManager.SampleRate / Frequency;
            int count = (int)Math.Min(MaxBufferSegments, Math.Ceiling(_bufferSegments * Math.Max(1, speed))) + 1;
            count = (int)Math.Min(count, loop ? _pageCount : _pageCount - firstPage);
            bool changed = _firstRequestedPage != firstPage || _requestedPages != count || _loop != loop;
            _firstRequestedPage = firstPage;
            _requestedPages = count;
            _loop = loop;
            // Finite clips can start with the first usable page while look-ahead fills.
            // The procedural soundtrack still primes its full decoded lead.
            if (_priming && (_sound.IsContinuousStream ? FindMissingPage() < 0 : FindPage(firstPage) != null))
                _priming = false;
            if (changed && count > 0)
                _sound.RequestDecode();
            return !_priming;
        }

        internal void Reprime()
        {
            lock (_gate)
                _priming = true;
        }

        internal bool TryRead(long frame, out ReadOnlySpan<float> sample)
        {
            if (_pages == null)
            {
                sample = _samples.AsSpan((int)(frame * Channels), Channels);
                return true;
            }

            long pageNumber = frame / _sound.PageFrames;
            if (FindPage(pageNumber) is not { } page)
            {
                _priming = true;
                sample = default;
                return false;
            }
            _lastPage = page;
            int index = (int)(frame % _sound.PageFrames) * Channels;
            sample = page.Samples.AsSpan(index, Channels);
            return true;
        }

        internal bool ShouldDeferBlock(double start, double step, int outputFrames, bool loop)
        {
            if (_pages == null || outputFrames == 0 || start >= FrameCount)
                return false;

            int pageFrames = _sound.PageFrames;
            long firstPage = (long)start / pageFrames;
            double last = Math.Ceiling(start + (outputFrames - 1) * step);
            long lastPage = (long)Math.Min(last, FrameCount - 1) / pageFrames;
            long wrappedPage = loop && last >= FrameCount
                ? (long)Math.Min(last - FrameCount, FrameCount - 1) / pageFrames : -1;
            long pagesNeeded = Math.Min(_pageCount, lastPage - firstPage + 1 + wrappedPage + 1);

            // Very high pitch ratios can span more pages than the cache holds. Render
            // available frames in that case, so the source can advance its cache window.
            if (pagesNeeded > _requestedPages)
                return false;
            return !HasPages(firstPage, lastPage) || !HasPages(0, wrappedPage);
        }

        private bool HasPages(long first, long last)
        {
            for (long number = first; number <= last; number++)
            {
                if (FindPage(number) == null)
                    return false;
            }
            return true;
        }

        internal void Close()
        {
            lock (_gate)
            {
                if (_closed)
                    return;
                _closed = true;
                _samples = null;
                if (_pages != null)
                    Array.Clear(_pages);
                _lastPage = null;
                _cachedPages = 0;
                if (!_decoding)
                    ReleaseDecodeBuffers();
            }
            if (NeedsDecoder)
                _sound.RemoveReader(this);
        }

        internal bool DecodePage()
        {
            long pageNumber;
            lock (_gate)
            {
                pageNumber = _closed || _decodeError != null ? -1 : FindMissingPage();
                if (pageNumber < 0)
                    return false;
                _decoding = true;
            }

            int pageFrames = _sound.PageFrames;
            _decodeBuffer ??= new byte[pageFrames * Channels * _sound._sampleBytes];
            _spareSamples ??= new float[pageFrames * Channels];
            long firstFrame = pageNumber * pageFrames;
            int frames = (int)Math.Min(pageFrames, FrameCount - firstFrame);
            _sound.DecodePage(firstFrame, _decodeBuffer, _spareSamples.AsSpan(0, frames * Channels));

            lock (_gate)
            {
                if (!_closed && IsRequested(pageNumber))
                {
                    var pages = _pages!;
                    int index = 0;
                    while (index < _cachedPages && IsRequested(pages[index].Number))
                        index++;
                    if (index == _cachedPages)
                    {
                        pages[_cachedPages++] = new Page(pageNumber, _spareSamples);
                        _spareSamples = null;
                    }
                    else
                    {
                        Page page = pages[index];
                        page.Number = pageNumber;
                        (page.Samples, _spareSamples) = (_spareSamples, page.Samples);
                    }
                }
                _decoding = false;
                if (_closed)
                    ReleaseDecodeBuffers();
                return true;
            }
        }

        private long FindMissingPage()
        {
            for (int offset = 0; offset < _requestedPages; offset++)
            {
                long page = (_firstRequestedPage + offset) % _pageCount;
                if (FindPage(page) == null)
                    return page;
            }
            return -1;
        }

        internal void SetDecodeError(Exception error)
        {
            lock (_gate)
            {
                _decodeError = error;
                _decoding = false;
                ReleaseDecodeBuffers();
            }
        }

        private Page? FindPage(long number)
        {
            if (_lastPage?.Number == number)
                return _lastPage;
            for (int index = 0; index < _cachedPages; index++)
            {
                if (_pages![index].Number == number)
                    return _pages[index];
            }
            return null;
        }

        private bool IsRequested(long page)
        {
            long offset = page - _firstRequestedPage;
            if (_loop && offset < 0)
                offset += _pageCount;
            return offset >= 0 && offset < _requestedPages;
        }

        private void ReleaseDecodeBuffers()
        {
            _decodeBuffer = null;
            _spareSamples = null;
        }
    }
}
