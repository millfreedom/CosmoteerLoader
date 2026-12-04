using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading;
using Halfling.Geometry;
using Halfling.Gui.Components.Rects;
using Halfling.Timing;

namespace Halfling.Windows;

/// <summary>
/// Controls window management.
/// </summary>
public abstract class Window : IDisposable, IRectProvider
{
	private readonly SimpleRectProvider _rectProvider;

	/// <summary>
	/// Gets or sets the size of the client (rendering) area when in windowed mode.
	/// </summary>
	public abstract IntVector2 WindowedSize { get; set; }

	/// <summary>
	/// Gets or sets the location of the upper-left corner when in windowed mode.
	/// </summary>
	public abstract IntVector2 WindowedLocation { get; set; }

	/// <summary>
	/// Gets or sets the titlebar caption.
	/// </summary>
	public abstract string Caption { get; set; }

	/// <summary>
	/// Gets or sets how the game window will be displayed.
	/// </summary>
	public abstract WindowMode WindowMode { get; set; }

	/// <summary>
	/// Gets or sets the type of antialiasing to use.
	/// </summary>
	public abstract AntialiasMode AntialiasMode { get; set; }

	/// <summary>
	/// Gets or sets the resolution used when in exclusive full-screen.
	/// </summary>
	public abstract ScreenMode FullScreenMode { get; set; }

	/// <summary>
	/// Gets or sets whether and how the application's rendering is synchronized to the monitor's refresh rate.
	/// </summary>
	public abstract VSyncMode VSync { get; set; }

	/// <summary>
	/// Gets or sets the size of the rendering area regardless of whether the window is windowed or fullscreen.
	/// </summary>
	public abstract IntVector2 Size { get; set; }

	/// <summary>
	/// Gets a number indicating which GPU device is used to render the game.
	/// This cannot be changed after the Window is created.
	/// </summary>
	public abstract int AdapterIndex { get; }

	/// <summary>
	/// Gets or sets a number indicating which monitor the game will render on when in ExclusiveFullScreen or BorderlessFullScreen modes.
	/// </summary>
	public abstract int MonitorIndex { get; set; }

	/// <summary>
	/// Applies a complete display request so the fullscreen mode is selected against the requested monitor.
	/// </summary>
	public virtual void ApplyDisplaySettings(WindowMode mode, int monitorIndex, ScreenMode fullScreenMode, VSyncMode vsync)
	{
		WindowMode = mode;
		MonitorIndex = monitorIndex;
		FullScreenMode = fullScreenMode;
		VSync = vsync;
	}

	/// <summary>
	/// Gets whether this window currently has focus from the operating system.
	/// </summary>
	public abstract bool IsFocused { get; }

	/// <summary>
	/// Gets or sets whether this window is currently minimized.
	/// </summary>
	public abstract bool IsMinimized { get; set; }

	/// <summary>
	/// Gets or sets whether the window is maximized when in windowed mode.
	/// </summary>
	public abstract bool IsMaximized { get; set; }

	/// <summary>
	/// Gets whether this window has been permanently closed.
	/// </summary>
	public abstract bool IsClosed { get; }

	/// <summary>
	/// Gets or sets the maximum number of frames that should be executed per second.
	/// </summary>
	public float? FpsLimit { get; set; }

	/// <summary>
	/// Gets or sets the maximum number of frames that should be executed per second while the window is unfocused.
	/// If null, the regular FpsLimit will be used regardless of whether the window is focused or not.
	/// </summary>
	public float? UnfocusedFpsLimit { get; set; }

	/// <summary>
	/// Gets or sets the minimum size of the whole game window including titlebar and borders.
	/// </summary>
	public abstract IntVector2 MinWholeWindowSize { get; set; }

	/// <summary>
	/// Gets or sets the maximum size of the whole game window including titlebar and borders.
	/// </summary>
	public abstract IntVector2 MaxWholeWindowSize { get; set; }

	/// <summary>
	/// Gets the component that loads, creates, and controls the mouse cursors.
	/// </summary>
	public abstract CursorManager Cursors { get; }

	/// <summary>
	/// Gets the screen-relative rectangle in UI coordinates.
	/// </summary>
	Rect IRectProvider.ScreenRect => _rectProvider.ScreenRect;

	/// <summary>
	/// Invoked after the window has been resized or the display mode has been changed.
	/// </summary>
	public event EventHandler<EventArgs>? ResizedOrModeChanged;

	/// <summary>
	/// Invoked when the Window is minimized.
	/// </summary>
	public event EventHandler<EventArgs>? Minimized;

	/// <summary>
	/// Invoked when the Window is Restored.
	/// </summary>
	public event EventHandler<EventArgs>? Restored;

	/// <summary>
	/// Invoked when the user requests to close the Window.
	/// </summary>
	public event EventHandler<CancelEventArgs>? Closing;

	/// <summary>
	/// Invoked when the Window has closed.
	/// </summary>
	public event EventHandler<EventArgs>? Closed;

	/// <summary>
	/// Invoked when the Window receives focus.
	/// </summary>
	public event EventHandler<EventArgs>? Activated;

	/// <summary>
	/// Invoked when the Window loses focus.
	/// </summary>
	public event EventHandler<EventArgs>? Deactivated;

	/// <summary>
	/// Invoked when an OS drag operation has entered the window.
	/// </summary>
	public event EventHandler<DragEventArgs>? DragEnter;

	/// <summary>
	/// Invoked when an OS drag operation is over the window.
	/// </summary>
	public event EventHandler<DragEventArgs>? DragOver;

	/// <summary>
	/// Invoked when an OS drag operation has dropped onto the window.
	/// </summary>
	public event EventHandler<DragEventArgs>? DragDrop;

	/// <summary>
	/// Invoked when an OS drag operation has left the window.
	/// </summary>
	public event EventHandler<EventArgs>? DragLeave;

	/// <summary>
	/// Invoked when the value of the ScreenRect property has changed.
	/// </summary>
	event EventHandler<RectEventArgs> IRectProvider.ScreenRectChanged
	{
		add
		{
			_rectProvider.ScreenRectChanged += value;
		}
		remove
		{
			_rectProvider.ScreenRectChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the location of the ScreenRect property has changed.
	/// </summary>
	event EventHandler<RectEventArgs> IRectProvider.ScreenRectLocationChanged
	{
		add
		{
			_rectProvider.ScreenRectLocationChanged += value;
		}
		remove
		{
			_rectProvider.ScreenRectLocationChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the size of the ScreenRect property has changed.
	/// </summary>
	event EventHandler<RectEventArgs> IRectProvider.ScreenRectSizeChanged
	{
		add
		{
			_rectProvider.ScreenRectSizeChanged += value;
		}
		remove
		{
			_rectProvider.ScreenRectSizeChanged -= value;
		}
	}

	event EventHandler<EventArgs> IRectProvider.MaxScreenSizeChanged
	{
		add
		{
		}
		remove
		{
		}
	}

	/// <summary>
	/// Initializes a new Window.
	/// </summary>
	protected Window()
	{
		_rectProvider = new SimpleRectProvider(Rect.Zero, this);
		ResizedOrModeChanged += delegate
		{
			_rectProvider.ScreenRect = new Rect(in Vector2.Zero, (Vector2)Size);
		};
	}

	/// <summary>
	/// Iterates through the specified iterator in a loop. Does not return until the iterator breaks.
	/// All initialization of the application, except for creating the window, should happen in the iterator.
	/// </summary>
	public virtual void RunGameLoop(string[] args, IEnumerable<ApplicationMainIterationResult> iterator)
	{
		if (iterator == null)
		{
			throw new ArgumentNullException("iterator");
		}
		RealTimeClock fpsLimitClock = new RealTimeClock();
		float excessFrameTime = 0f;
		foreach (ApplicationMainIterationResult _ in iterator)
		{
			fpsLimitClock.AdvanceRealTime();
			float? fpsLimit = (IsFocused ? FpsLimit : (UnfocusedFpsLimit ?? FpsLimit));
			float minFrameTime = (fpsLimit.HasValue ? (1f / fpsLimit.Value) : 0f);
			for (excessFrameTime += Mathx.Max(minFrameTime - fpsLimitClock.DeltaTime, 0f); excessFrameTime > 0f; excessFrameTime -= fpsLimitClock.DeltaTime)
			{
				Thread.Sleep(1);
				fpsLimitClock.AdvanceRealTime();
			}
			HandleEvents();
		}
		fpsLimitClock.Dispose();
	}

	/// <summary>
	/// Closes this window.
	/// </summary>
	public abstract void Close();

	/// <summary>
	/// Closes this window.
	/// </summary>
	void IDisposable.Dispose()
	{
		Close();
	}

	/// <summary>
	/// Returns an array containing the monitors on which the game can be rendered when in ExclusiveFullScreen or BorderlessFullScreen modes.
	/// </summary>
	public abstract MonitorInfo[] GetAvailableMonitors();

	/// <summary>
	/// Returns an array containing the supported screen modes for the specified monitor.
	/// </summary>
	public abstract ScreenMode[] GetMonitorScreenModes(int monitorIndex);

	/// <summary>
	/// Returns an array containing the supported screen modes for the current monitor.
	/// </summary>
	public ScreenMode[] GetMonitorScreenModes()
	{
		return GetMonitorScreenModes(MonitorIndex);
	}

	/// <summary>
	/// Returns the bounds of the desktop on the specified monitor.
	/// </summary>
	public abstract IntRect GetMonitorDesktopBounds(int monitorIndex);

	/// <summary>
	/// Returns the drawable pixel resolution of the desktop mode on the specified monitor.
	/// </summary>
	public virtual IntVector2 GetMonitorDesktopResolution(int monitorIndex) => GetMonitorDesktopBounds(monitorIndex).Size;

	/// <summary>
	/// Returns the bounds of the desktop on the current monitor.
	/// </summary>
	public IntRect GetMonitorDesktopBounds()
	{
		return GetMonitorDesktopBounds(MonitorIndex);
	}

	/// <summary>
	/// Causes this window's taskbar/notification icon to flash.
	/// </summary>
	public abstract void FlashNotif();

	/// <summary>
	/// Gets the debug text to be printed by the Director.
	/// </summary>
	public abstract string GetDebugText();

	/// <summary>
	/// Should be called after the window is created.
	/// </summary>
	protected void AfterWindowCreated()
	{
		_rectProvider.ScreenRect = new Rect(in Vector2.Zero, (Vector2)Size);
	}

	/// <summary>
	/// Called by the default implementation of RunApplicationLoop to handle any pending window events.
	/// </summary>
	protected virtual void HandleEvents()
	{
	}

	/// <summary>
	/// Invokes the ResizedOrModeChanged event.
	/// </summary>
	protected void InvokeResizedOrModeChanged()
	{
		ResizedOrModeChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Invokes the Minimized event.
	/// </summary>
	protected void InvokeMinimized()
	{
		Minimized?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Invokes the Restored event.
	/// </summary>
	protected void InvokeRestored()
	{
		Restored?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Invokes the Closing event.
	/// </summary>
	/// <returns>Whether to cancel the closing of the window.</returns>
	protected bool InvokeClosing()
	{
		if (Closing != null)
		{
			CancelEventArgs e = new CancelEventArgs(cancel: false);
			Closing(this, e);
			return e.Cancel;
		}
		return false;
	}

	/// <summary>
	/// Invokes the Closed event.
	/// </summary>
	protected void InvokeClosed()
	{
		Closed?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Invokes the Activated event.
	/// </summary>
	protected void InvokeActivated()
	{
		Activated?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Invokes the Deactivated event.
	/// </summary>
	protected void InvokeDeactivated()
	{
		Deactivated?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Invokes the DragEnter event and output whether the drag operation has been accepted.
	/// </summary>
	protected void InvokeDragEnter(string text, out bool accept)
	{
		if (DragEnter != null)
		{
			DragEventArgs e = new DragEventArgs(text);
			DragEnter(this, e);
			accept = e.Accept;
		}
		else
		{
			accept = false;
		}
	}

	/// <summary>
	/// Invokes the DragOver event.
	/// </summary>
	protected void InvokeDragOver(string text)
	{
		DragOver?.Invoke(this, new DragEventArgs(text));
	}

	/// <summary>
	/// Invokes the DragDrop event.
	/// </summary>
	protected void InvokeDragDrop(string text)
	{
		DragDrop?.Invoke(this, new DragEventArgs(text));
	}

	/// <summary>
	/// Invokes the DragLeave event.
	/// </summary>
	protected void InvokeDragLeave()
	{
		DragLeave?.Invoke(this, EventArgs.Empty);
	}
}
