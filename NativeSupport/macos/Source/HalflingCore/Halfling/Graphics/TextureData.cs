using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using Halfling.Geometry;
using Halfling.Logging;
using TeximpNet;
using TeximpNet.Compression;
using TeximpNet.DDS;

namespace Halfling.Graphics;

/// <summary>
/// Stores data that can be directly used by a texture.
/// Includes multiple mip level and support compression.
/// </summary>
public class TextureData : IDisposable, ICloneable<TextureData>, ICloneable
{
	/// <summary>
	/// Stores information about a particular mipmap level.
	/// </summary>
	private struct MipLevel
	{
		public nint Data;

		public IntVector2 PixelSize;

		public int ByteSize;

		public int ByteStride;

		public unsafe ref IntColor this[int x, int y] => ref *(IntColor*)(Data + y * ByteStride + (nint)x * (nint)sizeof(IntColor));
	}

	private MipLevel[] _mipLevels;

	/// <summary>
	/// Gets the format in which the texture data is stored.
	/// </summary>
	public TextureFormat Format
	{
		get
		{
			if (_mipLevels == null)
			{
				throw new ObjectDisposedException("TextureData");
			}
			return field;
		}
		private set;
	}

	/// <summary>
	/// Gets the size in pixels of the level-0 mipmap.
	/// </summary>
	public IntVector2 PixelSize
	{
		get
		{
			if (_mipLevels == null)
			{
				throw new ObjectDisposedException("TextureData");
			}
			return _mipLevels[0].PixelSize;
		}
	}

	/// <summary>
	/// Gets the number of mipmap levels of the texture.
	/// </summary>
	public int MipLevels => _mipLevels.Length;

	/// <summary>
	/// Gets or sets the color of the pixel stored at the specified pixel coordinate
	/// in the specified mipmap level. This will throw an exception if the texture data is compressed.
	/// </summary>
	public unsafe IntColor this[int x, int y, int mipLevel = 0]
	{
		get
		{
			if (_mipLevels == null)
			{
				throw new ObjectDisposedException("TextureData");
			}
			if (mipLevel < 0 || mipLevel >= MipLevels)
			{
				throw new ArgumentOutOfRangeException("mipLevel");
			}
			if (Format != TextureFormat.B8G8R8A8)
			{
				throw new InvalidOperationException("Cannot retrieve pixel color from a compressed TextureData object.");
			}
			ref MipLevel mipLvl = ref _mipLevels[mipLevel];
			if (x < 0 || x >= mipLvl.PixelSize.X)
			{
				throw new ArgumentOutOfRangeException("x");
			}
			if (y < 0 || y >= mipLvl.PixelSize.Y)
			{
				throw new ArgumentOutOfRangeException("y");
			}
			return *(IntColor*)(mipLvl.Data + y * mipLvl.ByteStride + (nint)x * (nint)sizeof(IntColor));
		}
		set
		{
			if (_mipLevels == null)
			{
				throw new ObjectDisposedException("TextureData");
			}
			if (mipLevel < 0 || mipLevel >= MipLevels)
			{
				throw new ArgumentOutOfRangeException("mipLevel");
			}
			if (Format != TextureFormat.B8G8R8A8)
			{
				throw new InvalidOperationException("Cannot set pixel color of a compressed TextureData object.");
			}
			ref MipLevel mipLvl = ref _mipLevels[mipLevel];
			if (x < 0 || x >= mipLvl.PixelSize.X)
			{
				throw new ArgumentOutOfRangeException("x");
			}
			if (y < 0 || y >= mipLvl.PixelSize.Y)
			{
				throw new ArgumentOutOfRangeException("y");
			}
			*(IntColor*)(mipLvl.Data + y * mipLvl.ByteStride + (nint)x * (nint)sizeof(IntColor)) = value;
		}
	}

	/// <summary>
	/// Creates a new TextureData object whose actual texture data will be allocated but uninitialized.
	/// </summary>
	/// <param name="pixelWidth">The width of the 0th mipmap level, in pixels.</param>
	/// <param name="pixelHeight">The height of the 0th mipmap level, in pixels.</param>
	/// <param name="mipLevels">The number of mipmap levels to create, or 0 to use the maximum number of mipmap levels for the given pixelSize.</param>
	/// <param name="format">The format in which the texture data is stored.</param>
	public TextureData(int pixelWidth, int pixelHeight, int mipLevels = 1, TextureFormat format = TextureFormat.B8G8R8A8)
		: this(new IntVector2(pixelWidth, pixelHeight), mipLevels, format)
	{
	}

	/// <summary>
	/// Creates a new TextureData object whose actual texture data will be allocated but uninitialized.
	/// </summary>
	/// <param name="pixelSize">The size of the 0th mipmap level, in pixels.</param>
	/// <param name="mipLevels">The number of mipmap levels to create, or 0 to use the maximum number of mipmap levels for the given pixelSize.</param>
	/// <param name="format">The format in which the texture data is stored.</param>
	public unsafe TextureData(IntVector2 pixelSize, int mipLevels = 1, TextureFormat format = TextureFormat.B8G8R8A8)
	{
		if (pixelSize.X <= 0 || pixelSize.Y <= 0)
		{
			throw new ArgumentOutOfRangeException("pixelSize");
		}
		if (mipLevels < 0)
		{
			throw new ArgumentOutOfRangeException("mipLevels");
		}
		if (!Enum.IsDefined(format))
		{
			throw new InvalidEnumArgumentException("format", (int)format, typeof(TextureFormat));
		}
		int maxMipLevels = CalculateMaxMipmapLevels(pixelSize);
		if (mipLevels > maxMipLevels)
		{
			throw new ArgumentOutOfRangeException("mipLevels", "mipLevels is greater than the maximum number of mipmap levels for the given pixel size.");
		}
		if (mipLevels == 0)
		{
			mipLevels = maxMipLevels;
		}
		Format = format;
		_mipLevels = new MipLevel[mipLevels];
		for (int lvl = 0; lvl < mipLevels; lvl++)
		{
			ref MipLevel mipLvl = ref _mipLevels[lvl];
			mipLvl.PixelSize = CalculateMipmapLevelSize(pixelSize, lvl);
			CalculateMipmapLevelStorageMetrics(mipLvl.PixelSize, format, out mipLvl.ByteSize, out mipLvl.ByteStride);
			mipLvl.Data = (nint)NativeMemory.AlignedAlloc((nuint)mipLvl.ByteSize, 16u);
		}
	}

	/// <summary>
	/// Creates a new TextureData object whose actual texture data will be initialized to 0.
	/// </summary>
	/// <param name="pixelSize">The size of the 0th mipmap level, in pixels.</param>
	/// <param name="mipLevels">The number of mipmap levels to create, or 0 to automatically compute the maximum number of mipmap levels for the given pixelSize.</param>
	/// <param name="format">The format in which the texture data is stored.</param>
	public unsafe static TextureData CreateEmpty(IntVector2 pixelSize, int mipLevels = 1, TextureFormat format = TextureFormat.B8G8R8A8)
	{
		TextureData ret = new TextureData(pixelSize, mipLevels, format);
		for (int lvl = 0; lvl < ret._mipLevels.Length; lvl++)
		{
			Unsafe.InitBlock((void*)ret._mipLevels[lvl].Data, 0, (uint)ret._mipLevels[lvl].ByteSize);
		}
		return ret;
	}

	/// <summary>
	/// Loads an uncompressed 1-level TextureData from the specified stream formatted as an image file.
	/// </summary>
	public static TextureData LoadFrom(Stream stream)
	{
		if (stream == null)
		{
			throw new ArgumentNullException("stream");
		}
		using Surface surface = Surface.LoadFromStream(stream);
		if (surface == null)
		{
			throw new InvalidOperationException("Error loading FreeImage surface from stream.");
		}
		if (surface.BitsPerPixel != 32 && !surface.ConvertTo(ImageConversion.To32Bits))
		{
			throw new InvalidOperationException("Could not convert FreeImage surface to 32bpp.");
		}
		TextureData ret = new TextureData(new IntVector2(surface.Width, surface.Height));
		ret.CopyFromSurface(surface, 0);
		return ret;
	}

	/// <summary>
	/// Loads an uncompressed 1-level TextureData from the specified stream formatted as an image file.
	/// </summary>
	/// <param name="postProcessParams">Any post-processing to be done on the texture data after it is loaded.</param>
	public static TextureData LoadFrom(Stream stream, PostProcessParams postProcessParams)
	{
		TextureData ret = LoadFrom(stream);
		ret.ApplyPostProcessParams(postProcessParams);
		return ret;
	}

	/// <summary>
	/// Loads an uncompressed 1-level TextureData from the specified file.
	/// </summary>
	public static TextureData LoadFrom(string filepath)
	{
		using FileStream fs = File.OpenRead(App.Platform?.ResolveAssetPath(filepath) ?? filepath);
		return LoadFrom(fs);
	}

	/// <summary>
	/// Loads an uncompressed 1-level TextureData from the specified file.
	/// </summary>
	/// <param name="postProcessParams">Any post-processing to be done on the texture data after it is loaded.</param>
	public static TextureData LoadFrom(string filepath, PostProcessParams postProcessParams)
	{
		TextureData ret = LoadFrom(filepath);
		ret.ApplyPostProcessParams(postProcessParams);
		return ret;
	}

	/// <summary>
	/// Reads raw texture data, possibly compressed and mipmapped, from the specified BinaryReader.
	/// </summary>
	public unsafe static TextureData ReadFromRaw(BinaryReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		IntVector2 level0Size = reader.ReadIntVector2();
		int mipLevels = reader.ReadUInt16();
		TextureFormat format = (TextureFormat)reader.ReadByte();
		TextureData ret = new TextureData(level0Size, mipLevels, format);
		try
		{
			for (int lvl = 0; lvl < mipLevels; lvl++)
			{
				ref MipLevel mipLvl = ref ret._mipLevels[lvl];
				reader.BaseStream.ReadExactly(new Span<byte>((void*)mipLvl.Data, mipLvl.ByteSize));
			}
			return ret;
		}
		catch
		{
			ret.Dispose();
			throw;
		}
	}

	/// <summary>
	/// Reads raw texture data, possibly compressed and mipmapped, from the specified Stream.
	/// </summary>
	public static TextureData ReadFromRaw(Stream stream)
	{
		if (stream == null)
		{
			throw new ArgumentNullException("stream");
		}
		using BinaryReader reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
		return ReadFromRaw(reader);
	}

	/// <summary>
	/// Finalizer.
	/// </summary>
	~TextureData()
	{
		Dispose();
	}

	/// <summary>
	/// Releases the unmanaged memory that was allocated by this TextureData.
	/// </summary>
	public unsafe void Dispose()
	{
		if (_mipLevels != null)
		{
			for (int lvl = 0; lvl < _mipLevels.Length; lvl++)
			{
				NativeMemory.AlignedFree((void*)_mipLevels[lvl].Data);
				_mipLevels[lvl].Data = IntPtr.Zero;
			}
			_mipLevels = null;
			GC.SuppressFinalize(this);
		}
	}

	/// <summary>
	/// Clones and returns a copy of this TextureData.
	/// </summary>
	object ICloneable.Clone()
	{
		return Clone();
	}

	/// <summary>
	/// Clones and returns a copy of this TextureData.
	/// </summary>
	public unsafe TextureData Clone()
	{
		TextureData ret = new TextureData(PixelSize, MipLevels, Format);
		for (int lvl = 0; lvl < _mipLevels.Length; lvl++)
		{
			ref MipLevel us = ref _mipLevels[lvl];
			Unsafe.CopyBlock((void*)ret._mipLevels[lvl].Data, (void*)us.Data, (uint)us.ByteSize);
		}
		return ret;
	}

	/// <summary>
	/// Outputs information that allows access to the data in a specific mipmap level.
	/// </summary>
	/// <param name="data">A pointer to the actual mipmap level data.</param>
	/// <param name="pixelSize">The width and height of the mipmap level in pixels.</param>
	/// <param name="byteSize">The total number of bytes used to store the mipmap level.</param>
	/// <param name="byteStride">The total number of bytes used to store every row of pixels or compression blocks.</param>
	public void GetMipLevelData(int mipLevel, out nint data, out IntVector2 pixelSize, out int byteSize, out int byteStride)
	{
		if (_mipLevels == null)
		{
			throw new ObjectDisposedException("TextureData");
		}
		if (mipLevel < 0 || mipLevel >= MipLevels)
		{
			throw new ArgumentOutOfRangeException("mipLevel");
		}
		ref MipLevel mipLvl = ref _mipLevels[mipLevel];
		data = mipLvl.Data;
		pixelSize = mipLvl.PixelSize;
		byteSize = mipLvl.ByteSize;
		byteStride = mipLvl.ByteStride;
	}

	/// <summary>
	/// Sets all of the pixels in all mipmap levels to the specified color.
	/// </summary>
	public void Clear(IntColor color)
	{
		for (int lvl = 0; lvl < _mipLevels.Length; lvl++)
		{
			IntVector2 size = _mipLevels[lvl].PixelSize;
			for (int y = 0; y < size.Y; y++)
			{
				for (int x = 0; x < size.X; x++)
				{
					_mipLevels[lvl][x, y] = color;
				}
			}
		}
	}

	/// <summary>
	/// Copies the entirety of the pixel data from this TextureData object to the specified TextureData object.
	/// </summary>
	/// <param name="toData">The TextureData object to which the data will be copied.</param>
	/// <param name="toLoc">The upper-left corner of the rectangular location on the TextureData to which the data will be copied.</param>
	/// <param name="fromMipLevel">The mipmap level from which the data will be copied.</param>
	/// <param name="toMipLevel">The mipmap level of the TextureData object to which the data will be copied.</param>
	public void CopyTo(TextureData toData, IntVector2 toLoc, int fromMipLevel = 0, int toMipLevel = 0)
	{
		IntRect fromRect = new IntRect(in IntVector2.Zero, in _mipLevels[fromMipLevel].PixelSize);
		CopyTo(fromRect, toData, toLoc, fromMipLevel, toMipLevel);
	}

	/// <summary>
	/// Copies a rectangular block of pixel data from this TextureData object to the specified TextureData object.
	/// </summary>
	/// <param name="fromRect">The rectangular portion of this TextureData object to copy to the other TextureData object.</param>
	/// <param name="toData">The TextureData object to which the data will be copied.</param>
	/// <param name="toLoc">The upper-left corner of the rectangular location on the TextureData to which the data will be copied.</param>
	/// <param name="fromMipLevel">The mipmap level from which the data will be copied.</param>
	/// <param name="toMipLevel">The mipmap level of the TextureData object to which the data will be copied.</param>
	public void CopyTo(IntRect fromRect, TextureData toData, IntVector2 toLoc, int fromMipLevel = 0, int toMipLevel = 0)
	{
		if (toData == null)
		{
			throw new ArgumentNullException("toData");
		}
		if (toData.Format != TextureFormat.B8G8R8A8)
		{
			throw new InvalidOperationException("Cannot copy data to a compressed TextureData.");
		}
		if (Format != TextureFormat.B8G8R8A8)
		{
			throw new InvalidOperationException("Cannot copy data from a compressed TextureData.");
		}
		if (fromMipLevel < 0 || fromMipLevel >= MipLevels)
		{
			throw new ArgumentOutOfRangeException("fromMipLevel");
		}
		GetMipLevelData(fromMipLevel, out var fromPtr, out var fromPixelSize, out var byteSize, out var fromByteStride);
		if (fromRect.X < 0 || fromRect.Width < 0 || fromRect.Right > fromPixelSize.X || fromRect.Y < 0 || fromRect.Height < 0 || fromRect.Bottom > fromPixelSize.Y)
		{
			throw new ArgumentException("The from rectangle must be entirely inside the Texture.");
		}
		toData.GetMipLevelData(toMipLevel, out var toPtr, out var toPixelSize, out byteSize, out var toByteStride);
		if (toLoc.X < 0 || toLoc.X + fromRect.Width > toPixelSize.X || toLoc.Y < 0 || toLoc.Y + fromRect.Height > toPixelSize.Y)
		{
			throw new ArgumentException("The to rectangle must be entirely inside the texture data.");
		}
		CopyRect(fromPtr, fromByteStride, fromRect, toPtr, toByteStride, toLoc);
	}

	/// <summary>
	/// Saves the data in the specified mipmap level to the specified stream using the specified file format.
	/// </summary>
	public void SaveTo(Stream stream, ImageFileFormat fileFormat, int mipLevel = 0)
	{
		if (stream == null)
		{
			throw new ArgumentNullException("stream");
		}
		if (!Enum.IsDefined(fileFormat))
		{
			throw new InvalidEnumArgumentException("fileFormat", (int)fileFormat, typeof(ImageFileFormat));
		}
		if (_mipLevels == null)
		{
			throw new ObjectDisposedException("TextureData");
		}
		if (mipLevel < 0 || mipLevel >= MipLevels)
		{
			throw new ArgumentOutOfRangeException("mipLevel");
		}
		if (Format != TextureFormat.B8G8R8A8)
		{
			throw new InvalidOperationException("Cannot save a compressed texture data to a stream.");
		}
		ImageFormat imgFormat = fileFormat switch
		{
			ImageFileFormat.Bmp => ImageFormat.BMP, 
			ImageFileFormat.Png => ImageFormat.PNG, 
			ImageFileFormat.Jpeg => ImageFormat.JPEG, 
			_ => throw new ArgumentOutOfRangeException("fileFormat", fileFormat, null), 
		};
		ref MipLevel mipLvl = ref _mipLevels[mipLevel];
		using Surface surface = new Surface(ImageType.Bitmap, 32, mipLvl.PixelSize.X, mipLvl.PixelSize.Y);
		CopyToSurface(surface, mipLevel);
		if (imgFormat == ImageFormat.JPEG)
		{
			surface.ConvertTo(ImageConversion.To24Bits);
		}
		if (!surface.SaveToStream(imgFormat, stream))
		{
			throw new InvalidOperationException("Error saving FreeImage surface to stream.");
		}
	}

	/// <summary>
	/// Saves the data in the specified mipmap level to the specified file using the specified file format.
	/// </summary>
	public void SaveTo(string filepath, ImageFileFormat fileFormat, int mipLevel = 0)
	{
		if (filepath == null)
		{
			throw new ArgumentNullException("filepath");
		}
		using FileStream fs = File.Create(filepath);
		SaveTo(fs, fileFormat, mipLevel);
	}

	/// <summary>
	/// Writes the raw texture data, including any compression and all mipmap levels, to the specified BinaryWriter.
	/// </summary>
	public unsafe void WriteToRaw(BinaryWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		if (_mipLevels == null)
		{
			throw new ObjectDisposedException("TextureData");
		}
		writer.Write(PixelSize);
		writer.Write((ushort)MipLevels);
		writer.Write((byte)Format);
		for (int lvl = 0; lvl < _mipLevels.Length; lvl++)
		{
			ref MipLevel mipLvl = ref _mipLevels[lvl];
			writer.Write((byte*)mipLvl.Data, mipLvl.ByteSize);
		}
	}

	/// <summary>
	/// Writes the raw texture data, including any compression and all mipmap levels, to the specified Stream.
	/// </summary>
	public void WriteToRaw(Stream stream)
	{
		if (stream == null)
		{
			throw new ArgumentNullException("stream");
		}
		using BinaryWriter writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
		WriteToRaw(writer);
	}

	/// <summary>
	/// Resizes the this texture so that it's 0th mipmap level is the specified size.
	/// </summary>
	public void Resize(int newWidth, int newHeight, ResizeMode mode)
	{
		Resize(new IntVector2(newWidth, newHeight), mode);
	}

	/// <summary>
	/// Resizes the this texture so that it's 0th mipmap level is the specified size.
	/// </summary>
	public void Resize(IntVector2 newSize, ResizeMode mode)
	{
		if (newSize.X <= 0 || newSize.Y <= 0)
		{
			throw new ArgumentException("New size must be positive in each dimension.", "newSize");
		}
		if (_mipLevels == null)
		{
			throw new ObjectDisposedException("TextureData");
		}
		if (Format != TextureFormat.B8G8R8A8)
		{
			throw new InvalidOperationException("Cannot modify a texture that is already compressed.");
		}
		if (MipLevels > 1)
		{
			throw new InvalidOperationException("Cannot resize texture when it already has more than 1 mipmap level.");
		}
		if (!(newSize == PixelSize))
		{
			switch (mode)
			{
			case ResizeMode.CanvasOnly:
				_ResizeCanvasOnly();
				break;
			case ResizeMode.Stretch:
				_ResizeStretch();
				break;
			default:
				throw new ArgumentOutOfRangeException("mode", mode, null);
			}
		}
		unsafe void _ResizeCanvasOnly()
		{
			ref MipLevel mipLvl = ref _mipLevels[0];
			int newByteSize = newSize.X * newSize.Y * 4;
			nint newData = (nint)NativeMemory.AlignedAlloc((nuint)newByteSize, 16u);
			if (newSize.X > mipLvl.PixelSize.X || newSize.Y > mipLvl.PixelSize.X)
			{
				Unsafe.InitBlock((void*)newData, 0, (uint)newByteSize);
			}
			int newStride = newSize.X * 4;
			for (int y = 0; y < Mathx.Min(newSize.Y, mipLvl.PixelSize.Y); y++)
			{
				nint dest = newData + y * newStride;
				nint src = mipLvl.Data + y * mipLvl.ByteStride;
				Unsafe.CopyBlock((void*)dest, (void*)src, (uint)Mathx.Min(newStride, mipLvl.ByteStride));
			}
			NativeMemory.AlignedFree((void*)mipLvl.Data);
			mipLvl.Data = newData;
			mipLvl.PixelSize = newSize;
			mipLvl.ByteSize = newByteSize;
			mipLvl.ByteStride = newStride;
		}
		unsafe void _ResizeStretch()
		{
			ref MipLevel mipLvl = ref _mipLevels[0];
			try
			{
				using Surface surface = new Surface(mipLvl.PixelSize.X, mipLvl.PixelSize.Y, hasAlpha: true);
				CopyToSurface(surface, 0);
				NativeMemory.AlignedFree((void*)mipLvl.Data);
				bool downscale = newSize.X <= mipLvl.PixelSize.X && newSize.Y <= mipLvl.PixelSize.Y;
				surface.Resize(newSize.X, newSize.Y, downscale ? ImageFilter.Lanczos3 : ImageFilter.Bilinear);
				int newByteSize = newSize.X * newSize.Y * 4;
				nint newData = (nint)NativeMemory.AlignedAlloc((nuint)newByteSize, 16u);
				mipLvl.Data = newData;
				mipLvl.PixelSize = newSize;
				mipLvl.ByteSize = newByteSize;
				mipLvl.ByteStride = newSize.X * 4;
				CopyFromSurface(surface, 0);
			}
			catch
			{
				Logger.Log($"mipLvl.PixelSize: {mipLvl.PixelSize}");
			}
		}
	}

	/// <summary>
	/// If necessary, increases the size of this texture so that each dimension is a multiple of 4, making it compatible with compression.
	/// </summary>
	public void MakeMultipleOf4()
	{
		IntVector2 newSize = new IntVector2((PixelSize.X + 3) / 4 * 4, (PixelSize.Y + 3) / 4 * 4);
		Resize(newSize, ResizeMode.CanvasOnly);
	}

	/// <summary>
	/// Performs additional processing on this TextureData as described by the specified PostProcessParams struct.
	/// </summary>
	public void ApplyPostProcessParams(PostProcessParams p)
	{
		if (_mipLevels == null)
		{
			throw new ObjectDisposedException("TextureData");
		}
		if (Format != TextureFormat.B8G8R8A8)
		{
			throw new InvalidOperationException("Cannot post-process a texture that is already compressed.");
		}
		if (p.ColorKey != default(IntColor))
		{
			ApplyColorKey(p.ColorKey);
		}
		if (p.MultiplyByAlpha)
		{
			MultiplyByAlpha();
		}
		IntVector2? resizeTo = p.ResizeTo;
		if (resizeTo.HasValue)
		{
			IntVector2 resizeTo2 = resizeTo.GetValueOrDefault();
			Resize(resizeTo2, ResizeMode.Stretch);
		}
		if (p.Compression != CompressionFormat.None)
		{
			MakeMultipleOf4();
		}
		if (p.FixTransparentColors)
		{
			FixTransparentColors();
		}
		if (p.MipLevels != 1)
		{
			CreateMipmaps(p.MipLevels, !p.MultiplyByAlpha, p.IsNormalMap);
		}
		if (p.Compression != CompressionFormat.None)
		{
			Compress(p.Compression);
		}
	}

	/// <summary>
	/// Sets every pixel of every mipmap level that matches the specified keyColor
	/// equal to the specified replaceColor. Will throw an exception if the texture format is compressed.
	/// </summary>
	public void ApplyColorKey(IntColor keyColor, IntColor replaceColor = default(IntColor))
	{
		if (_mipLevels == null)
		{
			throw new ObjectDisposedException("TextureData");
		}
		if (Format != TextureFormat.B8G8R8A8)
		{
			throw new InvalidOperationException("Cannot apply a color key a texture that is already compressed.");
		}
		for (int lvl = 0; lvl < _mipLevels.Length; lvl++)
		{
			ref MipLevel mipLvl = ref _mipLevels[lvl];
			for (int y = 0; y < mipLvl.PixelSize.Y; y++)
			{
				for (int x = 0; x < mipLvl.PixelSize.X; x++)
				{
					IntColor c = mipLvl[x, y];
					if (c == keyColor)
					{
						mipLvl[x, y] = replaceColor;
					}
				}
			}
		}
	}

	/// <summary>
	/// Multiplies the red, green, and blue color channels of every pixel of every
	/// mipmap level by their corresponding alpha channels. All values will be normalized
	/// to the range 0.0 to 1.0. Will throw an exception if the texture format is compressed.
	/// </summary>
	public void MultiplyByAlpha()
	{
		if (_mipLevels == null)
		{
			throw new ObjectDisposedException("TextureData");
		}
		if (Format != TextureFormat.B8G8R8A8)
		{
			throw new InvalidOperationException("Cannot multiply-by-alpha a texture that is already compressed.");
		}
		for (int lvl = 0; lvl < _mipLevels.Length; lvl++)
		{
			ref MipLevel mipLvl = ref _mipLevels[lvl];
			for (int y = 0; y < mipLvl.PixelSize.Y; y++)
			{
				for (int x = 0; x < mipLvl.PixelSize.X; x++)
				{
					IntColor c = mipLvl[x, y];
					c.R = (byte)(c.R * c.A / 255);
					c.G = (byte)(c.G * c.A / 255);
					c.B = (byte)(c.B * c.A / 255);
					mipLvl[x, y] = c;
				}
			}
		}
	}

	/// <summary>
	/// Sets the color of every pixel with a 0 alpha value to match the specified color.
	/// </summary>
	public void SetTransparentColors(IntColor color)
	{
		for (int lvl = 0; lvl < _mipLevels.Length; lvl++)
		{
			ref MipLevel mipLvl = ref _mipLevels[lvl];
			for (int y = 0; y < mipLvl.PixelSize.Y; y++)
			{
				for (int x = 0; x < mipLvl.PixelSize.X; x++)
				{
					ref IntColor cur = ref mipLvl[x, y];
					if (cur.A == 0)
					{
						cur = color;
					}
				}
			}
		}
	}

	/// <summary>
	/// Sets the color values of every fully-transparent pixel to the average of its neighboring pixels.
	/// This can be used to fix graphical issues when using interpolation on textures with transparent pixels.
	/// </summary>
	public void FixTransparentColors()
	{
		if (_mipLevels == null)
		{
			throw new ObjectDisposedException("TextureData");
		}
		if (Format != TextureFormat.B8G8R8A8)
		{
			throw new InvalidOperationException("Cannot fix transparent colors for a texture that is already compressed.");
		}
		for (int lvl = 0; lvl < _mipLevels.Length; lvl++)
		{
			ref MipLevel mipLvl = ref _mipLevels[lvl];
			for (int y = 0; y < mipLvl.PixelSize.Y; y++)
			{
				for (int x = 0; x < mipLvl.PixelSize.X; x++)
				{
					IntColor cur = mipLvl[x, y];
					if (cur.A == 0)
					{
						int totA = 0;
						int totR = 0;
						int totG = 0;
						int totB = 0;
						IntColor tl = _GetPixel(ref mipLvl, x - 1, y - 1);
						totA += tl.A;
						totR += tl.R * tl.A;
						totG += tl.G * tl.A;
						totB += tl.B * tl.A;
						IntColor tc = _GetPixel(ref mipLvl, x, y - 1);
						totA += tc.A;
						totR += tc.R * tc.A;
						totG += tc.G * tc.A;
						totB += tc.B * tc.A;
						IntColor tr = _GetPixel(ref mipLvl, x + 1, y - 1);
						totA += tr.A;
						totR += tr.R * tr.A;
						totG += tr.G * tr.A;
						totB += tr.B * tr.A;
						IntColor cl = _GetPixel(ref mipLvl, x - 1, y);
						totA += cl.A;
						totR += cl.R * cl.A;
						totG += cl.G * cl.A;
						totB += cl.B * cl.A;
						IntColor cr = _GetPixel(ref mipLvl, x + 1, y);
						totA += cr.A;
						totR += cr.R * cr.A;
						totG += cr.G * cr.A;
						totB += cr.B * cr.A;
						IntColor bl = _GetPixel(ref mipLvl, x - 1, y + 1);
						totA += bl.A;
						totR += bl.R * bl.A;
						totG += bl.G * bl.A;
						totB += bl.B * bl.A;
						IntColor bc = _GetPixel(ref mipLvl, x, y + 1);
						totA += bc.A;
						totR += bc.R * bc.A;
						totG += bc.G * bc.A;
						totB += bc.B * bc.A;
						IntColor br = _GetPixel(ref mipLvl, x + 1, y + 1);
						totA += br.A;
						totR += br.R * br.A;
						totG += br.G * br.A;
						totB += br.B * br.A;
						if (totA > 0)
						{
							totR /= totA;
							totG /= totA;
							totB /= totA;
						}
						mipLvl[x, y] = new IntColor((byte)totR, (byte)totG, (byte)totB, 0);
					}
				}
			}
		}
		static IntColor _GetPixel(ref MipLevel reference, int num, int num2)
		{
			if (num >= 0 && num < reference.PixelSize.X && num2 >= 0 && num2 < reference.PixelSize.Y)
			{
				return reference[num, num2];
			}
			return IntColor.Zero;
		}
	}

	/// <summary>
	/// Sets this TextureData to have the specified number of mipmap levels but does not actually fill them with data.
	/// </summary>
	public unsafe void SetMipmapLevels(int totalLevels = 0)
	{
		if (_mipLevels == null)
		{
			throw new ObjectDisposedException("TextureData");
		}
		if (totalLevels < 0)
		{
			throw new ArgumentOutOfRangeException("totalLevels");
		}
		if (Format != TextureFormat.B8G8R8A8)
		{
			throw new InvalidOperationException("Cannot create mipmaps for a texture that is already compressed.");
		}
		int maxLevels = CalculateMaxMipmapLevels(PixelSize);
		if (totalLevels > maxLevels)
		{
			throw new ArgumentOutOfRangeException("totalLevels");
		}
		if (totalLevels == 0)
		{
			totalLevels = maxLevels;
		}
		if (totalLevels > _mipLevels.Length)
		{
			MipLevel[] newLevels = new MipLevel[totalLevels];
			Array.Copy(_mipLevels, newLevels, _mipLevels.Length);
			for (int lvl = _mipLevels.Length; lvl < newLevels.Length; lvl++)
			{
				ref MipLevel mipLvl = ref newLevels[lvl];
				mipLvl.PixelSize = CalculateMipmapLevelSize(PixelSize, lvl);
				CalculateMipmapLevelStorageMetrics(mipLvl.PixelSize, Format, out mipLvl.ByteSize, out mipLvl.ByteStride);
				mipLvl.Data = (nint)NativeMemory.AlignedAlloc((nuint)mipLvl.ByteSize, 16u);
			}
			_mipLevels = newLevels;
		}
		else if (totalLevels < _mipLevels.Length)
		{
			MipLevel[] newLevels2 = new MipLevel[totalLevels];
			Array.Copy(_mipLevels, newLevels2, newLevels2.Length);
			for (int i = newLevels2.Length; i < _mipLevels.Length; i++)
			{
				NativeMemory.AlignedFree((void*)_mipLevels[i].Data);
				_mipLevels[i].Data = IntPtr.Zero;
			}
			_mipLevels = newLevels2;
		}
	}

	/// <summary>
	/// Using the current level-0 mipmap as a starting point, creates all of the additional mipmap levels up to the specified number of total levels (including level 0).
	/// Any current mipmap levels will be replaced. Will throw an exception if the texture format is compressed.
	/// </summary>
	/// <param name="totalLevels">The total number of mipmap levels that the texture should have, including level 0. Use 0 to specify that the maximum number of mipmap levels should be created.</param>
	/// <param name="weightByAlpha">If true, pixel colors will be weighted by their alpha values when averaging them together.</param>
	/// <param name="isNormalMap">If true, the texture will be treated as a normal map and will use a different calculation for computing mipmaps.</param>
	public void CreateMipmaps(int totalLevels = 0, bool weightByAlpha = true, bool isNormalMap = false)
	{
		SetMipmapLevels(totalLevels);
		for (int lvl = 1; lvl < _mipLevels.Length; lvl++)
		{
			if (isNormalMap)
			{
				_ComputeNormalsMipmap(ref _mipLevels[lvl - 1], ref _mipLevels[lvl]);
			}
			else
			{
				_ComputeMipmap(ref _mipLevels[lvl - 1], ref _mipLevels[lvl]);
			}
		}
		static Vector3 _ColorToNormal(IntColor c, out float a)
		{
			a = (float)(int)c.A / 255f;
			return new Vector3(((float)(int)c.R / 255f - 0.5f) * 2f, ((float)(int)c.G / 255f - 0.5f) * 2f, ((float)(int)c.B / 255f - 0.5f) * 2f);
		}
		void _ComputeMipmap(ref MipLevel srcLvl, ref MipLevel dstLvl)
		{
			for (int y = 0; y < dstLvl.PixelSize.Y; y++)
			{
				for (int x = 0; x < dstLvl.PixelSize.X; x++)
				{
					int sourceX = x * 2;
					int sourceXPlus1 = Mathx.Min(sourceX + 1, srcLvl.PixelSize.X - 1);
					int sourceY = y * 2;
					int sourceYPlus1 = Mathx.Min(sourceY + 1, srcLvl.PixelSize.Y - 1);
					IntColor c1 = srcLvl[sourceX, sourceY];
					IntColor c2 = srcLvl[sourceX, sourceYPlus1];
					IntColor c3 = srcLvl[sourceXPlus1, sourceY];
					IntColor c4 = srcLvl[sourceXPlus1, sourceYPlus1];
					int totalA = c1.A + c2.A + c3.A + c4.A;
					int a = totalA / 4;
					if ((totalA > 0) & weightByAlpha)
					{
						int r = (c1.R * c1.A + c2.R * c2.A + c3.R * c3.A + c4.R * c4.A) / totalA;
						int g = (c1.G * c1.A + c2.G * c2.A + c3.G * c3.A + c4.G * c4.A) / totalA;
						int b = (c1.B * c1.A + c2.B * c2.A + c3.B * c3.A + c4.B * c4.A) / totalA;
						dstLvl[x, y] = new IntColor((byte)r, (byte)g, (byte)b, (byte)a);
					}
					else
					{
						if (!weightByAlpha)
						{
							Debugger.Break();
						}
						int r2 = (c1.R + c2.R + c3.R + c4.R) / 4;
						int g2 = (c1.G + c2.G + c3.G + c4.G) / 4;
						int b2 = (c1.B + c2.B + c3.B + c4.B) / 4;
						dstLvl[x, y] = new IntColor((byte)r2, (byte)g2, (byte)b2, (byte)a);
					}
				}
			}
		}
		void _ComputeNormalsMipmap(ref MipLevel srcLvl, ref MipLevel dstLvl)
		{
			for (int y = 0; y < dstLvl.PixelSize.Y; y++)
			{
				for (int x = 0; x < dstLvl.PixelSize.X; x++)
				{
					int sourceX = x * 2;
					int sourceXPlus1 = Mathx.Min(sourceX + 1, srcLvl.PixelSize.X - 1);
					int sourceY = y * 2;
					int sourceYPlus1 = Mathx.Min(sourceY + 1, srcLvl.PixelSize.Y - 1);
					IntColor c1 = srcLvl[sourceX, sourceY];
					IntColor c2 = srcLvl[sourceX, sourceYPlus1];
					IntColor c3 = srcLvl[sourceXPlus1, sourceY];
					IntColor c4 = srcLvl[sourceXPlus1, sourceYPlus1];
					Vector3 n1 = _ColorToNormal(c1, out var a1);
					Vector3 n2 = _ColorToNormal(c2, out var a2);
					Vector3 n3 = _ColorToNormal(c3, out var a3);
					Vector3 n4 = _ColorToNormal(c4, out var a4);
					float totalA = a1 + a2 + a3 + a4;
					float a5 = totalA / 4f;
					if ((totalA > 0f) & weightByAlpha)
					{
						float avgLength = (n1.Length * a1 + n2.Length * a2 + n3.Length * a3 + n4.Length * a4) / totalA;
						Vector3 nrml = (n1 * a1 + n2 * a2 + n3 * a3 + n4 * a4).Normalize() * avgLength;
						dstLvl[x, y] = _NormalToColor(nrml, a5);
					}
					else
					{
						float avgLength2 = (n1.Length + n2.Length + n3.Length + n4.Length) / 4f;
						Vector3 nrml2 = (n1 + n2 + n3 + n4).Normalize() * avgLength2;
						dstLvl[x, y] = _NormalToColor(nrml2, a5);
					}
				}
			}
		}
		static IntColor _NormalToColor(Vector3 n, float a)
		{
			return new IntColor((byte)((n.X + 1f) / 2f * 255f), (byte)((n.Y + 1f) / 2f * 255f), (byte)((n.Z + 1f) / 2f * 255f), (byte)(a * 255f));
		}
	}

	/// <summary>
	/// Compresses the texture using the specified format and quality.
	/// </summary>
	public unsafe void Compress(CompressionFormat compression)
	{
		if (_mipLevels == null)
		{
			throw new ObjectDisposedException("TextureData");
		}
		if (Format != TextureFormat.B8G8R8A8)
		{
			throw new InvalidOperationException("Cannot compress a texture that is already compressed.");
		}
		if (compression == CompressionFormat.None)
		{
			return;
		}
		TextureFormat format = compression switch
		{
			CompressionFormat.NoAlpha or CompressionFormat.AlphaCutout => TextureFormat.BC1,
			CompressionFormat.FullAlpha or CompressionFormat.NormalMap => TextureFormat.BC3,
			_ => throw new ArgumentOutOfRangeException(nameof(compression)),
		};
		if (PixelSize.X % 4 != 0 || PixelSize.Y % 4 != 0)
		{
			throw new InvalidOperationException("Cannot compress a texture whose width or height is not a multiple of 4.");
		}

		var pool = App.Platform?.TextureCompressionPool;
		int workerCount = pool?.WorkerCount ?? 1;
		var encoderFormat = compression switch
		{
			CompressionFormat.NoAlpha => TeximpNet.Compression.CompressionFormat.DXT1,
			CompressionFormat.AlphaCutout => TeximpNet.Compression.CompressionFormat.DXT1a,
			CompressionFormat.FullAlpha => TeximpNet.Compression.CompressionFormat.DXT5,
			CompressionFormat.NormalMap => TeximpNet.Compression.CompressionFormat.DXT5n,
			_ => throw new ArgumentOutOfRangeException(nameof(compression)),
		};
		using var compressed = new TextureData(PixelSize, MipLevels, format);
		var chunks = new List<(int Level, int Row, int Height)>();
		for (int level = 0; level < _mipLevels.Length; level++)
		{
			IntVector2 size = _mipLevels[level].PixelSize;
			int rowsPerChunk = GetCompressionChunkRows(size, workerCount);
			for (int row = 0; row < size.Y; row += rowsPerChunk)
			{
				chunks.Add((level, row, Math.Min(rowsPerChunk, size.Y - row)));
			}
		}

		if (pool != null)
		{
			pool.Run(chunks.Count, CompressAtIndex);
		}
		else
		{
			using Compressor compressor = TextureCompressionPool.CreateCompressor();
			for (int index = 0; index < chunks.Count; index++)
			{
				CompressAtIndex(compressor, index);
			}
		}
		(_mipLevels, compressed._mipLevels) = (compressed._mipLevels, _mipLevels);
		Format = format;

		void CompressAtIndex(Compressor compressor, int index)
		{
			var (level, row, height) = chunks[index];
			if (compressor.Compression.Format != encoderFormat)
			{
				compressor.Compression.Format = encoderFormat;
			}
			CompressChunk(compressor, _mipLevels[level], compressed._mipLevels[level], row, height);
		}
	}

	private static int GetCompressionChunkRows(IntVector2 size, int workerCount)
	{
		const int minimumPixelsPerChunk = 16 * 1024;
		int chunkBudget = Math.Max(minimumPixelsPerChunk, 1024 * 1024 / workerCount);
		int maxRows = Math.Max(4, Mathx.MultipleFloor(chunkBudget / size.X, 4));
		int minRows = Mathx.MultipleCeiling((minimumPixelsPerChunk - 1) / size.X + 1, 4);
		int rowsForAllWorkers = Mathx.MultipleCeiling((size.Y - 1) / workerCount + 1, 4);
		// Divide medium-sized textures even when they fit in a single maximum-size chunk.
		return Math.Min(maxRows, Math.Max(minRows, rowsForAllWorkers));
	}

	private static unsafe void CompressChunk(Compressor compressor, MipLevel source, MipLevel destination, int row, int height)
	{
		int width = source.PixelSize.X;
		compressor.Input.SetTextureLayout(TextureType.Texture2D, width, height);
		nint sourceStart = source.Data + row * source.ByteStride;
		compressor.Input.SetMipmapData(sourceStart, isBGRA: true,
			new ImageInfo(width, height, 1, 0, 0, source.ByteStride, source.ByteStride * height));
		if (!compressor.Process(out var dds))
		{
			throw new InvalidOperationException("Texture compression failed.");
		}
		using (dds)
		{
			MipData data = dds.MipChains[0][0];
			int expectedSize = (height + 3) / 4 * destination.ByteStride;
			if (data.SizeInBytes != expectedSize)
			{
				throw new InvalidOperationException("Texture compression returned an unexpected block count.");
			}
			nint destinationStart = destination.Data + (row / 4) * destination.ByteStride;
			Unsafe.CopyBlock((void*)destinationStart, (void*)data.Data, (uint)expectedSize);
		}
	}

	/// <summary>
	/// Returns the size in pixels of the specified mipmap level.
	/// </summary>
	public IntVector2 GetPixelSize(int mipLevel)
	{
		if (mipLevel < 0 || mipLevel >= MipLevels)
		{
			throw new ArgumentOutOfRangeException("mipLevel");
		}
		return _mipLevels[mipLevel].PixelSize;
	}

	/// <summary>
	/// Returns the size in bytes of the specified mipmap level.
	/// </summary>
	public long GetByteSize(int mipLevel)
	{
		if (mipLevel < 0 || mipLevel >= MipLevels)
		{
			throw new ArgumentOutOfRangeException("mipLevel");
		}
		return _mipLevels[mipLevel].ByteSize;
	}

	/// <summary>
	/// Returns the total size in bytes for all mipmap levels combined.
	/// </summary>
	public long GetByteSize()
	{
		long total = 0L;
		for (int i = 0; i < MipLevels; i++)
		{
			total += _mipLevels[i].ByteSize;
		}
		return total;
	}

	/// <summary>
	/// Returns the maximum number of mipmap levels for a texture of the specified size.
	/// </summary>
	public static int CalculateMaxMipmapLevels(IntVector2 pixelSize)
	{
		if (pixelSize.X <= 0 || pixelSize.Y <= 0)
		{
			throw new ArgumentOutOfRangeException("pixelSize");
		}
		return Mathx.Max(Mathx.Log2(pixelSize.X) + 1, Mathx.Log2(pixelSize.Y) + 1);
	}

	/// <summary>
	/// Returns the pixel size of the specified mipmap level based on the specified size of level 0.
	/// </summary>
	public static IntVector2 CalculateMipmapLevelSize(IntVector2 level0PixelSize, int mipLevel)
	{
		if (level0PixelSize.X <= 0 || level0PixelSize.Y <= 0)
		{
			throw new ArgumentOutOfRangeException("level0PixelSize");
		}
		if (mipLevel < 0 || mipLevel >= CalculateMaxMipmapLevels(level0PixelSize))
		{
			throw new ArgumentOutOfRangeException("mipLevel");
		}
		return new IntVector2(Mathx.Max(1, level0PixelSize.X >> mipLevel), Mathx.Max(1, level0PixelSize.Y >> mipLevel));
	}

	/// <summary>
	/// Given the specified size of a mipmap level in pixels and its format, outputs
	/// the number of bytes required to store that mipmap level and the stride of a single
	/// row of pixels or compression blocks.
	/// </summary>
	public static void CalculateMipmapLevelStorageMetrics(IntVector2 pixelSize, TextureFormat format, out int byteSize, out int byteStride)
	{
		if (pixelSize.X <= 0 || pixelSize.Y <= 0)
		{
			throw new ArgumentOutOfRangeException("pixelSize");
		}
		if (!Enum.IsDefined(format))
		{
			throw new InvalidEnumArgumentException("format", (int)format, typeof(TextureFormat));
		}
		switch (format)
		{
		case TextureFormat.B8G8R8A8:
			byteStride = pixelSize.X * 4;
			byteSize = pixelSize.Y * byteStride;
			break;
		case TextureFormat.BC1:
			byteStride = (pixelSize.X + 3) / 4 * 8;
			byteSize = (pixelSize.Y + 3) / 4 * byteStride;
			break;
		case TextureFormat.BC3:
			byteStride = (pixelSize.X + 3) / 4 * 16;
			byteSize = (pixelSize.Y + 3) / 4 * byteStride;
			break;
		default:
			throw new ArgumentOutOfRangeException("format", format, null);
		}
	}

	/// <summary>
	/// Copies a rectangular region from one block of memory to another.
	/// </summary>
	public unsafe static void CopyRect(nint fromPtr, int fromStride, IntRect fromRect, nint toPtr, int toStride, IntVector2 toLoc)
	{
		if (fromStride == toStride && fromRect.X == 0 && fromRect.Width * sizeof(IntColor) == fromStride)
		{
			nint from = fromPtr + fromRect.Y * fromStride;
			nint to = toPtr + toLoc.Y * toStride;
			uint bytes = (uint)(fromStride * fromRect.Height);
			Unsafe.CopyBlock((void*)to, (void*)from, bytes);
			return;
		}
		nint from2 = fromPtr + fromRect.Y * fromStride + fromRect.X * sizeof(IntColor);
		nint to2 = toPtr + toLoc.Y * toStride + toLoc.X * sizeof(IntColor);
		uint bytes2 = (uint)(fromRect.Width * sizeof(IntColor));
		for (int y = 0; y < fromRect.Height; y++)
		{
			Unsafe.CopyBlock((void*)to2, (void*)from2, bytes2);
			from2 += fromStride;
			to2 += toStride;
		}
	}

	/// <summary>
	/// Copies the data from the specified FreeImage Surface into the specified mipmap level.
	/// </summary>
	private unsafe void CopyFromSurface(Surface surface, int mipLevel)
	{
		ref MipLevel mipLvl = ref _mipLevels[mipLevel];
		for (int y = 0; y < mipLvl.PixelSize.Y; y++)
		{
			void* dest = (void*)(mipLvl.Data + y * mipLvl.ByteStride);
			void* src = (void*)(surface.DataPtr + (surface.Height - y - 1) * surface.Pitch);
			Unsafe.CopyBlock(dest, src, (uint)(mipLvl.PixelSize.X * 4));
		}
	}

	/// <summary>
	/// Copies the data from the specified mipmap level into the specified FreeImage surface.
	/// </summary>
	private unsafe void CopyToSurface(Surface surface, int mipLevel)
	{
		ref MipLevel mipLvl = ref _mipLevels[mipLevel];
		for (int y = 0; y < mipLvl.PixelSize.Y; y++)
		{
			void* dest = (void*)(surface.DataPtr + (surface.Height - y - 1) * surface.Pitch);
			void* src = (void*)(mipLvl.Data + y * mipLvl.ByteStride);
			Unsafe.CopyBlock(dest, src, (uint)(mipLvl.PixelSize.X * 4));
		}
	}
}
