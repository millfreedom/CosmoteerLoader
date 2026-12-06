#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using Halfling.Logging;
using Halfling.Timing;

namespace Halfling.Audio.Mac;

internal sealed class SdlAudioManager : AudioManager
{
    internal const int SampleRate = 48000;
    internal const int BlockFrames = 512;
    internal const float MaxGain = 16_777_216f;

    private readonly object _gate = new();
    private readonly MacAudioOutput? _output;
    private volatile SdlSoundInstance[] _voices = Array.Empty<SdlSoundInstance>();
    private volatile SdlAudioGroup[] _groups = Array.Empty<SdlAudioGroup>();
    private volatile bool _disposed;
    private Exception? _outputError;
    private Exception? _decodeError;
    private long _renderedFrames;
    private int _reportedOutputError;

    public override AudioGroup DefaultAudioGroup { get; }
    public override SoundFactory Sounds { get; } = new SdlSoundFactory();
    internal int OutputChannels => _output?.Channels ?? MacAudioOutput.StereoChannels;
    internal int PeriodFrames => _output?.PeriodFrames ?? BlockFrames;
    private bool HasActiveOutput => _output != null && !_disposed && Volatile.Read(ref _outputError) == null;

    internal SdlAudioManager()
    {
        try
        {
            _output = new MacAudioOutput(this);
        }
        catch (MacAudioUnavailableException ex)
        {
            Logger.Log("Audio output is unavailable. Continuing with silent playback. " + ex.Message);
        }

        try
        {
            DefaultAudioGroup = CreateAudioGroup("Default", null);
            _output?.Start();
        }
        catch
        {
            _output?.Dispose();
            throw;
        }
    }

    public override AudioGroup CreateAudioGroup(string? name, AudioGroup? parentGroup)
    {
        if (parentGroup != null && (parentGroup is not SdlAudioGroup parent || parent.Manager != this))
            throw new ArgumentException("The parent group belongs to a different audio manager.", nameof(parentGroup));
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (parentGroup is SdlAudioGroup sdlParent && Array.IndexOf(_groups, sdlParent) < 0)
                throw new ObjectDisposedException(nameof(parentGroup));
            var group = new SdlAudioGroup(this, name, (SdlAudioGroup?)parentGroup);
            _groups = _groups.Append(group).ToArray();
            return group;
        }
    }

    [return: NotNullIfNotNull(nameof(sound))]
    public override SoundInstance? Play(Sound? sound, AudioGroup? audioGroup, float volume = 1,
        float speed = 1, Time start = default, bool loop = false, FilterParams? filter = null)
    {
        SdlAudioGroup.CheckedMultiplier(volume, nameof(volume));
        SdlAudioGroup.CheckedMultiplier(speed, nameof(speed));
        if (double.IsNaN(start.Seconds))
            throw new ArgumentOutOfRangeException(nameof(start));
        if (sound == null)
            return null;
        if (sound is not SdlSound sdlSound)
            throw new ArgumentException("The sound must be created by the SDL sound factory.", nameof(sound));
        if ((audioGroup ?? DefaultAudioGroup) is not SdlAudioGroup group || group.Manager != this)
            throw new ArgumentException("The group belongs to a different audio manager.", nameof(audioGroup));

        var instance = new SdlSoundInstance(sdlSound, group, volume, speed, start, loop, filter, HasActiveOutput);
        group.Add(instance);
        lock (_gate)
        {
            if (!_disposed && Array.IndexOf(_groups, group) >= 0)
            {
                if (!instance.IsStopped)
                    _voices = _voices.Append(instance).ToArray();
                return instance;
            }
        }
        instance.Stop();
        ObjectDisposedException.ThrowIf(_disposed, this);
        throw new ObjectDisposedException(nameof(audioGroup));
    }

    public override void GetAllSoundInstances(IList<SoundInstance> instances)
    {
        ArgumentNullException.ThrowIfNull(instances);
        foreach (var voice in _voices)
        {
            if (!voice.IsStopped)
                instances.Add(voice);
        }
    }

    public override void HandleEvents()
    {
        if (_disposed)
            return;
        if (HasActiveOutput && _output?.IsStopped == true)
            ReportOutputFailure(new MacAudioUnavailableException("The audio output disconnected."));
        var voices = _voices;
        var error = Volatile.Read(ref _outputError);
        if (error != null && Interlocked.Exchange(ref _reportedOutputError, 1) == 0)
        {
            _output?.Dispose();
            Logger.LogError("macOS audio output failed. New sounds will play silently. " + error);
        }
        if (Interlocked.Exchange(ref _decodeError, null) is { } decodeError)
            Logger.LogError("Could not decode sound: " + decodeError);
        long now = Stopwatch.GetTimestamp();
        foreach (var voice in voices)
        {
            if (!voice.UsesOutput)
                voice.AdvanceSilently(now);
            else if (error != null)
            {
                voice.FinishAfterOutputFailure();
                continue;
            }
            voice.DeliverEvents();
        }
    }

    public override string GetDebugText()
    {
        lock (_gate)
        {
            if (_disposed)
                return "macOS audio stopped";
            if (!HasActiveOutput)
                return $"Silent audio, {_voices.Length} playing";
            return $"SDL2 audio, {OutputChannels} channels, {_voices.Length} playing, {PeriodFrames} frames per device period";
        }
    }

    internal void Remove(SdlSoundInstance instance)
    {
        lock (_gate)
        {
            _voices = _voices.Where(voice => voice != instance).ToArray();
        }
    }

    internal void Remove(SdlAudioGroup group)
    {
        lock (_gate)
            _groups = _groups.Where(existing => existing != group).ToArray();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            lock (_gate)
            {
                if (_disposed)
                    return;
                _disposed = true;
            }
            _output?.Dispose();
            foreach (var voice in _voices)
                voice.Stop();
            foreach (var group in _groups.Where(group => group.ParentGroup == null).ToArray())
                group.Dispose();
            foreach (var sound in Sounds.ToArray())
                sound.Dispose();
        }
        base.Dispose(disposing);
    }

    internal void ReportOutputFailure(Exception error) => Interlocked.CompareExchange(ref _outputError, error, null);

    internal void Render(Span<float> output)
    {
        output.Clear();
        if (!HasActiveOutput)
            return;
        int channels = OutputChannels;
        if (output.Length % channels != 0)
            throw new InvalidOperationException("SDL returned an incomplete audio frame.");

        var voices = _voices;
        var groups = _groups;
        // The next device request acknowledges the preceding callback's samples.
        foreach (var voice in voices)
            if (voice.UsesOutput)
                voice.AdvancePlayback(_renderedFrames);

        while (!output.IsEmpty)
        {
            int count = Math.Min(output.Length, BlockFrames * channels);
            RenderBlock(output[..count], voices, groups);
            output = output[count..];
            _renderedFrames += count / channels;
        }
    }

    private void RenderBlock(Span<float> output, SdlSoundInstance[] voices, SdlAudioGroup[] groups)
    {
        foreach (var group in groups)
            group.BeginMix();
        foreach (var voice in voices)
        {
            if (!voice.UsesOutput)
                continue;
            try
            {
                var group = (SdlAudioGroup)voice.AudioGroup;
                group.HasInput |= voice.Mix(group.Samples.AsSpan(0, output.Length), _renderedFrames);
            }
            catch (Exception ex)
            {
                Interlocked.CompareExchange(ref _decodeError, ex, null);
                voice.EndAt(_renderedFrames);
            }
        }

        // Groups are registered after their parents, so child submixes feed their parents first.
        for (int i = groups.Length - 1; i >= 0; i--)
            groups[i].MixToParent(output);
        for (int i = 0; i < output.Length; i++)
        {
            if (!float.IsFinite(output[i]))
                output[i] = 0f;
        }
    }
}

internal sealed class SdlAudioGroup : AudioGroup
{
    private volatile float _volume = 1f;
    private volatile float _speed = 1f;
    private readonly object _filterLock = new();
    private FilterParams? _filter;
    private readonly SdlAudioGroup? _outputGroup;
    private SdlAudioFilter _mixFilter;
    private bool _filterTail;

    internal SdlAudioManager Manager { get; }
    internal float[] Samples { get; }
    internal bool HasInput { get; set; }

    internal SdlAudioGroup(SdlAudioManager manager, string? name, SdlAudioGroup? parent)
        : base(name, parent)
    {
        Manager = manager;
        _outputGroup = parent;
        Samples = new float[SdlAudioManager.BlockFrames * manager.OutputChannels];
    }

    public override float Volume
    {
        get => _volume;
        set => _volume = CheckedMultiplier(value);
    }

    public override float Speed
    {
        get => _speed;
        set => _speed = CheckedMultiplier(value);
    }

    public override FilterParams? Filter
    {
        get { lock (_filterLock) return _filter; }
        set { lock (_filterLock) _filter = value; }
    }

    internal void Add(SoundInstance voice) => AddInstance(voice);

    internal void Remove(SoundInstance voice) => RemoveInstance(voice);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            Manager.Remove(this);
        base.Dispose(disposing);
    }

    internal void BeginMix()
    {
        HasInput = false;
        Array.Clear(Samples);
    }

    internal void MixToParent(Span<float> master)
    {
        _mixFilter.Configure(Filter, SdlAudioManager.SampleRate);
        if (!HasInput && !(_filterTail && _mixFilter.IsActive))
        {
            _filterTail = false;
            return;
        }

        Span<float> output = _outputGroup == null ? master : _outputGroup.Samples.AsSpan(0, master.Length);
        float gain = Math.Min(Volume, SdlAudioManager.MaxGain);
        bool filtering = _mixFilter.IsActive;
        bool hasSignal = false;
        int channels = Manager.OutputChannels;
        for (int i = 0; i < output.Length; i += channels)
        {
            for (int channel = 0; channel < channels; channel++)
            {
                int index = i + channel;
                float sample = Samples[index] * gain;
                if (filtering)
                {
                    sample = _mixFilter.Process(channel, sample);
                    hasSignal |= MathF.Abs(sample) > 1e-8f;
                }
                output[index] += sample;
            }
        }

        _filterTail = filtering && hasSignal;
        if (_outputGroup != null && (HasInput || hasSignal))
            _outputGroup.HasInput = true;
    }

    internal static float CheckedMultiplier(float value, string paramName = "value")
    {
        if (value < 0 || !float.IsFinite(value))
            throw new ArgumentOutOfRangeException(paramName);
        return value;
    }
}
