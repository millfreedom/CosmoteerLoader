#nullable enable

using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Halfling.Audio;
using HarmonyLib;
using NVorbis;

namespace Halfling.Platforms;

internal static partial class MacCorePatches
{
    private static readonly ConditionalWeakTable<OggVorbisSoundStream, object> NonSeekableVorbis = new();
    private static readonly object NonSeekable = new();

    private static void InstallVorbis(Harmony harmony)
    {
        Type stream = typeof(OggVorbisSoundStream);
        Patch(harmony, Constructor(stream, typeof(Stream), typeof(bool)), postfix: nameof(RememberVorbisStream));
        Patch(harmony, Method(stream, "set_Position", typeof(long)), prefix: nameof(SeekVorbis));
        Patch(harmony, Method(stream, nameof(Stream.Read), typeof(Span<byte>)), prefix: nameof(ReadVorbis));
    }

    private static void RememberVorbisStream(OggVorbisSoundStream __instance, Stream __0)
    {
        if (!__0.CanSeek)
            NonSeekableVorbis.Add(__instance, NonSeekable);
    }

    private static bool SeekVorbis(OggVorbisSoundStream __instance, long __0, VorbisReader ____reader)
    {
        if (NonSeekableVorbis.TryGetValue(__instance, out _))
            return true;

        long frame = __0 / __instance.BytesPerBlock;
        if (frame == ____reader.SamplePosition)
            return false;

        // Index the final page before seeking so a seek to EOF knows the true sample count.
        _ = ____reader.TotalSamples;
        ____reader.SamplePosition = frame;
        long leadIn = frame;
        while (____reader.SamplePosition > frame && leadIn > 0)
        {
            leadIn = Math.Max(0, leadIn - __instance.Frequency);
            ____reader.SamplePosition = leadIn;
        }

        Span<float> scratch = stackalloc float[1024];
        int channels = __instance.ChannelCount;
        while (____reader.SamplePosition < frame)
        {
            long prior = ____reader.SamplePosition;
            int frames = (int)Math.Min(scratch.Length / channels, frame - prior);
            if (____reader.ReadSamples(scratch[..(frames * channels)]) == 0 || ____reader.SamplePosition <= prior)
                break;
        }
        if (____reader.SamplePosition != frame)
            throw new IOException($"Could not seek to Vorbis frame {frame}.");

        return false;
    }

    private static bool ReadVorbis(OggVorbisSoundStream __instance, Span<byte> __0, VorbisReader ____reader, ref int __result)
    {
        if (NonSeekableVorbis.TryGetValue(__instance, out _))
            return true;

        Span<float> samples = MemoryMarshal.Cast<byte, float>(__0);
        int channels = __instance.ChannelCount;
        long remaining = Math.Max(0, ____reader.TotalSamples - ____reader.SamplePosition);
        int frames = (int)Math.Min(samples.Length / channels, remaining);
        __result = frames == 0 ? 0 : ____reader.ReadSamples(samples[..(frames * channels)]) * sizeof(float);
        return false;
    }
}
