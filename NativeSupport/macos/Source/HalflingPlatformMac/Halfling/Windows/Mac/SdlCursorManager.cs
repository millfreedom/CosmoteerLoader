using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.IO;

namespace Halfling.Windows.Mac;

internal sealed class SdlCursorManager : CursorManager, IDisposable
{
	private static SdlCursorManager s_cursorOwner;

	private sealed class NativeCursor : Cursor
	{
		private readonly SdlCursorManager _manager;
		private TextureData _data;
		private nint _handle;
		private IntVector2 _nativeSize;
		private IntVector2 _nativeHotspot;
		internal SdlCursorManager Manager => _manager;

		internal NativeCursor(SdlCursorManager manager, OSCursor cursor, nint handle, IntVector2 size, IntVector2 hotspot)
			: base(size, new CreationParameters(null, cursor, hotspot, 1f))
		{
			_manager = manager;
			_handle = handle;
		}

		internal NativeCursor(SdlCursorManager manager, TextureData data, AbsolutePath filepath, IntVector2 hotspot, float scale)
			: base(data.PixelSize, new CreationParameters(filepath, null, hotspot, scale))
		{
			_manager = manager;
			_data = data;
		}

		internal nint Resolve(float scale)
		{
			if (_data == null) return _handle;
			scale *= CreateParams.Scale;
			IntVector2 nativeSize = new(Math.Max(1, (int)Math.Round(Size.X * scale)), Math.Max(1, (int)Math.Round(Size.Y * scale)));
			IntVector2 nativeHotspot = new(
				Math.Clamp((int)Math.Round(CreateParams.HotSpot.X * scale), 0, nativeSize.X - 1),
				Math.Clamp((int)Math.Round(CreateParams.HotSpot.Y * scale), 0, nativeSize.Y - 1));
			if (_handle != 0 && _nativeSize == nativeSize && _nativeHotspot == nativeHotspot) return _handle;
			if (nativeSize == Size)
			{
				return CreateHandle(_data, nativeSize, nativeHotspot);
			}
			using TextureData scaled = _data.Clone();
			scaled.Resize(nativeSize, ResizeMode.Stretch);
			return CreateHandle(scaled, nativeSize, nativeHotspot);
		}

		private nint CreateHandle(TextureData data, IntVector2 size, IntVector2 hotspot)
		{
			nint handle = 0;
			UseSurface(data, surface => handle = SdlNative.SDL_CreateColorCursor(surface, hotspot.X, hotspot.Y));
			if (handle == 0) throw new InvalidOperationException("Unable to create a color cursor: " + SdlNative.Error);
			_manager.Release(_handle);
			_manager._handles.Add(handle);
			_nativeSize = size;
			_nativeHotspot = hotspot;
			return _handle = handle;
		}

		protected override void Dispose(bool disposing)
		{
			if (CreateParams.OSCursor.HasValue) return;
			_manager._releasedHandles.Enqueue(_handle);
			_handle = 0;
			if (disposing) _data?.Dispose();
			_data = null;
		}

		~NativeCursor() => Dispose(disposing: false);
	}

	private readonly SdlWindow _window;
	private readonly HashSet<nint> _handles = new();
	private readonly ConcurrentQueue<nint> _releasedHandles = new();
	private NativeCursor _current;
	private bool _show = true;
	private bool _disposed;
	private float _scale = 1f;

	internal SdlCursorManager(SdlWindow window)
	{
		_window = window;
		_current = (NativeCursor)GetOSCursor(OSCursor.Default);
	}

	public override Cursor CurrentCursor
	{
		get => _current;
		set
		{
			ArgumentNullException.ThrowIfNull(value);
			if (value is not NativeCursor cursor || !ReferenceEquals(cursor.Manager, this))
				throw new ArgumentException("The cursor belongs to a different window.", nameof(value));
			if (ReferenceEquals(_current, value)) return;
			_current = cursor;
			ApplyCurrentCursor();
		}
	}

	public override bool ShowCursor
	{
		get => _show;
		set
		{
			if (_show == value) return;
			_show = value;
			ApplyCurrentCursor();
		}
	}

	public override float CursorScale
	{
		get => _scale;
		set
		{
			ValidateScale(value);
			if (_scale == value) return;
			_scale = value;
			ApplyCurrentCursor();
		}
	}

	internal void ApplyCurrentCursor()
	{
		if (_disposed) return;
		while (_releasedHandles.TryDequeue(out nint released))
			Release(released);
		if (!_window.IsFocused || SdlNative.SDL_GetMouseFocus() != _window.Handle)
		{
			ResetCursor();
			return;
		}
		s_cursorOwner = this;
		SetVisible(_show);
		float scale = _scale * _window.LogicalSize.X / _window.Size.X;
		nint handle = _current.Resolve(scale);
		SetCursor(handle == 0 ? SdlNative.SDL_GetDefaultCursor() : handle);
	}

	internal void ResetCursor()
	{
		if (s_cursorOwner != this) return;
		s_cursorOwner = null;
		SetCursor(SdlNative.SDL_GetDefaultCursor());
		SetVisible(true);
	}

	private static void SetVisible(bool visible)
	{
		int state = visible ? 1 : 0;
		if (SdlNative.SDL_ShowCursor(-1) != state) SdlNative.SDL_ShowCursor(state);
	}

	private static void SetCursor(nint handle)
	{
		if (SdlNative.SDL_GetCursor() != handle) SdlNative.SDL_SetCursor(handle);
	}

	protected override Cursor CreateCursor(TextureData data, bool ownsData, AbsolutePath filepath, IntVector2 hotSpot, float scale)
	{
		ValidateScale(scale);
		return new NativeCursor(this, ownsData ? data : data.Clone(), filepath, hotSpot, scale);
	}

	protected override Cursor CreateOSCursor(OSCursor osCursor)
	{
		SdlNative.SystemCursor? id = osCursor switch
		{
			OSCursor.AppStarting => SdlNative.SystemCursor.WaitArrow,
			OSCursor.Arrow or OSCursor.Default => SdlNative.SystemCursor.Arrow,
			OSCursor.Cross => SdlNative.SystemCursor.Crosshair,
			OSCursor.Hand => SdlNative.SystemCursor.Hand,
			OSCursor.IBeam => SdlNative.SystemCursor.IBeam,
			OSCursor.No => SdlNative.SystemCursor.No,
			OSCursor.Wait => SdlNative.SystemCursor.Wait,
			OSCursor.SizeNESW => SdlNative.SystemCursor.SizeNeSw,
			OSCursor.SizeNWSE => SdlNative.SystemCursor.SizeNwSe,
			OSCursor.SizeNS => SdlNative.SystemCursor.SizeNs,
			OSCursor.SizeWE => SdlNative.SystemCursor.SizeWe,
			OSCursor.SizeAll => SdlNative.SystemCursor.SizeAll,
			_ => null
		};
		IntVector2 size = new(16, 16);
		IntVector2 hotspot = IntVector2.Zero;
		nint handle = 0;
		if (id.HasValue)
		{
			handle = SdlNative.SDL_CreateSystemCursor(id.Value);
		}
		else
		{
			using TextureData image = SdlCursorGlyph.Create(osCursor, out hotspot);
			size = image.PixelSize;
			IntVector2 nativeHotspot = hotspot;
			UseSurface(image, surface => handle = SdlNative.SDL_CreateColorCursor(surface, nativeHotspot.X, nativeHotspot.Y));
		}
		if (handle == 0)
			throw new InvalidOperationException("Unable to create a system cursor: " + SdlNative.Error);
		_handles.Add(handle);
		return new NativeCursor(this, osCursor, handle, size, hotspot);
	}

	internal static void UseSurface(TextureData data, Action<nint> action)
	{
		if (data.Format != TextureFormat.B8G8R8A8)
		{
			throw new ArgumentException("SDL requires an uncompressed BGRA image.", nameof(data));
		}
		data.GetMipLevelData(0, out nint pixels, out IntVector2 size, out _, out int stride);
		nint surface = SdlNative.SDL_CreateRGBSurfaceFrom(pixels, size.X, size.Y, 32, stride,
			0x00ff0000, 0x0000ff00, 0x000000ff, 0xff000000);
		if (surface == 0) throw new InvalidOperationException("Unable to wrap BGRA pixels: " + SdlNative.Error);
		try
		{
			action(surface);
		}
		finally
		{
			SdlNative.SDL_FreeSurface(surface);
		}
	}

	private static void ValidateScale(float scale)
	{
		if (!float.IsFinite(scale) || scale <= 0) throw new ArgumentOutOfRangeException(nameof(scale));
	}

	private void Release(nint handle)
	{
		if (!_handles.Remove(handle)) return;
		if (SdlNative.SDL_GetCursor() == handle) SetCursor(SdlNative.SDL_GetDefaultCursor());
		SdlNative.SDL_FreeCursor(handle);
	}

	public void Dispose()
	{
		if (_disposed) return;
		ResetCursor();
		_disposed = true;
		foreach (Cursor cursor in this) cursor.Dispose();
		foreach (nint handle in _handles) SdlNative.SDL_FreeCursor(handle);
		_handles.Clear();
		_current = null;
	}
}
