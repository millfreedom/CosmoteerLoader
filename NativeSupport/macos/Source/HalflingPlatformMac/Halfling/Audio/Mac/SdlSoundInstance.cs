#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;
using Halfling.Timing;

namespace Halfling.Audio.Mac;

internal sealed class SdlSoundInstance : BaseSoundInstance
{
    private const int DeclickFrames = SdlAudioManager.SampleRate / 1000;
    private readonly record struct Segment(long OutputStart, int Frames, double SourceStart, double Step, bool Loop);
    private readonly record struct Completion(long OutputFrame, bool NaturalEnd);

    [InlineArray(SdlChannelMatrix.MaxChannels)]
    private struct AudioFrame
    {
        private float _first;
    }

    private readonly SdlSound _sound;
    private readonly SdlSound.Reader _reader;
    private readonly SdlAudioGroup _group;
    private readonly SdlChannelMatrix _channelMatrix;
    private readonly bool _protectDecoderLead;
    // The inherited lock can be held by user callbacks. The mixer only takes the render lock.
    private readonly Lock _renderGate = new();
    private readonly Queue<Segment> _segments;
    private SdlAudioFilter _sourceFilter;
    private int _segmentConsumed;
    private double _readFrame;
    private double _playbackFrame;
    private long _loopsPlayed;
    private long _lastSilentUpdate = Stopwatch.GetTimestamp();
    private Completion? _completion;
    private Time _lastCallbackPosition = Time.MinValue;
    private bool _finished;
    private bool _deliveringOutputFailure;
    private volatile bool _stopped;
    private bool _paused;
    private bool _loop;
    private float _volume;
    private float _speed;
    private FilterParams? _filter;
    private AudioFrame _lastStreamSample;
    private int _fadeOutFrames;
    private int _fadeInFrames;

    public override Sound Sound => _sound;
    public override AudioGroup AudioGroup => _group;
    public override bool IsStopped => _stopped;
    internal bool UsesOutput { get; }

    public override bool Paused
    {
        get { lock (_renderGate) return _paused; }
        set { lock (_renderGate) _paused = value; }
    }

    public override bool Loop
    {
        get { lock (_renderGate) return _loop; }
        set
        {
            lock (_lockObj)
            lock (_renderGate)
            {
                _loop = value;
                if (value && !_stopped && _completion is { NaturalEnd: true } && _reader.FrameCount > 0)
                {
                    // The device can finish the clip before the main thread reports that it stopped.
                    _readFrame = _finished ? _reader.FrameCount - 1 : _readFrame % _reader.FrameCount;
                    _completion = null;
                    _finished = false;
                }
            }
        }
    }

    public override float Volume
    {
        get { lock (_renderGate) return _volume; }
        set { lock (_renderGate) _volume = SdlAudioGroup.CheckedMultiplier(value); }
    }

    public override float Speed
    {
        get { lock (_renderGate) return _speed; }
        set { lock (_renderGate) _speed = SdlAudioGroup.CheckedMultiplier(value); }
    }

    public override FilterParams? Filter
    {
        get { lock (_renderGate) return _filter; }
        set { lock (_renderGate) _filter = value; }
    }

    public override Time Position
    {
        get { lock (_renderGate) return _playbackFrame / _reader.Frequency; }
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, Time.Zero);
            lock (_lockObj)
            lock (_renderGate)
            {
                if (_stopped && UsesOutput)
                    return;
                _playbackFrame = _readFrame = GetStartingFrame(value);
                _lastCallbackPosition = _playbackFrame / _reader.Frequency;
                _loopsPlayed = 0;
                _segments.Clear();
                _sourceFilter.Reset();
                _reader.Reprime();
                _lastStreamSample = default;
                _fadeOutFrames = _fadeInFrames = 0;
                _segmentConsumed = 0;
                _completion = null;
                _finished = false;
            }
        }
    }

    internal SdlSoundInstance(SdlSound sound, SdlAudioGroup group, float volume,
        float speed, Time start, bool loop, FilterParams? filter, bool hasOutput)
    {
        _sound = sound;
        _protectDecoderLead = sound.IsContinuousStream;
        _reader = sound.CreateReader(_protectDecoderLead, decode: hasOutput);
        try
        {
            UsesOutput = hasOutput && _reader.FrameCount > 0;
            if (!UsesOutput)
                _reader.Close();
            _group = group;
            _channelMatrix = SdlChannelMatrix.For(_reader.Channels, group.Manager.OutputChannels);
            int mixBlocks = (group.Manager.PeriodFrames + SdlAudioManager.BlockFrames - 1) / SdlAudioManager.BlockFrames;
            _segments = new Queue<Segment>(Math.Max(8, mixBlocks));
            _volume = volume;
            _speed = speed;
            _playbackFrame = _readFrame = GetStartingFrame(start);
            if (start != Time.Zero)
                _lastCallbackPosition = _playbackFrame / _reader.Frequency;
            _loop = loop;
            _filter = filter;
        }
        catch
        {
            _reader.Close();
            throw;
        }
    }

    private double GetStartingFrame(Time position) =>
        Math.Floor(Math.Clamp(position.Seconds * _reader.Frequency, 0, Math.Max(0, _reader.FrameCount - 1)));

    private double EffectiveSpeed
    {
        get
        {
            double speed = _speed;
            for (AudioGroup? group = _group; group != null; group = group.ParentGroup)
            {
                float multiplier = group.Speed;
                if (multiplier == 0)
                    return 0;
                speed *= multiplier;
            }
            return speed > 0 ? Math.Clamp(speed, 1d / 1024, 1024) : 0;
        }
    }

    internal bool Mix(Span<float> output, long outputStart)
    {
        lock (_renderGate)
        {
            if (_stopped || _completion.HasValue)
                return false;
            double speed = EffectiveSpeed;
            double step = (double)_reader.Frequency / SdlAudioManager.SampleRate * speed;
            if (_paused || speed == 0)
            {
                // Publish a decode request without advancing the voice or reading the stream here.
                if (_reader.NeedsDecoder && _readFrame < _reader.FrameCount)
                {
                    using var idleSamples = _reader.LockSamples();
                    _reader.Prepare((long)_readFrame, step, _loop);
                }
                return false;
            }

            float gain = Math.Min(_volume, SdlAudioManager.MaxGain);
            _sourceFilter.Configure(_filter, _reader.Frequency);
            bool filtering = _sourceFilter.IsActive;

            double start = _readFrame;
            int channels = _channelMatrix.OutputChannels;
            using var samples = _reader.LockSamples();
            int fadePrefix = MixFadeOut(output);
            output = output[(fadePrefix * channels)..];
            outputStart += fadePrefix;
            if ((_loop || start < _reader.FrameCount) &&
                !_reader.Prepare((long)(_loop ? start % _reader.FrameCount : start), step, _loop))
                return fadePrefix > 0;
            // Preserve the soundtrack's cursor when a decoder page arrives late.
            int outputFrames = output.Length / channels;
            if (_protectDecoderLead && _reader.ShouldDeferBlock(start, step, outputFrames, _loop))
                return fadePrefix > 0;
            bool starved = false;
            Span<float> interpolated = stackalloc float[_reader.Channels];
            Span<float> mapped = stackalloc float[channels];
            int frame;
            for (frame = 0; frame < outputFrames; frame++)
            {
                double position = start + frame * step;
                if (position >= _reader.FrameCount)
                {
                    if (!_loop)
                        break;
                    position %= _reader.FrameCount;
                }

                long low = (long)position;
                long high = low + 1;
                if (high >= _reader.FrameCount)
                    high = _loop ? 0 : low;
                if (!_reader.TryRead(low, out var a))
                {
                    starved = true;
                    break;
                }
                float phase = (float)(position - low);
                if (phase != 0 && high != low)
                {
                    if (!_reader.TryRead(high, out var b))
                    {
                        starved = true;
                        break;
                    }
                    for (int channel = 0; channel < interpolated.Length; channel++)
                        interpolated[channel] = a[channel] + (b[channel] - a[channel]) * phase;
                    _channelMatrix.Apply(interpolated, mapped);
                }
                else
                {
                    _channelMatrix.Apply(a, mapped);
                }

                float frameGain = gain;
                if (_fadeInFrames > 0)
                    frameGain *= (DeclickFrames - --_fadeInFrames) / (float)DeclickFrames;
                for (int channel = 0; channel < channels; channel++)
                {
                    float sample = mapped[channel];
                    if (filtering)
                        sample = _sourceFilter.Process(channel, sample);
                    mapped[channel] = sample * frameGain;
                    output[frame * channels + channel] += mapped[channel];
                }
            }

            if (_reader.IsStreaming && frame > 0)
                mapped.CopyTo(_lastStreamSample);
            int fadeSuffix = 0;
            if (starved)
            {
                ReadOnlySpan<float> previous = _lastStreamSample;
                _fadeOutFrames = previous.ContainsAnyExcept(0f) ? DeclickFrames - 1 : 0;
                _fadeInFrames = DeclickFrames;
                fadeSuffix = MixFadeOut(output[(frame * channels)..]);
            }

            double end = start + frame * step;
            _readFrame = _loop ? end % _reader.FrameCount : Math.Min(end, _reader.FrameCount);
            if (frame > 0)
                _segments.Enqueue(new Segment(outputStart, frame, start, step, _loop));
            if (!_loop && end >= _reader.FrameCount)
                _completion = new Completion(outputStart + frame, NaturalEnd: true);
            return frame > 0 || fadePrefix > 0 || fadeSuffix > 0;
        }
    }

    // Extend the last rendered sample briefly. The fade consumes output frames, not source frames.
    private int MixFadeOut(Span<float> output)
    {
        int channels = _channelMatrix.OutputChannels;
        int frames = Math.Min(_fadeOutFrames, output.Length / channels);
        for (int frame = 0; frame < frames; frame++)
        {
            float level = _fadeOutFrames-- / (float)DeclickFrames;
            for (int channel = 0; channel < channels; channel++)
                output[frame * channels + channel] += _lastStreamSample[channel] * level;
        }
        if (frames > 0 && _fadeOutFrames == 0)
            _lastStreamSample = default;
        return frames;
    }

    internal void AdvancePlayback(long outputPosition)
    {
        lock (_renderGate)
        {
            while (_segments.TryPeek(out var segment))
            {
                int elapsed = (int)Math.Clamp(outputPosition - segment.OutputStart, 0, segment.Frames);
                if (elapsed <= _segmentConsumed)
                    break;
                double end = segment.SourceStart + elapsed * segment.Step;
                if (segment.Loop)
                {
                    double start = segment.SourceStart + _segmentConsumed * segment.Step;
                    _loopsPlayed += (long)(end / _reader.FrameCount) - (long)(start / _reader.FrameCount);
                    _playbackFrame = end % _reader.FrameCount;
                }
                else
                {
                    _playbackFrame = Math.Min(end, _reader.FrameCount);
                }
                if (elapsed < segment.Frames)
                {
                    _segmentConsumed = elapsed;
                    break;
                }
                _segments.Dequeue();
                _segmentConsumed = 0;
            }
            _finished = _completion is { } completion && completion.OutputFrame <= outputPosition;
        }
    }

    internal void EndAt(long outputPosition)
    {
        lock (_renderGate)
            _completion = new Completion(outputPosition, NaturalEnd: false);
    }

    internal void AdvanceSilently(long now)
    {
        lock (_renderGate)
        {
            long previous = _lastSilentUpdate;
            _lastSilentUpdate = Math.Max(now, previous);
            if (_stopped || _finished || _paused || now <= previous)
                return;
            double speed = EffectiveSpeed;
            if (speed == 0)
                return;

            double end = _playbackFrame + Stopwatch.GetElapsedTime(previous, now).TotalSeconds * _reader.Frequency * speed;
            if (_loop)
            {
                if (_reader.FrameCount == 0)
                    return;
                _loopsPlayed += (long)(end / _reader.FrameCount);
                _playbackFrame = end % _reader.FrameCount;
            }
            else
            {
                _playbackFrame = Math.Min(end, _reader.FrameCount);
                _finished = end >= _reader.FrameCount;
            }
        }
    }

    internal void FinishAfterOutputFailure()
    {
        lock (_lockObj)
        {
            if (_stopped || _deliveringOutputFailure)
                return;
            _deliveringOutputFailure = true;
            try
            {
                // Complete pending callbacks even when the voice was paused or looping.
                InvokePositionCallbacks(_lastCallbackPosition, Time.MaxValue);
            }
            finally
            {
                Stop();
            }
        }
    }

    internal void DeliverEvents()
    {
        lock (_lockObj)
        {
            Time position;
            Time previous;
            long loops;
            bool finished;
            lock (_renderGate)
            {
                if (_stopped || (_segments.Count == 0 && _playbackFrame == 0 && !_finished && _loopsPlayed == 0))
                    return;
                position = _playbackFrame / _reader.Frequency;
                previous = _lastCallbackPosition;
                loops = _loopsPlayed;
                finished = _finished;
                _loopsPlayed = 0;
                _lastCallbackPosition = position;
            }

            while (loops-- > 0 && !_stopped)
            {
                InvokePositionCallbacks(previous, (double)_reader.FrameCount / _reader.Frequency);
                previous = Time.MinValue;
            }
            if (!_stopped)
                InvokePositionCallbacks(previous, finished ? Time.MaxValue : position);
            lock (_renderGate)
                finished = _finished;
            if (finished)
                Stop();
        }
    }

    protected override void StopImpl()
    {
        lock (_renderGate)
        {
            _stopped = true;
            _segments.Clear();
        }
        _reader.Close();
        _group.Remove(this);
        _group.Manager.Remove(this);
    }

    // Instances are not pooled, so retaining one keeps its last sound and position readable.
    protected override void ReleaseToManagerImpl()
    {
    }
}
