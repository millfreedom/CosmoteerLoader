using System;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.IO;

namespace Halfling.Windows.Null;

/// <summary>
/// Implements the Window class but does not actually create a window.
/// </summary>
public class NullWindow : Window
{
	/// <summary>
	/// Null implementation of CursorManager.
	/// </summary>
	public class NullCursorManager : CursorManager
	{
		/// <summary>
		/// Null implementation of Cursor.
		/// </summary>
		private class NullCursor : Cursor
		{
			public NullCursor(IntVector2 size, CreationParameters createParams)
				: base(size, createParams)
			{
			}
		}

		/// <summary>
		/// Gets or sets the Cursor shown when over the window.
		/// </summary>
		public override Cursor CurrentCursor { get; set; }

		/// <summary>
		/// Gets or sets whether the mouse cursor should be shown when over the window.
		/// </summary>
		public override bool ShowCursor { get; set; } = true;

		/// <summary>
		/// Gets or sets the scaling of bitmap mouse cursors. Does not apply to cursors retrieved via GetOSCursor().
		/// </summary>
		public override float CursorScale { get; set; } = 1f;

		/// <summary>
		/// Creates a new NullCursorManager.
		/// </summary>
		public NullCursorManager()
		{
			CurrentCursor = GetOSCursor(OSCursor.Default);
		}

		/// <summary>
		/// Creates a Cursor from the specified Bitmap.
		/// </summary>
		/// <param name="ownsData">If true, the caller is done with the data and the cursor can use it directly without making a copy first.</param>
		/// <param name="hotSpot">The pixel location on the cursor that determines where the cursor is rendered relative to the exact mouse location.</param>
		/// <param name="scale">The factor by which the cursor bitmap should be scaled.</param>
		protected override Cursor CreateCursor(TextureData data, bool ownsData, AbsolutePath? filepath, IntVector2 hotSpot, float scale)
		{
			return new NullCursor(new IntVector2((int)((float)data.PixelSize.X * scale), (int)((float)data.PixelSize.Y * scale)), new Cursor.CreationParameters(filepath, null, hotSpot, scale));
		}

		/// <summary>
		/// Creates a cursor defined by the operating system.
		/// </summary>
		protected override Cursor CreateOSCursor(OSCursor osCursor)
		{
			return new NullCursor(new IntVector2(32, 32), new Cursor.CreationParameters(null, osCursor, IntVector2.Zero, 1f));
		}
	}

	private bool _closed;

	/// <summary>
	/// Gets or sets the size of the client (rendering) area when in windowed mode.
	/// </summary>
	public override IntVector2 WindowedSize { get; set; }

	/// <summary>
	/// Gets or sets the location of the upper-left corner when in windowed mode.
	/// </summary>
	public override IntVector2 WindowedLocation { get; set; }

	/// <summary>
	/// Gets or sets the titlebar caption.
	/// </summary>
	public override string Caption { get; set; }

	/// <summary>
	/// Gets or sets how the game window will be displayed.
	/// </summary>
	public override WindowMode WindowMode { get; set; }

	/// <summary>
	/// Gets or sets the type of antialiasing to use.
	/// </summary>
	public override AntialiasMode AntialiasMode { get; set; }

	/// <summary>
	/// Gets or sets the resolution used when in exclusive full-screen.
	/// </summary>
	public override ScreenMode FullScreenMode { get; set; }

	/// <summary>
	/// Gets or sets whether and how the application's rendering is synchronized to the monitor's refresh rate.
	/// </summary>
	public override VSyncMode VSync { get; set; }

	/// <summary>
	/// Gets or sets the size of the rendering area regardless of whether the window is windowed or fullscreen.
	/// </summary>
	public override IntVector2 Size
	{
		get
		{
			switch (WindowMode)
			{
			case WindowMode.FixedWindow:
			case WindowMode.ResizableWindow:
			case WindowMode.BorderlessFullScreen:
				return WindowedSize;
			case WindowMode.ExclusiveFullScreen:
				return FullScreenMode.Resolution;
			default:
				throw new Exception("Invalid WindowMode.");
			}
		}
		set
		{
			switch (WindowMode)
			{
			case WindowMode.FixedWindow:
			case WindowMode.ResizableWindow:
				WindowedSize = value;
				break;
			case WindowMode.ExclusiveFullScreen:
				FullScreenMode = new ScreenMode(value, FullScreenMode.RefreshRate);
				break;
			case WindowMode.BorderlessFullScreen:
				throw new InvalidOperationException("Cannot set the size of the window while running in borderless window mode.");
			default:
				throw new Exception("Invalid WindowMode.");
			}
		}
	}

	/// <summary>
	/// Gets a number indicating which GPU device is used to render the game.
	/// This cannot be changed after the Window is created.
	/// </summary>
	public override int AdapterIndex { get; }

	/// <summary>
	/// Gets or sets a number indicating which monitor the game will render on when in ExclusiveFullScreen or BorderlessFullScreen modes.
	/// </summary>
	public override int MonitorIndex { get; set; }

	/// <summary>
	/// Gets whether this window currently has focus from the operating system.
	/// </summary>
	public override bool IsFocused => true;

	/// <summary>
	/// Gets whether this window is currently minimized.
	/// </summary>
	public override bool IsMinimized { get; set; }

	/// <summary>
	/// Gets or sets whether the window is maximized when in windowed mode.
	/// </summary>
	public override bool IsMaximized { get; set; }

	/// <summary>
	/// Gets or sets the minimum size of the whole game window including titlebar and borders.
	/// </summary>
	public override IntVector2 MinWholeWindowSize { get; set; }

	/// <summary>
	/// Gets or sets the maximum size of the whole game window including titlebar and borders.
	/// </summary>
	public override IntVector2 MaxWholeWindowSize { get; set; }

	/// <summary>
	/// Gets whether this window has been permanently closed.
	/// </summary>
	public override bool IsClosed => _closed;

	/// <summary>
	/// Gets the component that loads, creates, and controls the mouse cursors.
	/// </summary>
	public override CursorManager Cursors { get; } = new NullCursorManager();

	/// <summary>
	/// Creates a new NullWindow.
	/// </summary>
	/// <param name="windowMode">How the game window will be displayed.</param>
	/// <param name="windowedLocation">Location of the upper-left corner on the desktop when in windowed mode.</param>
	/// <param name="windowedSize">Size of the client (rendering) area when in windowed mode.</param>
	/// <param name="fullScreenMode">Display resolution and refresh rate to use when rendering in fullscreen. If ScreenMode.Default, or any non-supported mode, then the current mode will be used.</param>
	/// <param name="maximized">Whether the window is maximized. This only has an effect if resizable is true.</param>
	/// <param name="vSync">Whether and how the application's rendering is synchronized to the monitor's refresh rate.</param>
	/// <param name="antialiasMode">The type of antialiasing to use.</param>
	/// <param name="adapterIndex">A number indicating which GPU device is used to render the game.</param>
	/// <param name="monitorIndex">A number indicating which monitor the game will render on when in ExclusiveFullScreen or BorderlessFullScreen modes.</param>
	/// <param name="caption">Titlebar caption.</param>
	public NullWindow(WindowMode windowMode, IntVector2 windowedLocation, IntVector2 windowedSize, ScreenMode fullScreenMode, bool maximized, VSyncMode vSync, AntialiasMode antialiasMode, int adapterIndex, int monitorIndex, string caption)
	{
		WindowMode = windowMode;
		WindowedLocation = windowedLocation;
		WindowedSize = windowedSize;
		FullScreenMode = fullScreenMode;
		IsMaximized = maximized;
		VSync = vSync;
		AntialiasMode = antialiasMode;
		AdapterIndex = adapterIndex;
		MonitorIndex = monitorIndex;
		Caption = caption;
		InvokeResizedOrModeChanged();
	}

	/// <summary>
	/// Closes this window.
	/// </summary>
	public override void Close()
	{
		_closed = true;
	}

	/// <summary>
	/// Returns an array containing the monitors on which the game can be rendered when in ExclusiveFullScreen or BorderlessFullScreen modes.
	/// </summary>
	public override MonitorInfo[] GetAvailableMonitors()
	{
		return new MonitorInfo[1]
		{
			new MonitorInfo(0, "Null Monitor")
		};
	}

	/// <summary>
	/// Returns an array containing the supported screen modes for the specified monitor.
	/// </summary>
	public override ScreenMode[] GetMonitorScreenModes(int monitorIndex)
	{
		return new ScreenMode[1]
		{
			new ScreenMode(1024, 768, 60)
		};
	}

	/// <summary>
	/// Returns the bounds of the desktop on the specified monitor.
	/// </summary>
	public override IntRect GetMonitorDesktopBounds(int monitorIndex)
	{
		return new IntRect(0, 0, 1024, 768);
	}

	/// <summary>
	/// Causes this window's taskbar/notification icon to flash.
	/// </summary>
	public override void FlashNotif()
	{
	}

	/// <summary>
	/// Gets the debug text to be printed by the Director.
	/// </summary>
	public override string GetDebugText()
	{
		return GetType().Name;
	}
}
