using System;
using System.Runtime.CompilerServices;

namespace Halfling.Audio.Mac;

internal struct SdlAudioFilter
{
    private FilterParams? _parameters;
    private int _sampleRate;
    private float _frequency;
    private float _inverseQ;
    private ChannelStates _channels;

    internal bool IsActive { get; private set; }

    internal void Configure(FilterParams? parameters, int sampleRate)
    {
        if (parameters == _parameters && sampleRate == _sampleRate)
        {
            // Quiet filter tails can otherwise leave subnormal values on the render thread.
            if (IsActive)
            {
                Span<ChannelState> channels = _channels;
                foreach (ref var channel in channels)
                    channel.ClearQuietHistory();
            }
            return;
        }

        if (IsOnePole(parameters?.FilterType) != IsOnePole(_parameters?.FilterType))
            Reset();

        _parameters = parameters;
        _sampleRate = sampleRate;
        if (parameters is not { } filter)
        {
            IsActive = false;
            Reset();
            return;
        }

        // Use the same coefficient mapping as the Windows backend for the authored values.
        _frequency = Math.Clamp(2f * MathF.Sin(MathF.PI * filter.Frequency / sampleRate), 0f, 1f);
        _inverseQ = float.IsNaN(filter.QFactor) ? 1f : Math.Clamp(1f / filter.QFactor, 0f, 1.5f);
        IsActive = filter.FilterType != FilterType.LowPassAmplify || _frequency != 1f || _inverseQ != 1f;
        if (!IsActive)
            Reset();
    }

    internal void Reset()
    {
        _channels = default;
    }

    internal float Process(int channel, float sample)
    {
        ref ChannelState state = ref _channels[channel];
        FilterType type = _parameters.GetValueOrDefault().FilterType;
        if (IsOnePole(type))
        {
            state.LowPass += _frequency * (sample - state.LowPass);
            return type == FilterType.LowPass ? state.LowPass : sample - state.LowPass;
        }

        // The XAudio2 state-variable filter uses the previous band-pass state for feedback.
        state.LowPass += _frequency * state.BandPass;
        float highPass = sample - state.LowPass - _inverseQ * state.BandPass;
        state.BandPass += _frequency * highPass;
        return type switch
        {
            FilterType.LowPassAmplify => state.LowPass,
            FilterType.HighPassAmplify => highPass,
            FilterType.BandPassAmplify => state.BandPass,
            FilterType.Notch => state.LowPass + highPass,
            _ => sample
        };
    }

    private static bool IsOnePole(FilterType? type) => type is FilterType.LowPass or FilterType.HighPass;

    [InlineArray(SdlChannelMatrix.MaxChannels)]
    private struct ChannelStates
    {
        private ChannelState _first;
    }

    private struct ChannelState
    {
        internal float LowPass;
        internal float BandPass;

        internal void ClearQuietHistory()
        {
            if (MathF.Abs(LowPass) < 1e-15f)
                LowPass = 0f;
            if (MathF.Abs(BandPass) < 1e-15f)
                BandPass = 0f;
        }
    }
}
