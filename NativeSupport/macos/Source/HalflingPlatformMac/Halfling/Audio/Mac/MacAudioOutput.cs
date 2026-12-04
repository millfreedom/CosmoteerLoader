#nullable enable

using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using Halfling.Windows.Mac;

namespace Halfling.Audio.Mac;

internal sealed class MacAudioUnavailableException(string message) : Exception(message);

internal sealed unsafe class MacAudioOutput : IDisposable
{
    private const uint InitAudio = 0x10;
    private const ushort Float32LittleEndian = 0x8120;
    internal const int StereoChannels = 2;

    private readonly uint _device;
    private GCHandle _managerHandle;
    private int _disposed;
    internal int Channels { get; }
    internal int PeriodFrames { get; }
    internal bool IsStopped => Volatile.Read(ref _disposed) == 0 && SdlNative.SDL_IsAudioDeviceStopped(_device);

    internal MacAudioOutput(SdlAudioManager manager)
    {
        if (SdlNative.SDL_InitSubSystem(InitAudio) != 0)
            throw Error("initializing audio");

        try
        {
            _managerHandle = GCHandle.Alloc(manager);
            int preferred = SdlNative.SDL_GetDefaultOutputChannels();
            Channels = preferred is >= 1 and <= SdlChannelMatrix.MaxChannels ? preferred : StereoChannels;
            _device = OpenDevice(Channels, out var obtained);
            if (_device == 0 && Channels != StereoChannels)
            {
                Channels = StereoChannels;
                _device = OpenDevice(Channels, out obtained);
            }
            if (_device == 0)
                throw Error("opening the output device");
            PeriodFrames = obtained.Samples;
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    // SDL opens paused. The manager starts callbacks after its mix state is initialized.
    internal void Start() => SdlNative.SDL_PauseAudioDevice(_device, 0);

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;
        // Closing the device waits for in-flight SDL callbacks before releasing their context.
        if (_device != 0)
            SdlNative.SDL_CloseAudioDevice(_device);
        if (_managerHandle.IsAllocated)
            _managerHandle.Free();
        SdlNative.SDL_QuitSubSystem(InitAudio);
    }

    private uint OpenDevice(int channels, out SdlNative.AudioSpec obtained)
    {
        var desired = new SdlNative.AudioSpec
        {
            Frequency = SdlAudioManager.SampleRate,
            Format = Float32LittleEndian,
            Channels = (byte)channels,
            Samples = SdlAudioManager.BlockFrames,
            Callback = (nint)(delegate* unmanaged[Cdecl]<nint, byte*, int, void>)&Render,
            UserData = GCHandle.ToIntPtr(_managerHandle),
        };
        uint device = SdlNative.SDL_OpenAudioDevice(0, 0, in desired, out obtained, 0);
        if (device != 0 && (obtained.Frequency != desired.Frequency || obtained.Format != desired.Format ||
            obtained.Channels != desired.Channels || obtained.Samples == 0))
        {
            SdlNative.SDL_CloseAudioDevice(device);
            return 0;
        }
        return device;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Render(nint context, byte* buffer, int length)
    {
        if (buffer == null || length <= 0)
            return;
        SdlAudioManager? manager = null;
        try
        {
            manager = (SdlAudioManager)GCHandle.FromIntPtr(context).Target!;
            if (length % sizeof(float) != 0)
                throw new InvalidOperationException("SDL returned an unaligned audio buffer.");
            manager.Render(new Span<float>(buffer, length / sizeof(float)));
        }
        catch (Exception error)
        {
            new Span<byte>(buffer, length).Clear();
            manager?.ReportOutputFailure(error);
        }
    }

    private static MacAudioUnavailableException Error(string operation) =>
        new($"Error {operation}: {SdlNative.Error}");
}
