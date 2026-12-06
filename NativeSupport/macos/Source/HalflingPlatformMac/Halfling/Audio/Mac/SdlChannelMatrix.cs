#nullable enable

using System;
using System.Collections.Generic;
using Halfling.Windows.Mac;

namespace Halfling.Audio.Mac;

internal sealed class SdlChannelMatrix
{
    internal const int MaxChannels = 8;

    private readonly record struct Route(int Source, int Output, float Gain);
    private static readonly SdlChannelMatrix?[,] Matrices = new SdlChannelMatrix[MaxChannels, MaxChannels];
    private readonly Route[]? _routes;
    internal int OutputChannels { get; }

    private SdlChannelMatrix(int sourceChannels, int outputChannels)
    {
        OutputChannels = outputChannels;
        if (sourceChannels == outputChannels && sourceChannels is not (5 or 7))
            return;

        List<Route> routes = new();
        if (sourceChannels <= 2)
        {
            int secondOutput = Math.Min(1, outputChannels - 1);
            float gain = secondOutput == 0 ? 0.5f : 1f;
            routes.Add(new Route(0, 0, gain));
            routes.Add(new Route(sourceChannels - 1, secondOutput, gain));
        }
        else
        {
            AddConversionRoutes(routes, sourceChannels, outputChannels);
        }
        _routes = routes.ToArray();
    }

    internal static SdlChannelMatrix For(int sourceChannels, int outputChannels)
    {
        // Voices obtain their routing before the manager publishes them to the audio callback.
        lock (Matrices)
        {
            return Matrices[sourceChannels - 1, outputChannels - 1] ??=
                new SdlChannelMatrix(sourceChannels, outputChannels);
        }
    }

    internal void Apply(ReadOnlySpan<float> source, Span<float> output)
    {
        if (_routes == null)
        {
            source.CopyTo(output);
            return;
        }
        output.Clear();
        foreach (var route in _routes)
            output[route.Output] += source[route.Source] * route.Gain;
    }

    private static void AddConversionRoutes(List<Route> routes, int sourceChannels, int outputChannels)
    {
        // XAudio2's implicit 5.0 has a center channel. Put it into SDL's 5.1 layout with a
        // silent LFE, so conversion to SDL's 4.1 keeps the center out of the subwoofer.
        // XAudio2's implicit 6.1 puts BackCenter last. SDL puts it before the side pair.
        ReadOnlySpan<int> inputOrder = (sourceChannels, outputChannels) switch
        {
            (5, > 1) => [0, 1, 2, 4, 5],
            (7, _) => [0, 1, 2, 3, 5, 6, 4],
            _ => [],
        };
        // The five-to-mono conversion gives all inputs equal weight regardless of layout.
        int converterChannels = sourceChannels == 5 && outputChannels > 1 ? 6 : sourceChannels;
        Span<float> impulses = stackalloc float[converterChannels * sourceChannels];
        impulses.Clear();
        for (int channel = 0; channel < sourceChannels; channel++)
            impulses[channel * converterChannels + (inputOrder.IsEmpty ? channel : inputOrder[channel])] = 1;

        // SDL 2 uses the measured XAudio2 default channel conversion coefficients published by FAudio.
        // Sample one input channel per frame and cache the result for allocation-free mixing.
        Span<float> converted = stackalloc float[outputChannels * sourceChannels];
        SdlNative.SDL_ConvertAudioChannels(impulses, converterChannels, converted, outputChannels, SdlAudioManager.SampleRate);
        for (int source = 0; source < sourceChannels; source++)
        {
            for (int output = 0; output < outputChannels; output++)
            {
                float gain = converted[source * outputChannels + output];
                if (gain != 0)
                    routes.Add(new Route(source, output, gain));
            }
        }
    }
}
