using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using Halfling.Platforms.Mac;
using Silk.NET.Core.Contexts;
using Silk.NET.Maths;
using Sdl = Silk.NET.SDL.Sdl;
using Sdl2 = Silk.NET.SDL;

namespace Halfling.Windows.Mac;

internal static unsafe partial class SdlNative
{
	private static delegate* unmanaged[Cdecl]<void> s_refreshCocoaDisplays;
	private static delegate* unmanaged[Cdecl]<nint, int*, int*, int> s_getCocoaDisplayModePixels;
	private static readonly Sdl Api = LoadApi();

	private static Sdl LoadApi()
	{
		if (sizeof(Event) != sizeof(Sdl2.Event) || sizeof(AudioSpec) != sizeof(Sdl2.AudioSpec))
			throw new InvalidOperationException("The SDL event or audio binding does not match the expected ABI.");

		// Use one SDL image for the event pump, rendering, input, and the audio worker.
		string homebrewDirectory = RuntimeInformation.ProcessArchitecture == Architecture.Arm64
			? "/opt/homebrew/lib"
			: "/usr/local/lib";
		foreach (string directory in new[] { MacAssetPaths.RuntimeDirectory, homebrewDirectory })
		{
			if (DefaultNativeContext.TryCreate(Path.Combine(directory, Library), out var context))
			{
				if (context.TryGetProcAddress("SDL_CosmoteerRefreshCocoaDisplays", out nint refresh))
					s_refreshCocoaDisplays = (delegate* unmanaged[Cdecl]<void>)refresh;
				if (context.TryGetProcAddress("SDL_CosmoteerGetCocoaDisplayModePixels", out nint modePixels))
					s_getCocoaDisplayModePixels = (delegate* unmanaged[Cdecl]<nint, int*, int*, int>)modePixels;
				var sdl = new Sdl(context);
				sdl.SetMainReady();
				return sdl;
			}
		}

		var bundled = Sdl.GetApi();
		bundled.SetMainReady();
		return bundled;
	}

	internal static string Error => Api.GetErrorS() ?? "Unknown SDL error";
	internal static void SDL_RefreshCocoaDisplays()
	{
		if (s_refreshCocoaDisplays != null)
			s_refreshCocoaDisplays();
	}

	internal static bool HasCocoaDisplayModePixels => s_getCocoaDisplayModePixels != null;

	internal static bool SDL_TryGetCocoaDisplayModePixels(nint driverData, out int width, out int height)
	{
		width = height = 0;
		fixed (int* x = &width, y = &height)
			return s_getCocoaDisplayModePixels != null && s_getCocoaDisplayModePixels(driverData, x, y) == 0;
	}

	internal static void SDL_EnableExtendedTextEditing() => Api.SetHint("SDL_IME_SUPPORT_EXTENDED_TEXT", "1");
	internal static void SDL_SetupWindowedFullscreen() => Api.SetHint("SDL_VIDEO_MAC_FULLSCREEN_SPACES", "0");
	internal static int SDL_InitSubSystem(uint flags) => Api.InitSubSystem(flags);
	internal static void SDL_QuitSubSystem(uint flags) => Api.QuitSubSystem(flags);
	internal static nint SDL_CreateWindow(string title, int x, int y, int width, int height, uint flags) =>
		(nint)Api.CreateWindow(title, x, y, width, height, flags);
	internal static void SDL_DestroyWindow(nint window) => Api.DestroyWindow((Sdl2.Window*)window);
	internal static void SDL_ShowWindow(nint window) => Api.ShowWindow((Sdl2.Window*)window);
	internal static void SDL_HideWindow(nint window) => Api.HideWindow((Sdl2.Window*)window);
	internal static uint SDL_GetWindowID(nint window) => Api.GetWindowID((Sdl2.Window*)window);
	internal static int SDL_GetWindowDisplayIndex(nint window) => Api.GetWindowDisplayIndex((Sdl2.Window*)window);
	internal static uint SDL_GetWindowFlags(nint window) => Api.GetWindowFlags((Sdl2.Window*)window);
	internal static void SDL_GetWindowSize(nint window, out int width, out int height)
	{
		width = height = 0;
		Api.GetWindowSize((Sdl2.Window*)window, ref width, ref height);
	}
	internal static void SDL_SetWindowSize(nint window, int width, int height) =>
		Api.SetWindowSize((Sdl2.Window*)window, width, height);
	internal static void SDL_GetWindowPosition(nint window, out int x, out int y)
	{
		x = y = 0;
		Api.GetWindowPosition((Sdl2.Window*)window, ref x, ref y);
	}
	internal static void SDL_SetWindowPosition(nint window, int x, int y) =>
		Api.SetWindowPosition((Sdl2.Window*)window, x, y);
	internal static nint SDL_GetWindowTitle(nint window) => (nint)Api.GetWindowTitle((Sdl2.Window*)window);
	internal static void SDL_SetWindowTitle(nint window, string title) => Api.SetWindowTitle((Sdl2.Window*)window, title);
	internal static void SDL_SetWindowIcon(nint window, nint surface) =>
		Api.SetWindowIcon((Sdl2.Window*)window, (Sdl2.Surface*)surface);

	internal static void SDL_SetWindowMinimumSize(nint window, int width, int height) =>
		Api.SetWindowMinimumSize((Sdl2.Window*)window, width, height);
	internal static void SDL_SetWindowMaximumSize(nint window, int width, int height) =>
		Api.SetWindowMaximumSize((Sdl2.Window*)window, width, height);
	internal static void SDL_SetWindowResizable(nint window, int resizable) =>
		Api.SetWindowResizable((Sdl2.Window*)window, (Sdl2.SdlBool)resizable);
	internal static int SDL_SetWindowFullscreen(nint window, uint flags) => Api.SetWindowFullscreen((Sdl2.Window*)window, flags);
	internal static int SDL_SetWindowDisplayMode(nint window, in DisplayMode mode)
	{
		var native = Unsafe.BitCast<DisplayMode, Sdl2.DisplayMode>(mode);
		return Api.SetWindowDisplayMode((Sdl2.Window*)window, &native);
	}
	internal static void SDL_MinimizeWindow(nint window) => Api.MinimizeWindow((Sdl2.Window*)window);
	internal static void SDL_MaximizeWindow(nint window) => Api.MaximizeWindow((Sdl2.Window*)window);
	internal static void SDL_RestoreWindow(nint window) => Api.RestoreWindow((Sdl2.Window*)window);
	internal static int SDL_GetNumVideoDisplays() => Api.GetNumVideoDisplays();
	internal static nint SDL_GetDisplayName(int index) => (nint)Api.GetDisplayName(index);
	internal static int SDL_GetDisplayBounds(int index, out Rect bounds)
	{
		Rectangle<int> native = default;
		int result = Api.GetDisplayBounds(index, &native);
		bounds = new Rect { X = native.Origin.X, Y = native.Origin.Y, Width = native.Size.X, Height = native.Size.Y };
		return result;
	}
	internal static int SDL_GetDisplayUsableBounds(int index, out Rect bounds)
	{
		Rectangle<int> native = default;
		int result = Api.GetDisplayUsableBounds(index, &native);
		bounds = new Rect { X = native.Origin.X, Y = native.Origin.Y, Width = native.Size.X, Height = native.Size.Y };
		return result;
	}
	internal static int SDL_GetNumDisplayModes(int index) => Api.GetNumDisplayModes(index);
	internal static int SDL_GetDisplayMode(int index, int modeIndex, out DisplayMode mode)
	{
		Sdl2.DisplayMode native = default;
		int result = Api.GetDisplayMode(index, modeIndex, &native);
		mode = Unsafe.BitCast<Sdl2.DisplayMode, DisplayMode>(native);
		return result;
	}
	internal static int SDL_GetDesktopDisplayMode(int index, out DisplayMode mode)
	{
		Sdl2.DisplayMode native = default;
		int result = Api.GetDesktopDisplayMode(index, &native);
		mode = Unsafe.BitCast<Sdl2.DisplayMode, DisplayMode>(native);
		return result;
	}
	internal static int SDL_FlashWindow(nint window, int operation) =>
		Api.FlashWindow((Sdl2.Window*)window, (Sdl2.FlashOperation)operation);
	internal static nint SDL_Metal_CreateView(nint window) => (nint)Api.MetalCreateView((Sdl2.Window*)window);
	internal static nint SDL_Metal_GetLayer(nint view) => (nint)Api.MetalGetLayer((void*)view);
	internal static void SDL_Metal_GetDrawableSize(nint window, out int width, out int height)
	{
		width = height = 0;
		Api.MetalGetDrawableSize((Sdl2.Window*)window, ref width, ref height);
	}
	internal static void SDL_Metal_DestroyView(nint view) => Api.MetalDestroyView((void*)view);
	internal static uint SDL_RegisterEvents(int count) => Api.RegisterEvents(count);
	internal static int SDL_PushEvent(Event ev)
	{
		Sdl2.Event native = Unsafe.BitCast<Event, Sdl2.Event>(ev);
		return Api.PushEvent(&native);
	}
	internal static int SDL_PollEvent(out Event ev)
	{
		Sdl2.Event native = default;
		int result = Api.PollEvent(&native);
		ev = Unsafe.BitCast<Sdl2.Event, Event>(native);
		return result;
	}
	internal sealed class WindowEventWatch : IDisposable
	{
		private readonly Sdl2.PfnEventFilter _callback;
		private readonly int _mainThread = Environment.CurrentManagedThreadId;
		private readonly uint _windowId;
		private readonly WindowEvent _kind;
		private readonly Action _onEvent;
		private ExceptionDispatchInfo _error;

		internal WindowEventWatch(uint windowId, WindowEvent kind, Action onEvent)
		{
			_windowId = windowId;
			_kind = kind;
			_onEvent = onEvent;
			_callback = new Sdl2.PfnEventFilter(Watch);
			Api.AddEventWatch(_callback, null);
		}

		private int Watch(void* data, Sdl2.Event* ev)
		{
			if (Environment.CurrentManagedThreadId != _mainThread || _error != null)
				return 1;
			Event* windowEvent = (Event*)ev;
			if (windowEvent->Type == Window && windowEvent->WindowKind == _kind && windowEvent->WindowId == _windowId)
			{
				try { _onEvent(); }
				catch (Exception error) { _error = ExceptionDispatchInfo.Capture(error); }
			}
			return 1;
		}

		internal void ThrowCallbackError() => _error?.Throw();

		public void Dispose()
		{
			Api.DelEventWatch(_callback, null);
			_callback.Dispose();
		}
	}
	internal static nint SDL_GetMouseFocus() => (nint)Api.GetMouseFocus();
	internal static void SDL_WarpMouseInWindow(nint window, int x, int y) =>
		Api.WarpMouseInWindow((Sdl2.Window*)window, x, y);
	internal static void SDL_SetWindowMouseGrab(nint window, int grabbed) =>
		Api.SetWindowMouseGrab((Sdl2.Window*)window, (Sdl2.SdlBool)grabbed);
	internal static int SDL_SetWindowMouseRect(nint window, Rect* rect)
	{
		if (rect == null)
			return Api.SetWindowMouseRect((Sdl2.Window*)window, (Rectangle<int>*)null);
		var native = new Rectangle<int>(rect->X, rect->Y, rect->Width, rect->Height);
		return Api.SetWindowMouseRect((Sdl2.Window*)window, &native);
	}
	internal static int SDL_GetModState() => (int)Api.GetModState();
	internal static void SDL_StartTextInput() => Api.StartTextInput();
	internal static void SDL_StopTextInput() => Api.StopTextInput();
	internal static void SDL_FlushTextInput(uint windowId)
	{
		using Sdl2.PfnEventFilter filter = new(DiscardWindowText);
		Api.FilterEvents(filter, &windowId);

		static int DiscardWindowText(void* data, Sdl2.Event* native)
		{
			Event* pending = (Event*)native;
			if (pending->Type is not (TextInput or TextEditing or TextEditingExtended) || pending->WindowId != *(uint*)data)
				return 1;
			if (pending->Type == TextEditingExtended) SDL_free(pending->ExtendedText);
			return 0;
		}
	}
	internal static void FreeEventPayload(in Event ev)
	{
		if (ev.Type is DropFile or DropText) SDL_free(ev.DropPath);
		else if (ev.Type == TextEditingExtended) SDL_free(ev.ExtendedText);
	}
	internal static void DiscardQueuedEventPayloads()
	{
		using Sdl2.PfnEventFilter filter = new(DiscardPayload);
		Api.FilterEvents(filter, null);

		static int DiscardPayload(void* data, Sdl2.Event* native)
		{
			Event* pending = (Event*)native;
			if (pending->Type is not (DropFile or DropText or TextEditingExtended)) return 1;
			FreeEventPayload(in *pending);
			return 0;
		}
	}
	internal static void SDL_SetTextInputRect(in Rect rect)
	{
		var native = new Rectangle<int>(rect.X, rect.Y, rect.Width, rect.Height);
		Api.SetTextInputRect(&native);
	}
	internal static int SDL_GetKeyFromScancode(int scancode) => Api.GetKeyFromScancode((Sdl2.Scancode)scancode);
	internal static nint SDL_GetKeyName(int key) => (nint)Api.GetKeyName(key);
	internal static nint SDL_CreateSystemCursor(SystemCursor id) => (nint)Api.CreateSystemCursor((Sdl2.SystemCursor)id);
	internal static nint SDL_CreateColorCursor(nint surface, int hotX, int hotY) =>
		(nint)Api.CreateColorCursor((Sdl2.Surface*)surface, hotX, hotY);
	internal static nint SDL_CreateRGBSurfaceFrom(nint pixels, int width, int height, int depth, int pitch,
		uint red, uint green, uint blue, uint alpha) =>
		(nint)Api.CreateRGBSurfaceFrom((void*)pixels, width, height, depth, pitch, red, green, blue, alpha);
	internal static void SDL_FreeSurface(nint surface) => Api.FreeSurface((Sdl2.Surface*)surface);
	internal static void SDL_SetCursor(nint cursor) => Api.SetCursor((Sdl2.Cursor*)cursor);
	internal static nint SDL_GetCursor() => (nint)Api.GetCursor();
	internal static nint SDL_GetDefaultCursor() => (nint)Api.GetDefaultCursor();
	internal static void SDL_FreeCursor(nint cursor) => Api.FreeCursor((Sdl2.Cursor*)cursor);
	internal static int SDL_ShowCursor(int toggle) => Api.ShowCursor(toggle);
	internal static void SDL_free(nint data) => Api.Free((void*)data);

	internal static int SDL_GetDefaultOutputChannels()
	{
		Sdl2.AudioSpec preferred = default;
		return Api.GetDefaultAudioInfo((byte**)null, &preferred, 0) == 0 ? preferred.Channels : 0;
	}

	internal static void SDL_ConvertAudioChannels(ReadOnlySpan<float> source, int sourceChannels,
		Span<float> destination, int destinationChannels, int sampleRate)
	{
		const ushort float32LittleEndian = 0x8120;
		Sdl2.AudioStream* stream = Api.NewAudioStream(float32LittleEndian, (byte)sourceChannels, sampleRate,
			float32LittleEndian, (byte)destinationChannels, sampleRate);
		if (stream == null)
			throw new InvalidOperationException($"Creating the SDL channel converter failed. {Error}");
		try
		{
			fixed (float* input = source, output = destination)
			{
				Check(Api.AudioStreamPut(stream, input, source.Length * sizeof(float)), "Queue SDL channel conversion");
				Check(Api.AudioStreamFlush(stream), "Flush SDL channel conversion");
				int bytes = Api.AudioStreamGet(stream, output, destination.Length * sizeof(float));
				Check(bytes, "Read SDL channel conversion");
				if (bytes != destination.Length * sizeof(float) || Api.AudioStreamAvailable(stream) != 0)
					throw new InvalidOperationException("SDL channel conversion returned the wrong number of samples.");
			}
		}
		finally
		{
			Api.FreeAudioStream(stream);
		}
	}

	internal static uint SDL_OpenAudioDevice(nint device, int capture, in AudioSpec desired,
		out AudioSpec obtained, int allowedChanges)
	{
		var native = Unsafe.BitCast<AudioSpec, Sdl2.AudioSpec>(desired);
		Sdl2.AudioSpec actual = default;
		uint id = Api.OpenAudioDevice((byte*)device, capture, &native, &actual, allowedChanges);
		obtained = Unsafe.BitCast<Sdl2.AudioSpec, AudioSpec>(actual);
		return id;
	}
	internal static void SDL_PauseAudioDevice(uint device, int pause) => Api.PauseAudioDevice(device, pause);
	internal static void SDL_CloseAudioDevice(uint device) => Api.CloseAudioDevice(device);
	internal static bool SDL_IsAudioDeviceStopped(uint device) => Api.GetAudioDeviceStatus(device) == Sdl2.AudioStatus.Stopped;
	internal static int SDL_ShowSimpleMessageBox(uint flags, string title, string message, nint window) =>
		Api.ShowSimpleMessageBox(flags, title, message, (Sdl2.Window*)window);
}
