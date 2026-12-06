using System;
using System.Runtime.InteropServices;

namespace Halfling.Windows.Mac;

internal static partial class SdlNative
{
	internal const string Library = "libSDL2.dylib";
	internal const uint InitVideo = 0x20;
	internal const uint Fullscreen = 0x01;
	internal const uint Hidden = 0x08;
	internal const uint Resizable = 0x20;
	internal const uint Minimized = 0x40;
	internal const uint Maximized = 0x80;
	internal const uint InputFocus = 0x200;
	internal const uint FullscreenDesktop = 0x1001;
	internal const uint AllowHighDpi = 0x2000;
	internal const uint Metal = 0x20000000;
	internal const uint Quit = 0x100;
	internal const uint Display = 0x150;
	internal const uint Window = 0x200;
	internal const uint KeyDown = 0x300;
	internal const uint KeyUp = 0x301;
	internal const uint TextEditing = 0x302;
	internal const uint TextInput = 0x303;
	internal const uint TextEditingExtended = 0x305;
	internal const uint MouseMotion = 0x400;
	internal const uint MouseButtonDown = 0x401;
	internal const uint MouseButtonUp = 0x402;
	internal const uint MouseWheel = 0x403;
	internal const uint DropFile = 0x1000;
	internal const uint DropText = 0x1001;
	internal const uint DropBegin = 0x1002;
	internal const uint DropComplete = 0x1003;
	internal const int CenteredDisplay = 0x2FFF0000;
	internal const int FlashUntilFocused = 2;

	internal enum WindowEvent : byte
	{
		Exposed = 3, Moved, Resized, SizeChanged, Minimized, Maximized, Restored, Enter, Leave,
		FocusGained, FocusLost, Close, DisplayChanged = 18
	}

	internal enum DisplayEvent : byte
	{
		Disconnected = 3
	}

	internal enum SystemCursor
	{
		Arrow, IBeam, Wait, Crosshair, WaitArrow, SizeNwSe, SizeNeSw, SizeWe, SizeNs, SizeAll, No, Hand
	}

	// SDL_Event is a 56-byte union on the 64-bit macOS ABIs.
	[StructLayout(LayoutKind.Explicit, Size = 56)]
	internal unsafe struct Event
	{
		[FieldOffset(0)] internal uint Type;
		[FieldOffset(8)] internal uint WindowId;
		[FieldOffset(12)] internal WindowEvent WindowKind;
		[FieldOffset(12)] internal DisplayEvent DisplayKind;
		[FieldOffset(12)] internal int UserCode;
		[FieldOffset(16)] internal float RawMotionX;
		[FieldOffset(24)] internal float RawMotionY;
		[FieldOffset(12)] internal fixed byte Text[32];
		[FieldOffset(44)] internal int EditingStart;
		[FieldOffset(16)] internal int ScanCode;
		[FieldOffset(20)] internal int KeyCode;
		[FieldOffset(16)] internal byte MouseButton;
		[FieldOffset(20)] internal int MouseButtonX;
		[FieldOffset(24)] internal int MouseButtonY;
		[FieldOffset(28)] internal int MotionX;
		[FieldOffset(32)] internal int MotionY;
		[FieldOffset(24)] internal uint WheelDirection;
		[FieldOffset(20)] internal int WheelY;
		[FieldOffset(32)] internal float WheelPreciseY;
		[FieldOffset(36)] internal int WheelMouseX;
		[FieldOffset(40)] internal int WheelMouseY;
		[FieldOffset(8)] internal nint DropPath;
		[FieldOffset(16)] internal uint DropWindowId;
		[FieldOffset(16)] internal nint ExtendedText;
		[FieldOffset(24)] internal int ExtendedEditingStart;
	}

	[StructLayout(LayoutKind.Sequential)]
	internal struct DisplayMode
	{
		internal uint Format;
		internal int Width;
		internal int Height;
		internal int RefreshRate;
		internal nint DriverData;
	}

	[StructLayout(LayoutKind.Sequential)]
	internal struct Rect
	{
		internal int X;
		internal int Y;
		internal int Width;
		internal int Height;
	}

	[StructLayout(LayoutKind.Sequential)]
	internal struct AudioSpec
	{
		internal int Frequency;
		internal ushort Format;
		internal byte Channels;
		internal byte Silence;
		internal ushort Samples;
		internal ushort Padding;
		internal uint Size;
		internal nint Callback;
		internal nint UserData;
	}

	internal static void Check(int result, string operation)
	{
		if (result < 0)
			throw new InvalidOperationException($"{operation} failed: {Error}");
	}
}
