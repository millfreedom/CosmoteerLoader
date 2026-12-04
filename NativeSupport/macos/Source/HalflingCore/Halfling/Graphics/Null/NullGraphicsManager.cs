using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Halfling.Geometry;
using Halfling.Graphics.Text;
using Halfling.IO;
using Halfling.Windows;

namespace Halfling.Graphics.Null;

/// <summary>
/// Implementation of GraphicsManager that doesn't actually render anything.
/// </summary>
public class NullGraphicsManager : GraphicsManager
{
	/// <summary>
	/// Null implementation of Texture.
	/// </summary>
	private class NullTexture : Texture
	{
		private readonly NullGraphicsManager _gfx;

		private TextureData _data;

		/// <summary>
		/// Gets or sets the pixel at the specified coordinates.
		/// </summary>
		public override IntColor this[int x, int y, int mipLevel = 0]
		{
			get
			{
				return _data[x, y, mipLevel];
			}
			set
			{
				_data[x, y, mipLevel] = value;
			}
		}

		/// <summary>
		/// Gets the pixel size of this Texture as stored in video memory.
		/// </summary>
		public override IntVector2 ActualSize => _data?.PixelSize ?? default(IntVector2);

		/// <summary>
		/// Gets the number of mipmap levels created for this Texture.
		/// </summary>
		public override int MipLevels => _data.MipLevels;

		/// <summary>
		/// Gets or sets how this texture is sampled.
		/// </summary>
		public override TextureSampleMode SampleMode { get; set; } = TextureSampleMode.Linear;

		/// <summary>
		/// Gets or sets how texture U coordinates are used to lookup a particular sample in this texture.
		/// </summary>
		public override TextureUVMode UMode { get; set; }

		/// <summary>
		/// Gets or sets how texture V coordinates are used to lookup a particular sample in this texture.
		/// </summary>
		public override TextureUVMode VMode { get; set; }

		/// <summary>
		/// Gets or sets the debug name for this texture. May be useful to identify the texture in graphics debugging tools.
		/// </summary>
		public override string? DebugName { get; set; }

		/// <summary>
		/// Creates a new NullTexture.
		/// </summary>
		public NullTexture(NullGraphicsManager gfx, TextureData data, bool ownsData, CreationParameters createParams, PerformanceMode perfMode, IntVector2 sourceSize)
			: base(createParams, perfMode, sourceSize)
		{
			_gfx = gfx;
			_data = (ownsData ? data : data.Clone());
			SourceSize = sourceSize;
		}

		/// <summary>
		/// Finalizer.
		/// </summary>
		~NullTexture()
		{
			Dispose(disposing: false);
		}

		/// <summary>
		/// Releases the video memory allocated by this Texture.
		/// </summary>
		protected override void Dispose(bool disposing)
		{
			base.Dispose(disposing);
			_data.Dispose();
		}

		/// <summary>
		/// Returns an exact copy of this Texture.
		/// </summary>
		/// <param name="perfMode">Specifies how modifications to the returned Texture should be optimized.</param>
		public override Texture Clone(PerformanceMode perfMode)
		{
			return new NullTexture(_gfx, _data, ownsData: false, CreateParams, perfMode, SourceSize);
		}

		/// <summary>
		/// Changes the pixel dimensions of this texture.
		/// </summary>
		/// <param name="newSize">The new size of this texture, or null to use the existing size.</param>
		/// <param name="newMipLevels">The new number of mip levels, or null to use the existing number.</param>
		/// <param name="keepData">Whether the existing pixel data should be kept.</param>
		public override void Resize(IntVector2? newSize, int? newMipLevels, bool keepData)
		{
			if (keepData)
			{
				if (newSize.HasValue)
				{
					IntVector2 s = newSize.GetValueOrDefault();
					if (s != ActualSize)
					{
						_data.Resize(s, ResizeMode.CanvasOnly);
					}
				}
				if (newMipLevels.HasValue)
				{
					int m = newMipLevels.GetValueOrDefault();
					if (m != MipLevels)
					{
						_data.SetMipmapLevels(m);
					}
				}
			}
			else
			{
				_data.Dispose();
				_data = new TextureData(newSize ?? ActualSize, newMipLevels ?? MipLevels);
			}
		}

		/// <summary>
		/// Reloads the contents of this texture from the specified TextureData object, which may include resizing it.
		/// </summary>
		public override void Reload(TextureData data)
		{
			_data.Dispose();
			_data = data.Clone();
		}

		/// <summary>
		/// Returns a pointer that can be used to read and/or write the contents of this Texture.
		/// The returned pointer is only guaranteed to be valid until the next time this Texture
		/// is used, such as being used to render geometry or being set as a shader constant.
		/// </summary>
		/// <param name="mipLevel">Which mipmap level's pointer should be returned.</param>
		/// <param name="strideBytes">The size in bytes of each row of pixels. This is not necessarily equal to ActualSize.X * sizeof(IntColor) and may be larger.</param>
		/// <param name="readOnly">If true, the caller promises not to modify the returned data.</param>
		public unsafe override nint GetUnsafeTempPointer(int mipLevel, out int strideBytes, bool readOnly)
		{
			strideBytes = GetMipLevelSize(mipLevel).X * sizeof(IntColor);
			_data.GetMipLevelData(mipLevel, out var ret, out var _, out var _, out strideBytes);
			return ret;
		}

		/// <summary>
		/// Returns the actual size of the specified mipmap level.
		/// </summary>
		public override IntVector2 GetMipLevelSize(int mipLevel)
		{
			_data.GetMipLevelData(mipLevel, out var _, out var ret, out var _, out var _);
			return ret;
		}

		/// <summary>
		/// Returns the GraphicsManager that owns this Texture.
		/// </summary>
		protected override GraphicsManager GetGraphicsManager()
		{
			return _gfx;
		}
	}

	/// <summary>
	/// Null implementation of TextureFactory.
	/// </summary>
	private class NullTextureFactory : TextureFactory
	{
		private readonly NullGraphicsManager _gfx;

		/// <summary>
		/// Creates a new NullGraphicsFactory.
		/// </summary>
		public NullTextureFactory(NullGraphicsManager gfx)
		{
			_gfx = gfx;
		}

		/// <summary>
		/// Creates a Texture from the specified TextureData.
		/// </summary>
		/// <param name="data">The TextureData object containing the data for the texture.</param>
		/// <param name="ownsData">If true, the caller is done with the data and the texture can use it directly without making a copy first.</param>
		/// <param name="createParams">The parameters that were used to create the texture.</param>
		/// <param name="sampleMode">How the texture is sampled.</param>
		/// <param name="uMode">How texture U coordinates are used to lookup a particular sample on the texture.</param>
		/// <param name="vMode">How texture V coordinates are used to lookup a particular sample on the texture.</param>
		/// <param name="perfMode">Specifies how modifications to the Texture should be optimized. This cannot be DynamicStreaming.</param>
		/// <param name="sourceSize">The size of the original image source, before it was possibly upscaled to the next-nearest power of 2.</param>
		protected override Texture CreateTexture(TextureData data, bool ownsData, Texture.CreationParameters createParams, TextureSampleMode sampleMode, TextureUVMode uMode, TextureUVMode vMode, PerformanceMode perfMode, IntVector2 sourceSize)
		{
			return new NullTexture(_gfx, data, ownsData, createParams, perfMode, sourceSize)
			{
				SampleMode = sampleMode,
				UMode = uMode,
				VMode = vMode
			};
		}
	}

	/// <summary>
	/// Null implementation of RenderTarget.
	/// </summary>
	private class NullRenderTarget : RenderTarget
	{
		private readonly NullGraphicsManager _gfx;

		private IntVector2 _actualSize;

		private int _mipLevels;

		/// <summary>
		/// Gets the pixel size of this Texture as stored in video memory.
		/// </summary>
		public override IntVector2 ActualSize => _actualSize;

		/// <summary>
		/// Gets the number of mipmap levels created for this Texture.
		/// </summary>
		public override int MipLevels => _mipLevels;

		/// <summary>
		/// Gets whether this RenderTarget has a depth+stencil buffer.
		/// </summary>
		public override bool HasDepthStencil { get; }

		/// <summary>
		/// Gets or sets how this texture is sampled.
		/// </summary>
		public override TextureSampleMode SampleMode { get; set; } = TextureSampleMode.Linear;

		/// <summary>
		/// Gets or sets how texture U coordinates are used to lookup a particular sample in this texture.
		/// </summary>
		public override TextureUVMode UMode { get; set; }

		/// <summary>
		/// Gets or sets how texture V coordinates are used to lookup a particular sample in this texture.
		/// </summary>
		public override TextureUVMode VMode { get; set; }

		/// <summary>
		/// Gets or sets the debug name for this texture. May be useful to identify the texture in graphics debugging tools.
		/// </summary>
		public override string? DebugName { get; set; }

		/// <summary>
		/// Creates a new NullRenderTarget of the specified size.
		/// </summary>
		public NullRenderTarget(NullGraphicsManager gfx, IntVector2 size, bool depthStencil, int mipLevels)
			: base(size)
		{
			_gfx = gfx;
			_actualSize = size;
			HasDepthStencil = depthStencil;
			_mipLevels = mipLevels;
		}

		/// <summary>
		/// Generates all mipmap levels based on level 0.
		/// </summary>
		public override void GenerateMipLevels()
		{
		}

		/// <summary>
		/// Configures this RenderTarget to use the depth+stencil buffer of the specified RenderTarget.
		/// </summary>
		public override void LinkDepthStencilTo(RenderTarget target)
		{
		}

		/// <summary>
		/// Configures this RenderTarget to use the depth+stencil buffer of the back buffer.
		/// </summary>
		public override void LinkDepthStencilToBackBuffer()
		{
		}

		/// <summary>
		/// Changes the pixel dimensions of this texture.
		/// </summary>
		/// <param name="newSize">The new size of this texture, or null to use the existing size.</param>
		/// <param name="newMipLevels">The new number of mip levels, or null to use the existing number.</param>
		/// <param name="keepData">Whether the existing pixel data should be kept.</param>
		public override void Resize(IntVector2? newSize, int? newMipLevels, bool keepData)
		{
			if (newSize.HasValue)
			{
				IntVector2 s = newSize.GetValueOrDefault();
				if (s.X < 1 || s.Y < 1)
				{
					throw new ArgumentOutOfRangeException("newSize");
				}
				_actualSize = s;
			}
			if (newMipLevels.HasValue)
			{
				int m = newMipLevels.GetValueOrDefault();
				if (m < 1 || m > TextureData.CalculateMaxMipmapLevels(_actualSize))
				{
					throw new ArgumentOutOfRangeException("newMipLevels");
				}
				_mipLevels = m;
			}
		}

		/// <summary>
		/// Not supported for null render targets.
		/// </summary>
		public override nint GetUnsafeTempPointer(int mipLevel, out int strideBytes, bool readOnly)
		{
			throw new NotSupportedException();
		}

		/// <summary>
		/// Copies a rectangular portion of this RenderTarget to the specified RenderTarget.
		/// The copy is done entirely on the GPU and is thus very fast.
		/// </summary>
		/// <param name="target">The RenderTarget to which this RenderTarget should be copied. The size of the RenderTarget must be at least 'sourceRect.Size + destLoc'.</param>
		/// <param name="sourceRect">The rectangular portion of this RenderTarget to copy.</param>
		/// <param name="destLoc">The location on the RenderTaret to which the upper-left location of the source rectangle of this RenderTarget will be copied.</param>
		/// <param name="copyRgba">If true, the contents of this RenderTarget's RGBA buffer will be copied to the RenderTarget's RGBA buffer.</param>
		/// <param name="copyDepthStencil">If true, the contents of this RenderTarget's depth/stencil buffer will be copied to the RenderTarget's depth/stencil buffer.</param>
		public override void CopyTo(RenderTarget target, IntRect sourceRect, IntVector2 destLoc, bool copyRgba = true, bool copyDepthStencil = false)
		{
		}

		/// <summary>
		/// Returns the actual size of the specified mipmap level.
		/// </summary>
		public override IntVector2 GetMipLevelSize(int mipLevel)
		{
			if (mipLevel != 0)
			{
				throw new ArgumentOutOfRangeException("mipLevel");
			}
			return TextureData.CalculateMipmapLevelSize(ActualSize, mipLevel);
		}

		/// <summary>
		/// Returns the GraphicsManager that owns this Texture.
		/// </summary>
		protected override GraphicsManager GetGraphicsManager()
		{
			return _gfx;
		}
	}

	/// <summary>
	/// Null implementation of Font.
	/// </summary>
	private class NullFont : Font
	{
		/// <summary>
		/// Gets the texture that is used to render this font's characters.
		/// </summary>
		public override Texture Texture { get; }

		/// <summary>
		/// Creates a new NullFont.
		/// </summary>
		public NullFont(NullGraphicsManager gfx)
		{
			Texture = gfx.Textures.Create(IntVector2.One, 1);
		}

		/// <summary>
		/// Releases the unmanaged resources allocated by this Font.
		/// </summary>
		protected override void Dispose(bool disposing)
		{
			Texture.Dispose();
		}

		/// <summary>
		/// Preloads the specified characters so that there will be no delays when the characters are used for the first time.
		/// </summary>
		public override void PreloadCharacters(IEnumerable<char> chars, int pixelSize, FontStyle style)
		{
		}

		/// <summary>
		/// Outputs the UV coordinate rectangle and pixel dimensions for the specified character of the specified pixel size and font style.
		/// The character will be written to the atlas texture if necessary.
		/// </summary>
		public override void GetCharacterInfo(int pass, char c, out Rect uvRect, out IntVector2 baseSize, out GlyphPadding effectPadding, out IntVector2 offset, int pixelSize = 16, FontStyle style = FontStyle.Regular)
		{
			uvRect = default;
			baseSize = new IntVector2(pixelSize, pixelSize);
			effectPadding = default;
			offset = default;
		}

		/// <summary>
		/// Returns the number of pixels to add to the X position of c2 depending on the previous character c1.
		/// The kerning value will typically be 0 or negative.
		/// </summary>
		public override int GetKerningValue(int pass, char? c1, char c2, int pixelSize = 16, FontStyle style = FontStyle.Regular)
		{
			return 0;
		}

		/// <summary>
		/// Returns the line height in pixels of this font at the specified pixel size and font style.
		/// </summary>
		public override int GetLineHeight(int pixelSize = 16, FontStyle style = FontStyle.Regular)
		{
			return pixelSize;
		}
	}

	/// <summary>
	/// Null implementation of FontFactory.
	/// </summary>
	private class NullFontFactory : FontFactory
	{
		private readonly NullGraphicsManager _gfx;

		/// <summary>
		/// Creates the NullFontFactory for the specified NullGraphicsManager.
		/// </summary>
		public NullFontFactory(NullGraphicsManager gfx)
		{
			if (gfx == null)
			{
				throw new ArgumentNullException("gfx");
			}
			_gfx = gfx;
		}

		/// <summary>
		/// Loads a Font from an existing font file.
		/// </summary>
		protected override Font LoadImpl(params string[] files)
		{
			return new NullFont(_gfx);
		}

		/// <summary>
		/// Creates a generic font using the operating system's default font.
		/// </summary>
		protected override Font CreateGenericImpl()
		{
			return new NullFont(_gfx);
		}
	}

	/// <summary>
	/// Null implementation of GraphicsArray.
	/// </summary>
	private class NullGraphicsArray<T> : GraphicsArray<T> where T : unmanaged
	{
		private const nuint ALIGNMENT = 16u;

		private unsafe T* _data;

		private int _size;

		/// <summary>
		/// Reads or writes the primitive at the specified index.
		/// </summary>
		public override T this[int i]
		{
			get
			{
				return GetRef(i, readOnly: true);
			}
			set
			{
				GetRef(i) = value;
			}
		}

		/// <summary>
		/// Gets the number of primitives that this GraphicsArray can hold without resizing.
		/// </summary>
		public override int Size => _size;

		/// <summary>
		/// Gets or sets the debug name for this array. May be useful to identify the array in graphics debugging tools.
		/// </summary>
		public override string? DebugName { get; set; }

		/// <summary>
		/// Creates a new NullGraphicsArray of the specified size.
		/// </summary>
		public NullGraphicsArray(int size, PerformanceMode perfMode)
			: base(perfMode)
		{
			Resize(size, keepData: false);
		}

		/// <summary>
		/// Creates a new NullGraphicsArray with the specified initial data.
		/// </summary>
		public unsafe NullGraphicsArray(T[] initData, PerformanceMode perfMode)
			: this(initData.Length, perfMode)
		{
			initData.CopyTo(new Span<T>(_data, _size));
		}

		/// <summary>
		/// Finalizer.
		/// </summary>
		~NullGraphicsArray()
		{
			Dispose(disposing: false);
		}

		/// <summary>
		/// Releases the video memory allocated by this GraphicsArray.
		/// </summary>
		protected unsafe override void Dispose(bool disposing)
		{
			base.Dispose(disposing);
			NativeMemory.AlignedFree(_data);
			_data = null;
			_size = 0;
			GC.SuppressFinalize(this);
		}

		/// <summary>
		/// Returns a modifiable reference to the primitive at the specified index.
		/// </summary>
		/// <param name="readOnly">If true, the caller promises not to modify the returned data.</param>
		public unsafe override ref T GetRef(int index, bool readOnly = false)
		{
			if ((uint)index >= (uint)_size)
			{
				throw new ArgumentOutOfRangeException("index");
			}
			return ref _data[index];
		}

		/// <summary>
		/// Resizes this GraphicsArray to the specified size.
		/// If the new size is greater than the current, then the new primitives will be initialized to their default values.
		/// If the new size is smaller than the current, then the primitives on the end of this QuadArray will be removed.
		/// </summary>
		/// <param name="keepData">If true, the existing data will be kept. If false, the existing data will be thrown away, which can improve performance.</param>
		public unsafe override void Resize(int size, bool keepData = true)
		{
			if (size < 0)
			{
				throw new ArgumentOutOfRangeException("size");
			}
			nuint newBytes = (nuint)size * (nuint)sizeof(T);
			if (keepData)
			{
				_data = (T*)NativeMemory.AlignedRealloc(_data, newBytes, 16u);
				if (size > _size)
				{
					new Span<T>(_data + _size, size - _size).Clear();
				}
			}
			else
			{
				NativeMemory.AlignedFree(_data);
				_data = (T*)NativeMemory.AlignedAlloc(newBytes, 16u);
				new Span<T>(_data, size).Clear();
			}
			_size = size;
		}

		/// <summary>
		/// Returns a pointer that can be used to read and/or write the contents of this GraphicsArray.
		/// The returned pointer is only guaranteed to be valid until the next time this GraphicsArray
		/// is used to render geometry.
		/// </summary>
		/// <param name="readOnly">If true, the caller promises not to modify the returned data.</param>
		public unsafe override T* GetUnsafeTempPointer(bool readOnly)
		{
			return _data;
		}
	}

	/// <summary>
	/// Null implementation of Shader.
	/// </summary>
	private class NullShader : Shader
	{
		private static readonly List<ShaderConstant> s_constants = new List<ShaderConstant>();

		private readonly NullGraphicsManager _gfx;

		/// <summary>
		/// Gets the constants available to be set for this Shader.
		/// </summary>
		public override IReadOnlyList<ShaderConstant> Constants => s_constants;

		/// <summary>
		/// Gets or sets the debug name for this shader. May be useful to identify the shader in graphics debugging tools.
		/// </summary>
		public override string? DebugName { get; set; }

		/// <summary>
		/// Creates a new NullShader.
		/// </summary>
		public NullShader(NullGraphicsManager gfx, AbsolutePath? filepath, string vertexEntryPoint, string pixelEntryPoint, string geometryEntryPoint)
			: base(new CreationParameters(filepath, vertexEntryPoint, pixelEntryPoint, geometryEntryPoint))
		{
			_gfx = gfx;
		}

		/// <summary>
		/// Returns the constant matching the specified ID and type.
		/// </summary>
		public override ShaderConstant GetConstant(ShaderConstantID id, ShaderConstantType type)
		{
			throw new KeyNotFoundException();
		}

		/// <summary>
		/// Attempts to retrieve the constant matching the specified ID and type.
		/// </summary>
		public override bool TryGetConstant(ShaderConstantID id, ShaderConstantType type, [MaybeNullWhen(false)] out ShaderConstant sc)
		{
			sc = null;
			return false;
		}

		/// <summary>
		/// Returns whether this Shader defines a constant of the specified ID and type.
		/// </summary>
		public override bool DefinesConstant(ShaderConstantID id, ShaderConstantType type)
		{
			return false;
		}

		/// <summary>
		/// Returns the GraphicsManager that owns this Shader.
		/// </summary>
		protected override GraphicsManager GetGraphicsManager()
		{
			return _gfx;
		}
	}

	/// <summary>
	/// Null implementation of ShaderFactory.
	/// </summary>
	private class NullShaderFactory : ShaderFactory
	{
		private readonly NullGraphicsManager _gfx;

		/// <summary>
		/// Creates a new NullShaderFactory.
		/// </summary>
		public NullShaderFactory(NullGraphicsManager gfx)
		{
			_gfx = gfx;
		}

		/// <summary>
		/// Creates a new vertex and pixel Shader by compiling it from the specified source file.
		/// </summary>
		/// <param name="filepath">The source code file from which the shaders will be compiled.</param>
		/// <param name="vertexEntryPoint">The name of the entry-point function for the vertex shader.</param>
		/// <param name="pixelEntryPoint">The name of the entry-point function for the pixel shader.</param>
		/// <param name="hotReload">If true, changes to the shader's source file will be automatically detected and cause the shader to be automatically reloaded.</param>
		protected override Shader LoadShader(AbsolutePath filepath, string vertexEntryPoint, string pixelEntryPoint, string geometryEntryPoint, bool hotReload)
		{
			return new NullShader(_gfx, filepath, vertexEntryPoint, pixelEntryPoint, geometryEntryPoint);
		}

		/// <summary>
		/// Creates a new vertex and pixel Shader by compiling it from the source code text.
		/// </summary>
		/// <param name="textBytes">The text bytes that will be interpreted as the shader's source code.</param>
		/// <param name="vertexEntryPoint">The name of the entry-point function for the vertex shader.</param>
		/// <param name="pixelEntryPoint">The name of the entry-point function for the pixel shader.</param>
		protected override Shader CreateShader(byte[] textBytes, string vertexEntryPoint, string pixelEntryPoint, string geometryEntryPoint)
		{
			return new NullShader(_gfx, null, vertexEntryPoint, pixelEntryPoint, geometryEntryPoint);
		}
	}

	/// <summary>
	/// Gets whether graphics can currently be rendered.
	/// </summary>
	public override bool CanRender => true;

	/// <summary>
	/// Gets the component that creates and loads textures.
	/// </summary>
	public override TextureFactory Textures { get; }

	/// <summary>
	/// Gets the component that creates and loads vertex and pixel shaders.
	/// </summary>
	public override ShaderFactory Shaders { get; }

	/// <summary>
	/// Gets the component that creates and loads fonts.
	/// </summary>
	public override FontFactory Fonts { get; }

	/// <summary>
	/// Gets an object that provides information about the capabilities of the underlying graphics hardware.
	/// </summary>
	public override GraphicsCapabilities Capabilities { get; } = new GraphicsCapabilities(new IntVector2(8192, 8192));

	/// <summary>
	/// Creates a new NullGraphicsManager for the specified window.
	/// </summary>
	public NullGraphicsManager(Window win)
		: base(win)
	{
		Textures = new NullTextureFactory(this);
		Shaders = new NullShaderFactory(this);
		Fonts = new NullFontFactory(this);
		InitDefaultShader();
	}

	public override void UnmapBuffers()
	{
	}

	public override void RemapBuffers()
	{
	}

	/// <summary>
	/// Must be called once every frame when rendering begins.
	/// </summary>
	public override DrawEnder BeginDraw()
	{
		return _drawEnder;
	}

	/// <summary>
	/// Must be called once every frame when rendering ends.
	/// </summary>
	public override void EndDraw()
	{
	}

	/// <summary>
	/// Draws the specified primitive to the current RenderTarget, or directly to the window if RenderTarget is null.
	/// The primitive type must be a struct that is marked the [CustomPrimitive] and [VertexField] attributes.
	/// </summary>
	/// <param name="primitive">This parameter is passed by reference for performance reasons only. It will not be modified.</param>
	public override void Draw<T>(in T primitive)
	{
	}

	/// <summary>
	/// Draws the specified range of primitives in the specified GraphicsArray to the current RenderTarget, or directly
	/// to the window if RenderTarget is null.
	/// The primitive type must be a struct that implements the ICustomPrimitive interface
	/// and is marked the [CustomPrimitive] and [VertexField] attributes.
	/// </summary>
	public override void Draw<T>(GraphicsArray<T> array, int start, int count)
	{
	}

	/// <summary>
	/// Draws the specified range of primitives in the specified interleaved GraphicsArrays to the current RenderTarget, or directly
	/// to the window if RenderTarget is null.
	/// Each GraphicsArray should store different, complementary types of primitive whose vertex data will be interleaved together
	/// on the GPU to create the final vertexes. The primitive types must have the same underlying type, number of underlying
	/// primitives, and index pattern.
	/// </summary>
	public override void DrawInterleaved<T1, T2>(GraphicsArray<T1> array1, GraphicsArray<T2> array2, int start, int count)
	{
	}

	/// <summary>
	/// Draws the specified range of primitives in the specified interleaved GraphicsArrays to the current RenderTarget, or directly
	/// to the window if RenderTarget is null.
	/// Each GraphicsArray should store different, complementary types of primitive whose vertex data will be interleaved together
	/// on the GPU to create the final vertexes. The primitive types must have the same underlying type, number of underlying
	/// primitives, and index pattern.
	/// </summary>
	public override void DrawInterleaved<T1, T2, T3>(GraphicsArray<T1> array1, GraphicsArray<T2> array2, GraphicsArray<T3> array3, int start, int count)
	{
	}

	/// <summary>
	/// Draws the specified range of primitives in the specified interleaved GraphicsArrays to the current RenderTarget, or directly
	/// to the window if RenderTarget is null.
	/// Each GraphicsArray should store different, complementary types of primitive whose vertex data will be interleaved together
	/// on the GPU to create the final vertexes. The primitive types must have the same underlying type, number of underlying
	/// primitives, and index pattern.
	/// </summary>
	public override void DrawInterleaved<T1, T2, T3, T4>(GraphicsArray<T1> array1, GraphicsArray<T2> array2, GraphicsArray<T3> array3, GraphicsArray<T4> array4, int start, int count)
	{
	}

	/// <summary>
	/// Draws the specified range of primitives in the specified interleaved GraphicsArrays to the current RenderTarget, or directly
	/// to the window if RenderTarget is null.
	/// Each GraphicsArray should store different, complementary types of primitive whose vertex data will be interleaved together
	/// on the GPU to create the final vertexes. The primitive types must have the same underlying type, number of underlying
	/// primitives, and index pattern.
	/// </summary>
	public override void DrawInterleaved<T1, T2, T3, T4, T5>(GraphicsArray<T1> array1, GraphicsArray<T2> array2, GraphicsArray<T3> array3, GraphicsArray<T4> array4, GraphicsArray<T5> array5, int start, int count)
	{
	}

	/// <summary>
	/// Draws the specified range of primitives in the specified interleaved GraphicsArrays to the current RenderTarget, or directly
	/// to the window if RenderTarget is null.
	/// Each GraphicsArray should store different, complementary types of primitive whose vertex data will be interleaved together
	/// on the GPU to create the final vertexes. The primitive types must have the same underlying type, number of underlying
	/// primitives, and index pattern.
	/// </summary>
	public override void DrawInterleaved<T1, T2, T3, T4, T5, T6>(GraphicsArray<T1> array1, GraphicsArray<T2> array2, GraphicsArray<T3> array3, GraphicsArray<T4> array4, GraphicsArray<T5> array5, GraphicsArray<T6> array6, int start, int count)
	{
	}

	/// <summary>
	/// Draws the specified range of primitives in the specified interleaved GraphicsArrays to the current RenderTarget, or directly
	/// to the window if RenderTarget is null.
	/// Each GraphicsArray should store different, complementary types of primitive whose vertex data will be interleaved together
	/// on the GPU to create the final vertexes. The primitive types must have the same underlying type, number of underlying
	/// primitives, and index pattern.
	/// </summary>
	public override void DrawInterleaved<T1, T2, T3, T4, T5, T6, T7>(GraphicsArray<T1> array1, GraphicsArray<T2> array2, GraphicsArray<T3> array3, GraphicsArray<T4> array4, GraphicsArray<T5> array5, GraphicsArray<T6> array6, GraphicsArray<T7> array7, int start, int count)
	{
	}

	/// <summary>
	/// Draws the specified range of primitives in the specified interleaved GraphicsArrays to the current RenderTarget, or directly
	/// to the window if RenderTarget is null.
	/// Each GraphicsArray should store different, complementary types of primitive whose vertex data will be interleaved together
	/// on the GPU to create the final vertexes. The primitive types must have the same underlying type, number of underlying
	/// primitives, and index pattern.
	/// </summary>
	public override void DrawInterleaved<T1, T2, T3, T4, T5, T6, T7, T8>(GraphicsArray<T1> array1, GraphicsArray<T2> array2, GraphicsArray<T3> array3, GraphicsArray<T4> array4, GraphicsArray<T5> array5, GraphicsArray<T6> array6, GraphicsArray<T7> array7, GraphicsArray<T8> array8, int start, int count)
	{
	}

	/// <summary>
	/// Clears the color, depth, and/or stencil buffers of the current RenderTarget (or the window if
	/// RenderTarget is null). If a Viewport is set, only those
	/// pixels inside the current Viewport rectangle will be cleared. If a Clipper is set, only those
	/// pixels inside the current Clipper rectangle will be cleared.
	/// </summary>
	/// <param name="color">The color to which the pixels in the depth buffer should be set, or null to not clear the color buffer.</param>
	/// <param name="depth">The value to which the pixels in the depth buffer should be set, or null to not clear the depth buffer. Typically, this is 1.0f.</param>
	/// <param name="stencil">The value to which the pixels in the stencil buffer should be set, or null to not clear the stencil buffer. Typically, this is 0.</param>
	public override void Clear(Color? color, float? depth, byte? stencil)
	{
	}

	/// <summary>
	/// Creates a RenderTarget of the specified size.
	/// </summary>
	/// <param name="size">Size of render target.</param>
	/// <param name="depthStencil">Whether the render target should include a depth+stencil buffer.</param>
	/// <param name="mipLevels">The number of mipmap levels to create for the render target.</param>
	public override RenderTarget CreateRenderTarget(IntVector2 size, bool depthStencil = false, int mipLevels = 1)
	{
		int maxMipLevels = TextureData.CalculateMaxMipmapLevels(size);
		if (mipLevels > maxMipLevels)
		{
			throw new ArgumentOutOfRangeException("mipLevels", "mipLevels is greater than the maximum number of mipmap levels for the given pixel size.");
		}
		if (mipLevels == 0)
		{
			mipLevels = maxMipLevels;
		}
		return new NullRenderTarget(this, size, depthStencil, mipLevels);
	}

	/// <summary>
	/// Creates a new GraphicsArray of the specified size.
	/// </summary>
	/// <param name="size">The number of primitives that the array can hold without resizing.</param>
	/// <param name="perfMode">Specifies how modifications to the GraphicsArray should be optimized. This cannot be Immutable with this overload of CreateGraphicsArray().</param>
	public override GraphicsArray<T> CreateGraphicsArray<T>(int size, PerformanceMode perfMode)
	{
		return new NullGraphicsArray<T>(size, perfMode);
	}

	/// <summary>
	/// Creates a new GraphicsArray with the specified initial data.
	/// </summary>
	/// <param name="initData">The initial data to store in the GraphicsArray.</param>
	/// <param name="perfMode">Specifies how modifications to the GraphicsArray should be optimized.</param>
	public override GraphicsArray<T> CreateGraphicsArray<T>(T[] initData, PerformanceMode perfMode)
	{
		return new NullGraphicsArray<T>(initData, perfMode);
	}

	/// <summary>
	/// Returns a TextureData object containing the contents of the screen at the end of the previous frame.
	/// </summary>
	public override TextureData GetLastFrameScreenShot()
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Asynchronously returns a TextureData object containing the current contents of the screen.
	/// This method is asynchronous because it will wait to take the screenshot until after the current frame has finished rendering.
	/// </summary>
	public override Task<TextureData> GetEndOfFrameScreenShot()
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Copies a rectangular portion of the back buffer to the specified RenderTarget.
	/// The copy is done entirely on the GPU and is thus very fast.
	/// </summary>
	/// <param name="target">The RenderTarget to which the back buffer should be copied. The size of the RenderTarget must be at least 'sourceRect.Size + destLoc'.</param>
	/// <param name="sourceRect">The rectangular portion of the back buffer to copy.</param>
	/// <param name="destLoc">The location on the RenderTaret to which the upper-left location of the source rectangle of the back buffer will be copied.</param>
	/// <param name="copyRgba">If true, the contents of the RGBA back buffer will be copied to the RenderTarget's RGBA buffer.</param>
	/// <param name="copyDepthStencil">If true, the contents of the back depth/stencil buffer will be copied to the RenderTarget's depth/stencil buffer.</param>
	public override void CopyBackBufferTo(RenderTarget target, IntRect sourceRect, IntVector2 destLoc, bool copyRgba = true, bool copyDepthStencil = false)
	{
	}

	/// <summary>
	/// Returns the debug text to be printed by the Director.
	/// </summary>
	public override string GetDebugText()
	{
		return GetType().Name;
	}

	/// <summary>
	/// Returns the ShaderConstantID for the constant of the specified name and type.
	/// Null shaders have no constants, so IDs are allocated on demand instead of throwing for unknown constants.
	/// </summary>
	protected override ShaderConstantID LookupConstantID(string constantName, ShaderConstantType constantType)
	{
		return ShaderConstantID.Allocate(constantName, constantType);
	}

	protected override void OnStateChanged(RenderStateProperty changedProperty)
	{
	}

	protected override void OnCurrentBoolConstantChanged(ShaderConstant curConstant, bool value)
	{
	}

	protected override void OnCurrentIntConstantChanged(ShaderConstant curConstant, int value)
	{
	}

	protected override void OnCurrentFloatConstantChanged(ShaderConstant curConstant, float value)
	{
	}

	protected override void OnCurrentVector2ConstantChanged(ShaderConstant curConstant, Vector2 value)
	{
	}

	protected override void OnCurrentVector3ConstantChanged(ShaderConstant curConstant, Vector3 value)
	{
	}

	protected override void OnCurrentVector4ConstantChanged(ShaderConstant curConstant, Vector4 value)
	{
	}

	protected override void OnCurrentColorConstantChanged(ShaderConstant curConstant, Color value)
	{
	}

	protected unsafe override void OnCurrentMatrixConstantChanged(ShaderConstant curConstant, Matrix* value)
	{
	}

	protected override void OnCurrentTextureConstantChanged(ShaderConstant curConstant, Texture? value)
	{
	}
}
