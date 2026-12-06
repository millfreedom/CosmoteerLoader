using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Halfling.Geometry;

namespace Halfling.Windows.Mac;

internal static unsafe class CocoaDisplayModes
{
	private const string CoreGraphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
	private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
	private const uint ValidAndSafe = 0x0001 | 0x0002;
	private const uint HiddenOrLowQuality = 0x0080 | 0x1000;

	internal readonly record struct NativeMode(IntVector2 LogicalSize, IntVector2 PixelSize, int RefreshRate);
	internal readonly record struct Mode(SdlNative.DisplayMode SdlMode, ScreenMode ScreenMode);

	internal static (Mode Desktop, Mode[] Available) Read(int monitorIndex, bool highDpi)
	{
		NativeMode[] nativeModes = ReadNativeModes(monitorIndex, highDpi);
		Mode desktopMode = ReadDesktop(monitorIndex, highDpi, nativeModes);

		int count = SdlNative.SDL_GetNumDisplayModes(monitorIndex);
		SdlNative.Check(count, "Listing display modes");
		Mode[] modes = new Mode[count];
		for (int i = 0; i < modes.Length; i++)
		{
			SdlNative.Check(SdlNative.SDL_GetDisplayMode(monitorIndex, i, out var mode), "Reading display mode");
			modes[i] = new Mode(mode, ResolvePixels(mode, highDpi, nativeModes));
		}
		return (desktopMode, modes);
	}

	internal static IntVector2 ReadDesktopResolution(int monitorIndex, bool highDpi) =>
		ReadDesktop(monitorIndex, highDpi, ReadNativeModes(monitorIndex, highDpi)).ScreenMode.Resolution;

	private static Mode ReadDesktop(int monitorIndex, bool highDpi, ReadOnlySpan<NativeMode> nativeModes)
	{
		SdlNative.Check(SdlNative.SDL_GetDesktopDisplayMode(monitorIndex, out var desktop), "Reading desktop display mode");
		return new Mode(desktop, ResolvePixels(desktop, highDpi, nativeModes));
	}

	internal static ScreenMode ResolvePixels(SdlNative.DisplayMode mode, bool highDpi, ReadOnlySpan<NativeMode> nativeModes)
	{
		IntVector2 logicalSize = new(mode.Width, mode.Height);
		int refreshRate = mode.RefreshRate > 0 ? mode.RefreshRate : 60;
		if (!highDpi)
			return new ScreenMode(logicalSize, refreshRate);
		if (SdlNative.SDL_TryGetCocoaDisplayModePixels(mode.DriverData, out int width, out int height))
			return new ScreenMode(new IntVector2(width, height), refreshRate);

		// Unpatched SDL libraries do not expose their retained CoreGraphics mode.
		IntVector2 pixelSize = logicalSize;
		foreach (NativeMode native in nativeModes)
		{
			if (native.LogicalSize == logicalSize &&
				(native.RefreshRate == mode.RefreshRate || native.RefreshRate == 0 || mode.RefreshRate == 0) &&
				native.PixelSize.X >= pixelSize.X && native.PixelSize.Y >= pixelSize.Y)
			{
				pixelSize = native.PixelSize;
			}
		}
		return new ScreenMode(pixelSize, refreshRate);
	}

	internal static Mode Select(ScreenMode requested, Mode desktop, ReadOnlySpan<Mode> modes)
	{
		if (requested.Width <= 0 || requested.Height <= 0 || modes.IsEmpty)
			return desktop;

		Mode selected = modes[0];
		var best = Score(requested, selected);
		foreach (Mode candidate in modes[1..])
		{
			var score = Score(requested, candidate);
			if (score.CompareTo(best) < 0)
			{
				selected = candidate;
				best = score;
			}
		}
		return Score(requested, desktop).CompareTo(best) < 0 ? desktop : selected;
	}

	private static (long ResolutionDistance, long RefreshDistance) Score(ScreenMode requested, Mode candidate)
	{
		ScreenMode screen = candidate.ScreenMode;
		long distance = Math.Abs((long)requested.Width - screen.Width) + Math.Abs((long)requested.Height - screen.Height);
		// Older Mac settings stored the SDL size in points. Prefer an exact
		// pixel match, then the old logical mode, then the nearest pixel mode.
		if (distance != 0 && requested.Width == candidate.SdlMode.Width && requested.Height == candidate.SdlMode.Height)
			distance = 1;
		else
			distance *= 2;
		long refreshDistance = requested.RefreshRate > 0
			? Math.Abs((long)requested.RefreshRate - screen.RefreshRate) : -screen.RefreshRate;
		return (distance, refreshDistance);
	}

	private static NativeMode[] ReadNativeModes(int monitorIndex, bool highDpi)
	{
		if (!highDpi || SdlNative.HasCocoaDisplayModePixels)
			return Array.Empty<NativeMode>();

		SdlNative.Check(SdlNative.SDL_GetDisplayBounds(monitorIndex, out var bounds), "Reading display bounds");
		uint display = FindDisplay(bounds);
		if (display == 0)
			return Array.Empty<NativeMode>();

		nint graphics = NativeLibrary.Load(CoreGraphics);
		nint foundation = NativeLibrary.Load(CoreFoundation);
		nint options;
		try
		{
			nint key = Marshal.ReadIntPtr(NativeLibrary.GetExport(graphics, "kCGDisplayShowDuplicateLowResolutionModes"));
			nint value = Marshal.ReadIntPtr(NativeLibrary.GetExport(foundation, "kCFBooleanTrue"));
			options = CFDictionaryCreate(0, &key, &value, 1, 0, 0);
		}
		finally
		{
			NativeLibrary.Free(foundation);
			NativeLibrary.Free(graphics);
		}

		List<NativeMode> result = new();
		nint modes = CGDisplayCopyAllDisplayModes(display, options);
		if (options != 0) CFRelease(options);
		if (modes != 0)
		{
			try
			{
				nint count = CFArrayGetCount(modes);
				for (nint i = 0; i < count; i++)
				{
					nint mode = CFArrayGetValueAtIndex(modes, i);
					uint flags = CGDisplayModeGetIOFlags(mode);
					if ((flags & (ValidAndSafe | HiddenOrLowQuality)) == ValidAndSafe)
						result.Add(ReadNativeMode(mode));
				}
			}
			finally { CFRelease(modes); }
		}
		// The active scaled mode can be absent from CGDisplayCopyAllDisplayModes.
		nint current = CGDisplayCopyDisplayMode(display);
		if (current != 0)
		{
			try { result.Add(ReadNativeMode(current)); }
			finally { CFRelease(current); }
		}
		return result.ToArray();
	}

	private static uint FindDisplay(SdlNative.Rect bounds)
	{
		if (CGGetOnlineDisplayList(0, null, out uint count) != 0 || count == 0)
			return 0;
		uint[] displays = new uint[count];
		fixed (uint* displayList = displays)
		{
			if (CGGetOnlineDisplayList(count, displayList, out count) != 0)
				return 0;
		}
		for (int i = 0; i < count; i++)
		{
			if (CGDisplayMirrorsDisplay(displays[i]) != 0)
				continue;
			NativeRect rect = CGDisplayBounds(displays[i]);
			if ((int)rect.X == bounds.X && (int)rect.Y == bounds.Y &&
				(int)rect.Width == bounds.Width && (int)rect.Height == bounds.Height)
				return displays[i];
		}
		return 0;
	}

	private static NativeMode ReadNativeMode(nint mode) => new(
		new IntVector2((int)CGDisplayModeGetWidth(mode), (int)CGDisplayModeGetHeight(mode)),
		new IntVector2((int)CGDisplayModeGetPixelWidth(mode), (int)CGDisplayModeGetPixelHeight(mode)),
		(int)Math.Round(CGDisplayModeGetRefreshRate(mode), MidpointRounding.AwayFromZero));

	[StructLayout(LayoutKind.Sequential)]
	private readonly record struct NativeRect(double X, double Y, double Width, double Height);

	[DllImport(CoreGraphics)] private static extern int CGGetOnlineDisplayList(uint maxDisplays, uint* displays, out uint count);
	[DllImport(CoreGraphics)] private static extern uint CGDisplayMirrorsDisplay(uint display);
	[DllImport(CoreGraphics)] private static extern NativeRect CGDisplayBounds(uint display);
	[DllImport(CoreGraphics)] private static extern nint CGDisplayCopyAllDisplayModes(uint display, nint options);
	[DllImport(CoreGraphics)] private static extern nint CGDisplayCopyDisplayMode(uint display);
	[DllImport(CoreGraphics)] private static extern nuint CGDisplayModeGetWidth(nint mode);
	[DllImport(CoreGraphics)] private static extern nuint CGDisplayModeGetHeight(nint mode);
	[DllImport(CoreGraphics)] private static extern nuint CGDisplayModeGetPixelWidth(nint mode);
	[DllImport(CoreGraphics)] private static extern nuint CGDisplayModeGetPixelHeight(nint mode);
	[DllImport(CoreGraphics)] private static extern uint CGDisplayModeGetIOFlags(nint mode);
	[DllImport(CoreGraphics)] private static extern double CGDisplayModeGetRefreshRate(nint mode);
	[DllImport(CoreFoundation)] private static extern nint CFDictionaryCreate(nint allocator, nint* keys, nint* values,
		nint count, nint keyCallbacks, nint valueCallbacks);
	[DllImport(CoreFoundation)] private static extern nint CFArrayGetCount(nint array);
	[DllImport(CoreFoundation)] private static extern nint CFArrayGetValueAtIndex(nint array, nint index);
	[DllImport(CoreFoundation)] private static extern void CFRelease(nint value);
}
