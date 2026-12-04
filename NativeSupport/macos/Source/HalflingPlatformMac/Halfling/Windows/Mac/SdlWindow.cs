using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Input.Mac;

namespace Halfling.Windows.Mac;

internal sealed class SdlWindow : Window
{
	// SDL's macOS video event queue is shared by all windows on the AppKit thread.
	private static SdlWindow[] s_windows = [];

	private readonly SdlCursorManager _cursors;
	private readonly uint _windowId;
	private readonly bool _highDpi;
	private readonly List<string> _dropText = new();
	private SdlInputManager[] _inputManagers = [];
	private CocoaWindow _cocoa;
	private SdlNative.WindowEventWatch _focusWatch;
	private nint _metalView;
	private bool _closeRequested;
	private bool _wasMinimized;
	private WindowMode _windowMode;
	private bool _windowedMaximized;
	private IntVector2 _windowedSize;
	private IntVector2 _windowedLocation;
	private bool _windowedSizePending;
	private bool _windowedLocationPending;
	private IntVector2 _logicalSize;
	private IntVector2 _drawableSize;
	private IntRect? _mouseConfinement;
	private IntVector2 _minimum;
	private IntVector2 _maximum;
	private ScreenMode _fullScreenMode;
	private AntialiasMode _antialiasMode;
	private VSyncMode _vsync;
	private int _monitorIndex;
	private int _adapterIndex;

	internal nint Handle { get; private set; }
	internal uint Id => _windowId;
	internal nint MetalLayer { get; private set; }
	internal int RequestedAdapterIndex { get; }
	internal bool GraphicsDebug { get; }
	internal bool AutoHighPerfGpu { get; }
	internal string FeatureLevel { get; }
	internal bool IsVisible => !IsClosed && !IsMinimized && _cocoa.IsVisible;
	internal bool IsInLiveResize => _cocoa.IsInLiveResize;
	internal event Action<bool> FrameEnded;
	internal event Action PresentationSurfaceChanging;
	internal static uint PlainTextEvent { get; private set; }
	internal static uint RawMouseMotionEvent { get; private set; }

	internal void RegisterInputManager(SdlInputManager input)
	{
		if (PlainTextEvent == 0)
		{
			uint type = SdlNative.SDL_RegisterEvents(2);
			if (type == uint.MaxValue)
				throw new InvalidOperationException("Cannot reserve the SDL events for AppKit input.");
			PlainTextEvent = type;
			RawMouseMotionEvent = type + 1;
		}
		_inputManagers = [.._inputManagers, input];
	}

	internal void UnregisterInputManager(SdlInputManager input) =>
		_inputManagers = Array.FindAll(_inputManagers, registered => !ReferenceEquals(registered, input));

	internal SdlWindow(WindowMode windowMode, IntVector2 windowedLocation, IntVector2 windowedSize, ScreenMode fullScreenMode,
		bool maximized, VSyncMode vSync, AntialiasMode antialiasMode, int adapterIndex, int monitorIndex, string caption,
		string iconFile, bool ignoreDisplayDpi, bool gfxDebug, bool autoHighPerfGpu, string featureLevel)
	{
		ValidateModes(windowMode, vSync, antialiasMode == 0 ? AntialiasMode.None : antialiasMode);
		RequestedAdapterIndex = _adapterIndex = adapterIndex;
		GraphicsDebug = gfxDebug;
		AutoHighPerfGpu = autoHighPerfGpu;
		FeatureLevel = featureLevel;
		_highDpi = !ignoreDisplayDpi;
		SdlNative.SDL_SetupWindowedFullscreen();
		SdlNative.Check(SdlNative.SDL_InitSubSystem(SdlNative.InitVideo), "Initializing SDL video");
		try
		{
			_monitorIndex = Math.Max(0, ResolveMonitorIndex(monitorIndex));
			_windowedLocation = windowedLocation;
			_windowedSize = (windowedSize.X > 0 && windowedSize.Y > 0) ? windowedSize : new IntVector2(1280, 720);
			_logicalSize = _drawableSize = _windowedSize;
			_fullScreenMode = fullScreenMode;
			_antialiasMode = antialiasMode == 0 ? AntialiasMode.None : antialiasMode;
			_vsync = vSync;
			uint flags = SdlNative.Hidden | SdlNative.Metal | SdlNative.Resizable;
			if (_highDpi)
			{
				flags |= SdlNative.AllowHighDpi;
			}
			int centered = SdlNative.CenteredDisplay | _monitorIndex;
			Handle = SdlNative.SDL_CreateWindow(caption ?? string.Empty,
				windowedLocation == IntVector2.Zero ? centered : windowedLocation.X,
				windowedLocation == IntVector2.Zero ? centered : windowedLocation.Y,
				_windowedSize.X, _windowedSize.Y, flags);
			if (Handle == 0)
			{
				throw new InvalidOperationException("Unable to create SDL Metal window: " + SdlNative.Error);
			}
			_windowMode = WindowMode.ResizableWindow;
			_windowId = SdlNative.SDL_GetWindowID(Handle);
			if (windowedLocation == IntVector2.Zero)
				_windowedLocation = ReadLocation();
			_metalView = SdlNative.SDL_Metal_CreateView(Handle);
			if (_metalView == 0 || (MetalLayer = SdlNative.SDL_Metal_GetLayer(_metalView)) == 0)
			{
				throw new InvalidOperationException("Unable to attach Metal layer: " + SdlNative.Error);
			}
			_cocoa = new CocoaWindow(_metalView, OnNativeDragEnter, InvokeDragOver, InvokeDragDrop, InvokeDragLeave,
				QueuePlainText, QueueRawMouseMotion);
			RestoreWindowedPlacement();
			_cursors = new SdlCursorManager(this);
			if (!string.IsNullOrEmpty(iconFile) && File.Exists(iconFile))
			{
				using TextureData icon = TextureData.LoadFrom(iconFile);
				SdlCursorManager.UseSurface(icon, surface => SdlNative.SDL_SetWindowIcon(Handle, surface));
			}
			SdlNative.SDL_ShowWindow(Handle);
			WindowMode = windowMode;
			IsMaximized = maximized;
			_drawableSize = Size;
			AfterWindowCreated();
			_focusWatch = new SdlNative.WindowEventWatch(_windowId, SdlNative.WindowEvent.FocusGained, NotifyNativeFocus);
			s_windows = [..s_windows, this];
		}
		catch
		{
			DestroyWindow();
			throw;
		}
	}

	private bool IsWindowed => _windowMode is WindowMode.FixedWindow or WindowMode.ResizableWindow;
	public override bool IsClosed => _closeRequested || Handle == 0;
	public override bool IsFocused => Handle != 0 && (SdlNative.SDL_GetWindowFlags(Handle) & SdlNative.InputFocus) != 0;
	public override int AdapterIndex => _adapterIndex;
	public override CursorManager Cursors => _cursors;
	internal void SetAdapterIndex(int adapterIndex) => _adapterIndex = adapterIndex;

	public override string Caption
	{
		get => Marshal.PtrToStringUTF8(SdlNative.SDL_GetWindowTitle(Handle));
		set => SdlNative.SDL_SetWindowTitle(Handle, value ?? string.Empty);
	}

	public override IntVector2 WindowedSize
	{
		get => IsWindowed && !IsMinimized && !IsMaximized ? LogicalSize : _windowedSize;
		set
		{
			ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value.X);
			ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value.Y);
			_windowedSize = value;
			if (!IsWindowed) return;
			_windowedSizePending = IsMinimized || IsMaximized;
			if (!_windowedSizePending)
				SdlNative.SDL_SetWindowSize(Handle, value.X, value.Y);
		}
	}

	public override IntVector2 WindowedLocation
	{
		get => IsWindowed && !IsMinimized && !IsMaximized ? ReadLocation() : _windowedLocation;
		set
		{
			_windowedLocation = value;
			if (!IsWindowed) return;
			_windowedLocationPending = IsMinimized || IsMaximized;
			if (!_windowedLocationPending)
				SdlNative.SDL_SetWindowPosition(Handle, value.X, value.Y);
		}
	}

	internal IntVector2 LogicalSize
	{
		get
		{
			if (Handle != 0)
			{
				SdlNative.SDL_GetWindowSize(Handle, out int width, out int height);
				if (width > 0 && height > 0) _logicalSize = new IntVector2(width, height);
			}
			return _logicalSize;
		}
	}

	internal IntVector2 ToDrawableCoordinates(IntVector2 point) => ScaleCoordinates(point, LogicalSize, Size);
	internal IntVector2 ToLogicalCoordinates(IntVector2 point) => ScaleCoordinates(point, Size, LogicalSize);
	internal IntVector2 ReadMouseLocation() => _cocoa.ReadMouseLocation(LogicalSize.Y);

	internal void SetMouseConfinement(IntRect? area)
	{
		if (Handle == 0 || _mouseConfinement == area) return;
		ApplyMouseConfinement(area, Size);
		_mouseConfinement = area;
	}

	private unsafe void ApplyMouseConfinement(IntRect? confinement, IntVector2 drawable)
	{
		if (confinement is not IntRect area)
		{
			// SDL confines a focused grabbed window to the full client area when no rectangle is set.
			SdlNative.SDL_SetWindowMouseGrab(Handle, _windowMode == WindowMode.ExclusiveFullScreen ? 1 : 0);
			SdlNative.Check(SdlNative.SDL_SetWindowMouseRect(Handle, null), "Clearing custom mouse confinement");
			return;
		}

		IntVector2 bounds = LogicalSize;
		int left = Math.Clamp(area.X, 0, drawable.X - 1);
		int top = Math.Clamp(area.Y, 0, drawable.Y - 1);
		int right = (int)Math.Clamp((long)area.X + area.Width, left + 1, drawable.X);
		int bottom = (int)Math.Clamp((long)area.Y + area.Height, top + 1, drawable.Y);
		IntVector2 origin = ScaleCoordinates(new IntVector2(left, top), drawable, bounds);
		IntVector2 end = ScaleCoordinates(new IntVector2(right, bottom), drawable, bounds);
		int x = Math.Clamp(origin.X, 0, bounds.X - 1);
		int y = Math.Clamp(origin.Y, 0, bounds.Y - 1);
		SdlNative.Rect rect = new()
		{
			X = x,
			Y = y,
			Width = Math.Clamp(end.X - x, 1, bounds.X - x),
			Height = Math.Clamp(end.Y - y, 1, bounds.Y - y)
		};
		SdlNative.Check(SdlNative.SDL_SetWindowMouseRect(Handle, &rect), "Confining the mouse");
		SdlNative.SDL_SetWindowMouseGrab(Handle, 1);
	}

	internal static IntVector2 ScaleCoordinates(IntVector2 point, IntVector2 source, IntVector2 destination) => new(
		(int)Math.Round((double)point.X * destination.X / source.X), (int)Math.Round((double)point.Y * destination.Y / source.Y));

	public override IntVector2 Size
	{
		get
		{
			if (Handle == 0 || IsMinimized)
			{
				return _drawableSize;
			}
			SdlNative.SDL_Metal_GetDrawableSize(Handle, out int width, out int height);
			return (width > 0 && height > 0) ? new IntVector2(width, height) : _drawableSize;
		}
		set
		{
			ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value.X);
			ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value.Y);
			if (IsWindowed)
			{
				IntVector2 logical = ToLogicalCoordinates(value);
				if (IsMaximized) IsMaximized = false;
				WindowedSize = new IntVector2(Math.Max(1, logical.X), Math.Max(1, logical.Y));
			}
			else if (_windowMode == WindowMode.ExclusiveFullScreen)
			{
				FullScreenMode = new ScreenMode(value, _fullScreenMode.RefreshRate);
			}
			else if (value != Size)
			{
				throw new InvalidOperationException("Cannot resize a borderless fullscreen window.");
			}
		}
	}

	public override WindowMode WindowMode
	{
		get => _windowMode;
		set => ApplyDisplaySettings(value, _monitorIndex, _fullScreenMode, _vsync);
	}

	public override ScreenMode FullScreenMode
	{
		get => _fullScreenMode;
		set => ApplyDisplaySettings(_windowMode, _monitorIndex, value, _vsync);
	}

	public override int MonitorIndex
	{
		get => _monitorIndex;
		set => ApplyDisplaySettings(_windowMode, value, _fullScreenMode, _vsync);
	}

	public override void ApplyDisplaySettings(WindowMode mode, int monitorIndex, ScreenMode fullScreenMode, VSyncMode vsync)
	{
		ValidateModes(mode, vsync, _antialiasMode);
		monitorIndex = ResolveMonitorIndex(monitorIndex);
		if (mode != _windowMode || monitorIndex != _monitorIndex || fullScreenMode != _fullScreenMode)
			PresentationSurfaceChanging?.Invoke();
		if (mode != _windowMode || (!IsWindowed && monitorIndex != _monitorIndex))
		{
			ApplyWindowMode(mode, monitorIndex, fullScreenMode, vsync);
			return;
		}

		bool notify = vsync != _vsync;
		if (mode == WindowMode.ExclusiveFullScreen && fullScreenMode != _fullScreenMode)
		{
			if (!TrySetExclusiveDisplayMode(monitorIndex, fullScreenMode, out ScreenMode actual))
			{
				ApplyWindowMode(WindowMode.BorderlessFullScreen, monitorIndex, fullScreenMode, vsync);
				return;
			}
			fullScreenMode = actual;
			notify = true;
		}

		_monitorIndex = monitorIndex;
		_fullScreenMode = fullScreenMode;
		_vsync = vsync;
		if (notify) NotifyResize(force: true);
	}

	public override AntialiasMode AntialiasMode
	{
		get => _antialiasMode;
		set
		{
			ValidateModes(_windowMode, _vsync, value);
			if (value != _antialiasMode)
			{
				_antialiasMode = value;
				NotifyResize(force: true);
			}
		}
	}

	public override VSyncMode VSync
	{
		get => _vsync;
		set
		{
			ValidateModes(_windowMode, value, _antialiasMode);
			if (value != _vsync)
			{
				_vsync = value;
				NotifyResize(force: true);
			}
		}
	}

	public override bool IsMinimized
	{
		get => Handle != 0 && (SdlNative.SDL_GetWindowFlags(Handle) & SdlNative.Minimized) != 0;
		set
		{
			if (value) SdlNative.SDL_MinimizeWindow(Handle);
			else SdlNative.SDL_RestoreWindow(Handle);
		}
	}

	public override bool IsMaximized
	{
		get => IsWindowed ? Handle != 0 && (SdlNative.SDL_GetWindowFlags(Handle) & SdlNative.Maximized) != 0 : _windowedMaximized;
		set
		{
			if (!IsWindowed) _windowedMaximized = value;
			else if (value) SdlNative.SDL_MaximizeWindow(Handle);
			else if (!IsMinimized && IsMaximized) SdlNative.SDL_RestoreWindow(Handle);
		}
	}

	public override IntVector2 MinWholeWindowSize
	{
		get => _minimum;
		set
		{
			_minimum = value;
			ApplyWindowSizeLimits();
		}
	}

	public override IntVector2 MaxWholeWindowSize
	{
		get => _maximum;
		set
		{
			_maximum = value;
			ApplyWindowSizeLimits();
		}
	}

	public override MonitorInfo[] GetAvailableMonitors()
	{
		int count = SdlNative.SDL_GetNumVideoDisplays();
		SdlNative.Check(count, "Listing displays");
		List<MonitorInfo> monitors = new(count);
		for (int i = 0; i < count; i++)
		{
			if (IsMonitorAvailable(i, count))
				monitors.Add(new MonitorInfo(i, Marshal.PtrToStringUTF8(SdlNative.SDL_GetDisplayName(i)) ?? "Display " + (i + 1)));
		}
		return monitors.ToArray();
	}

	public override ScreenMode[] GetMonitorScreenModes(int monitorIndex)
	{
		ValidateMonitor(monitorIndex);
		var (desktop, available) = CocoaDisplayModes.Read(monitorIndex, _highDpi);
		SortedSet<ScreenMode> modes = new() { desktop.ScreenMode };
		foreach (var mode in available)
			modes.Add(mode.ScreenMode);
		return new List<ScreenMode>(modes).ToArray();
	}

	public override IntRect GetMonitorDesktopBounds(int monitorIndex)
	{
		ValidateMonitor(monitorIndex);
		SdlNative.Check(SdlNative.SDL_GetDisplayBounds(monitorIndex, out var bounds), "Reading display bounds");
		return new IntRect(bounds.X, bounds.Y, bounds.Width, bounds.Height);
	}

	public override IntVector2 GetMonitorDesktopResolution(int monitorIndex)
	{
		ValidateMonitor(monitorIndex);
		return CocoaDisplayModes.ReadDesktopResolution(monitorIndex, _highDpi);
	}

	public override void FlashNotif()
	{
		if (Handle != 0) SdlNative.SDL_FlashWindow(Handle, SdlNative.FlashUntilFocused);
	}

	public override string GetDebugText() =>
		$"SDL2 Metal window, {Size.X}x{Size.Y}, {WindowMode}, display {MonitorIndex}, adapter {AdapterIndex}, {AntialiasMode}, VSync {VSync}";

	public override void RunGameLoop(string[] args, IEnumerable<ApplicationMainIterationResult> iterator)
	{
		ArgumentNullException.ThrowIfNull(iterator);
		using IEnumerator<ApplicationMainIterationResult> frames = iterator.GetEnumerator();
		bool advancing = false;
		bool hasFrames = true;
		using SdlNative.WindowEventWatch watch = new(_windowId, SdlNative.WindowEvent.Exposed, RenderDuringLiveResize);
		base.RunGameLoop(args, PresentFrames());

		IEnumerable<ApplicationMainIterationResult> PresentFrames()
		{
			HandleEvents();
			while (true)
			{
				watch.ThrowCallbackError();
				if (!AdvanceFrame(out var frame)) yield break;
				yield return frame;
			}
		}

		bool AdvanceFrame(out ApplicationMainIterationResult frame, bool liveResize = false)
		{
			frame = default;
			if (!hasFrames || IsClosed) return false;
			advancing = true;
			try
			{
				if (liveResize) NotifyResize();
				if (!(hasFrames = frames.MoveNext())) return false;
				_cursors.ApplyCurrentCursor();
				frame = frames.Current;
				FrameEnded?.Invoke(frame.DontPresent);
				return true;
			}
			finally
			{
				advancing = false;
			}
		}

		void RenderDuringLiveResize()
		{
			// AppKit's modal resize loop can hold SDL_PollEvent until the user releases the mouse.
			if (advancing || IsClosed || !_cocoa.IsInLiveResize) return;
			AdvanceFrame(out _, liveResize: true);
		}
	}

	protected override void HandleEvents()
	{
		// SDL can pump Cocoa events inside a fullscreen operation while holding a display pointer.
		SdlNative.SDL_RefreshCocoaDisplays();
		while (s_windows.Length != 0 && SdlNative.SDL_PollEvent(out var ev) == 1)
			DispatchEvent(ev);
		SdlKeyboard.ApplyPendingTextInputStop();
		foreach (var window in s_windows)
		{
			window._focusWatch.ThrowCallbackError();
			window._cocoa.ThrowCallbackError();
			if (window.IsClosed) continue;
			if (window._windowedSizePending || window._windowedLocationPending)
				window.UpdateWindowedPlacement();
			window.UpdateMinimizedState(window.IsMinimized);
		}
	}

	private static void DispatchEvent(SdlNative.Event ev)
	{
		bool drop = ev.Type is SdlNative.DropBegin or SdlNative.DropFile or SdlNative.DropText or SdlNative.DropComplete;
		try
		{
			if (ev.Type == SdlNative.Quit)
			{
				foreach (var open in s_windows) open.RequestClose();
				return;
			}
			if (ev.Type == SdlNative.Display)
			{
				if (ev.DisplayKind == SdlNative.DisplayEvent.Disconnected)
				{
					foreach (var open in s_windows)
						if (!open.IsClosed) open.RecoverMonitorIndex();
				}
				return;
			}

			uint id = drop ? ev.DropWindowId : ev.WindowId;
			foreach (var window in s_windows)
			{
				if (window._windowId != id) continue;
				if (!window.IsClosed) window.DispatchWindowEvent(ev);
				break;
			}
		}
		finally
		{
			SdlNative.FreeEventPayload(in ev);
		}
	}

	private void DispatchWindowEvent(SdlNative.Event ev)
	{
		switch (ev.Type)
		{
			case SdlNative.Window: HandleWindowEvent(ev); break;
			case SdlNative.DropBegin: _dropText.Clear(); break;
			case SdlNative.DropFile:
			case SdlNative.DropText:
				if (ev.DropPath != 0 && Marshal.PtrToStringUTF8(ev.DropPath) is { } value)
					_dropText.Add(value);
				break;
			case SdlNative.DropComplete: CompleteDrop(); break;
			default: DispatchInput(ev); break;
		}
	}

	private void DispatchInput(SdlNative.Event ev)
	{
		foreach (SdlInputManager input in _inputManagers)
			input.HandleInput(ev);
	}

	private void QueueRawMouseMotion(float x, float y)
	{
		if (IsClosed || _inputManagers.Length == 0) return;
		// Keep AppKit motion in order with focus changes. SDL motion is the fallback if the queue is full.
		SdlNative.SDL_PushEvent(new SdlNative.Event
		{
			Type = RawMouseMotionEvent,
			WindowId = _windowId,
			RawMotionX = x,
			RawMotionY = y,
		});
	}

	private void NotifyNativeFocus()
	{
		foreach (SdlInputManager input in _inputManagers)
			input.PrepareNativeTextInput();
	}

	private void QueuePlainText(char character)
	{
		if (IsClosed || !Array.Exists(_inputManagers, static input => input.AcceptsPlainText)) return;
		// Queue the native character once and keep it ordered with SDL editing keys and focus changes.
		SdlNative.Check(SdlNative.SDL_PushEvent(new SdlNative.Event
		{
			Type = PlainTextEvent,
			WindowId = _windowId,
			UserCode = character,
		}), "Queueing AppKit keyboard text");
	}

	private void HandleWindowEvent(SdlNative.Event ev)
	{
		switch (ev.WindowKind)
		{
			case SdlNative.WindowEvent.Close: RequestClose(); break;
			case SdlNative.WindowEvent.FocusGained:
				_cursors.ApplyCurrentCursor();
				InvokeActivated();
				break;
			case SdlNative.WindowEvent.FocusLost:
				_cursors.ResetCursor();
				InvokeDeactivated();
				break;
			case SdlNative.WindowEvent.Minimized:
				UpdateMinimizedState(true);
				break;
			case SdlNative.WindowEvent.Restored:
				UpdateWindowedPlacement();
				UpdateMinimizedState(false);
				NotifyResize();
				break;
			case SdlNative.WindowEvent.Moved:
			case SdlNative.WindowEvent.Resized:
			case SdlNative.WindowEvent.SizeChanged:
			case SdlNative.WindowEvent.Maximized:
			case SdlNative.WindowEvent.DisplayChanged:
				UpdateWindowedPlacement();
				NotifyResize(force: ev.WindowKind == SdlNative.WindowEvent.DisplayChanged);
				break;
			case SdlNative.WindowEvent.Enter: _cursors.ApplyCurrentCursor(); break;
			case SdlNative.WindowEvent.Leave: _cursors.ResetCursor(); break;
		}
		if (!IsClosed) DispatchInput(ev);
	}

	private void UpdateMinimizedState(bool minimized)
	{
		if (minimized == _wasMinimized) return;
		_wasMinimized = minimized;
		if (minimized) InvokeMinimized();
		else InvokeRestored();
	}

	private void CompleteDrop()
	{
		if (_dropText.Count == 0) return;
		string text = string.Join(';', _dropText);
		_dropText.Clear();
		if (OnNativeDragEnter(text)) InvokeDragDrop(text);
	}

	private bool OnNativeDragEnter(string text)
	{
		InvokeDragEnter(text, out bool accept);
		return accept;
	}

	private void RequestClose()
	{
		if (!IsClosed && !InvokeClosing() && !IsClosed)
		{
			PresentationSurfaceChanging?.Invoke();
			_closeRequested = true;
			SdlKeyboard.ReleaseWindow(this);
			SdlNative.SDL_HideWindow(Handle);
			InvokeClosed();
		}
	}

	public override void Close()
	{
		if (Handle == 0) return;
		bool notify = !_closeRequested;
		_closeRequested = true;
		DestroyWindow();
		if (notify) InvokeClosed();
	}

	private void DestroyWindow()
	{
		PresentationSurfaceChanging?.Invoke();
		s_windows = Array.FindAll(s_windows, window => !ReferenceEquals(window, this));
		_focusWatch?.Dispose();
		SdlKeyboard.ReleaseWindow(this);
		if (s_windows.Length == 0) SdlKeyboard.ApplyPendingTextInputStop();
		_cursors?.Dispose();
		_cocoa?.Dispose();
		_inputManagers = [];
		if (_metalView != 0)
		{
			SdlNative.SDL_Metal_DestroyView(_metalView);
			_metalView = 0;
			MetalLayer = 0;
		}
		if (Handle != 0)
		{
			SdlNative.SDL_DestroyWindow(Handle);
			Handle = 0;
		}
		if (s_windows.Length == 0) SdlNative.DiscardQueuedEventPayloads();
		SdlNative.SDL_QuitSubSystem(SdlNative.InitVideo);
	}

	private void ApplyWindowMode(WindowMode mode, int monitorIndex, ScreenMode fullScreenMode, VSyncMode vsync)
	{
		bool wasWindowed = IsWindowed;
		if (!wasWindowed)
		{
			SdlNative.Check(SdlNative.SDL_SetWindowFullscreen(Handle, 0), "Leaving fullscreen");
		}
		if (mode is WindowMode.FixedWindow or WindowMode.ResizableWindow)
		{
			SdlNative.SDL_SetWindowResizable(Handle, mode == WindowMode.ResizableWindow ? 1 : 0);
			ApplyWindowSizeLimits();
			if (!wasWindowed)
			{
				RestoreWindowedPlacement();
				if (_windowedMaximized) SdlNative.SDL_MaximizeWindow(Handle);
			}
		}
		else
		{
			if (wasWindowed)
			{
				_windowedMaximized = IsMaximized;
				UpdateWindowedPlacement();
			}
			int centered = SdlNative.CenteredDisplay | monitorIndex;
			SdlNative.SDL_SetWindowPosition(Handle, centered, centered);
			if (mode == WindowMode.ExclusiveFullScreen &&
				TrySetExclusiveDisplayMode(monitorIndex, fullScreenMode, out ScreenMode actual) &&
				SdlNative.SDL_SetWindowFullscreen(Handle, SdlNative.Fullscreen) == 0)
			{
				fullScreenMode = actual;
			}
			else
			{
				SdlNative.Check(SdlNative.SDL_SetWindowFullscreen(Handle, SdlNative.FullscreenDesktop), "Entering borderless fullscreen");
				mode = WindowMode.BorderlessFullScreen;
			}
		}
		_windowMode = mode;
		_monitorIndex = monitorIndex;
		_fullScreenMode = fullScreenMode;
		_vsync = vsync;
		NotifyResize(force: true);
	}

	private bool TrySetExclusiveDisplayMode(int monitorIndex, ScreenMode requested, out ScreenMode actual)
	{
		var (desktop, available) = CocoaDisplayModes.Read(monitorIndex, _highDpi);
		var selected = CocoaDisplayModes.Select(requested, desktop, available);
		actual = selected.ScreenMode;
		return SdlNative.SDL_SetWindowDisplayMode(Handle, selected.SdlMode) == 0;
	}

	private void RecoverMonitorIndex()
	{
		int count = SdlNative.SDL_GetNumVideoDisplays();
		if (count <= 0) return;
		if (!IsMonitorAvailable(_monitorIndex, count))
			MonitorIndex = _monitorIndex;
		else if (!IsWindowed)
		{
			int display = SdlNative.SDL_GetWindowDisplayIndex(Handle);
			if (IsMonitorAvailable(display, count)) MonitorIndex = display;
		}
	}

	private void ApplyWindowSizeLimits()
	{
		var (_, borders) = _cocoa.ReadWindowBorders();
		var (minimum, maximum) = GetWindowContentLimits(borders);
		SdlNative.SDL_SetWindowMinimumSize(Handle, minimum.X, minimum.Y);
		SdlNative.SDL_SetWindowMaximumSize(Handle, maximum.X, maximum.Y);
	}

	private (IntVector2 Minimum, IntVector2 Maximum) GetWindowContentLimits(IntVector2 borders)
	{
		IntVector2 minimum = new(Math.Max(1, _minimum.X - borders.X), Math.Max(1, _minimum.Y - borders.Y));
		IntVector2 maximum = new(
			_maximum.X <= 0 ? int.MaxValue : Math.Max(minimum.X, _maximum.X - borders.X),
			_maximum.Y <= 0 ? int.MaxValue : Math.Max(minimum.Y, _maximum.Y - borders.Y));
		return (minimum, maximum);
	}

	private void UpdateWindowedPlacement()
	{
		if (!IsWindowed || IsMinimized || IsMaximized) return;

		// The native restore first returns to its previous bounds. Apply only the
		// dimensions explicitly requested while minimized or maximized.
		if (_windowedSizePending)
		{
			_windowedSizePending = false;
			SdlNative.SDL_SetWindowSize(Handle, _windowedSize.X, _windowedSize.Y);
		}
		if (_windowedLocationPending)
		{
			_windowedLocationPending = false;
			SdlNative.SDL_SetWindowPosition(Handle, _windowedLocation.X, _windowedLocation.Y);
		}
		_windowedSize = LogicalSize;
		_windowedLocation = ReadLocation();
	}

	private void RestoreWindowedPlacement()
	{
		var (contentOffset, borders) = _cocoa.ReadWindowBorders();
		var (minimum, maximum) = GetWindowContentLimits(borders);
		var location = _windowedLocation;
		IntVector2 size = new(
			Math.Clamp(_windowedSize.X, minimum.X, maximum.X),
			Math.Clamp(_windowedSize.Y, minimum.Y, maximum.Y));
		IntRect workArea = GetRestoreWorkArea(location, size, contentOffset, borders);
		if (workArea.Width > 0 && workArea.Height > 0)
		{
			(location.X, size.X) = FitWindowedAxis(location.X, size.X, minimum.X, contentOffset.X, borders.X, workArea.X, workArea.Width);
			(location.Y, size.Y) = FitWindowedAxis(location.Y, size.Y, minimum.Y, contentOffset.Y, borders.Y, workArea.Y, workArea.Height);
		}

		if (LogicalSize != size) SdlNative.SDL_SetWindowSize(Handle, size.X, size.Y);
		if (ReadLocation() != location) SdlNative.SDL_SetWindowPosition(Handle, location.X, location.Y);
		_windowedSize = LogicalSize;
		_windowedLocation = ReadLocation();
		_windowedSizePending = false;
		_windowedLocationPending = false;
	}

	private static (int Location, int Size) FitWindowedAxis(int location, int size, int minimumSize,
		int contentOffset, int borders, int workStart, int workLength)
	{
		// A required minimum can exceed the screen. Keep the leading edge accessible in that case.
		size = Math.Max(minimumSize, Math.Min(size, workLength - borders));
		int minLocation = workStart + contentOffset;
		int maxLocation = minLocation + Math.Max(0, workLength - borders - size);
		return (Math.Clamp(location, minLocation, maxLocation), size);
	}

	private IntRect GetRestoreWorkArea(IntVector2 location, IntVector2 size, IntVector2 contentOffset, IntVector2 borders)
	{
		double left = (double)location.X - contentOffset.X;
		double top = (double)location.Y - contentOffset.Y;
		double right = left + size.X + borders.X;
		double bottom = top + size.Y + borders.Y;
		double centerX = (left + right) * 0.5;
		double centerY = (top + bottom) * 0.5;
		IntRect best = default;
		double bestOverlap = -1, bestDistance = double.PositiveInfinity;
		int count = SdlNative.SDL_GetNumVideoDisplays();
		for (int i = 0; i < count; i++)
		{
			if (SdlNative.SDL_GetDisplayBounds(i, out var bounds) != 0 || bounds.Width <= 0 || bounds.Height <= 0)
				continue;
			if (SdlNative.SDL_GetDisplayUsableBounds(i, out var usable) == 0 && usable.Width > 0 && usable.Height > 0)
				bounds = usable;

			IntRect area = new(bounds.X, bounds.Y, bounds.Width, bounds.Height);
			if (left >= area.Left && top >= area.Top && right <= area.Right && bottom <= area.Bottom)
				return area;
			double overlap = Math.Max(0, Math.Min(right, area.Right) - Math.Max(left, area.Left)) *
				Math.Max(0, Math.Min(bottom, area.Bottom) - Math.Max(top, area.Top));
			double dx = centerX - Math.Clamp(centerX, area.Left, area.Right);
			double dy = centerY - Math.Clamp(centerY, area.Top, area.Bottom);
			double distance = dx * dx + dy * dy;
			if (overlap > bestOverlap || (overlap == bestOverlap && (distance < bestDistance || (distance == bestDistance && i == _monitorIndex))))
			{
				best = area;
				bestOverlap = overlap;
				bestDistance = distance;
			}
		}
		return best;
	}

	private void NotifyResize(bool force = false)
	{
		IntVector2 size = Size;
		if (force || _mouseConfinement.HasValue || _windowMode == WindowMode.ExclusiveFullScreen)
		{
			ApplyMouseConfinement(_mouseConfinement, size);
		}
		if (force || size != _drawableSize)
		{
			_drawableSize = size;
			_cursors?.ApplyCurrentCursor();
			InvokeResizedOrModeChanged();
		}
	}

	private IntVector2 ReadLocation()
	{
		SdlNative.SDL_GetWindowPosition(Handle, out int x, out int y);
		return new IntVector2(x, y);
	}

	private static void ValidateMonitor(int index)
	{
		if (index < 0 || index >= SdlNative.SDL_GetNumVideoDisplays())
		{
			throw new ArgumentOutOfRangeException(nameof(index));
		}
	}

	private static int ResolveMonitorIndex(int requested)
	{
		int count = SdlNative.SDL_GetNumVideoDisplays();
		if (IsMonitorAvailable(requested, count)) return requested;
		for (int i = 0; i < count; i++)
		{
			if (IsMonitorAvailable(i, count)) return i;
		}
		return requested;
	}

	// Cocoa SDL keeps startup display IDs. CoreGraphics returns a zero rectangle for a removed ID.
	private static bool IsMonitorAvailable(int index, int count) => index >= 0 && index < count &&
		SdlNative.SDL_GetDisplayBounds(index, out var bounds) == 0 && bounds.Width > 0 && bounds.Height > 0;

	private static void ValidateModes(WindowMode mode, VSyncMode vsync, AntialiasMode antialias)
	{
		if (!Enum.IsDefined(mode)) throw new ArgumentOutOfRangeException(nameof(mode));
		if (!Enum.IsDefined(vsync)) throw new ArgumentOutOfRangeException(nameof(vsync));
		if (!Enum.IsDefined(antialias)) throw new ArgumentOutOfRangeException(nameof(antialias));
	}
}
