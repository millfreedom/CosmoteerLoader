using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Gui.Dialogs;
using Halfling.IO;
using Halfling.ObjectText;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.ObjectText;

namespace Halfling.Graphics;

/// <summary>
/// Creates, loads, and tracks all of the Texture objects.
/// </summary>
public abstract class TextureFactory : IEnumerable<Texture>, IEnumerable, IObjectTextSerializer, IBaseSerializer<ObjectTextSerializer, IOTNode>, IObjectTextDeserializer, IBaseDeserializer<ObjectTextSerializer, IOTNode>
{
	/// <summary>
	/// The key used to lookup textures within the _textures dictionary.
	/// </summary>
	private readonly struct TextureKey : IEquatable<TextureKey>
	{
		private readonly AbsolutePath? _filePath;

		private readonly IntColor _colorKey;

		private readonly bool _fixTransparentColors;

		private readonly bool _multiplyByAlpha;

		private readonly CompressionFormat _compression;

		private readonly PerformanceMode _performanceMode;

		private readonly IntVector2? _resize;

		public TextureKey(AbsolutePath? filePath, IntColor colorKey, bool fixTransparentColors, bool multiplyByAlpha, CompressionFormat compression, PerformanceMode performanceMode, IntVector2? resize)
		{
			_filePath = filePath;
			_colorKey = colorKey;
			_fixTransparentColors = fixTransparentColors;
			_multiplyByAlpha = multiplyByAlpha;
			_compression = compression;
			_performanceMode = performanceMode;
			_resize = resize;
		}

		public TextureKey(Texture tex)
		{
			_filePath = tex.CreateParams.FilePath;
			_colorKey = tex.CreateParams.ColorKey;
			_fixTransparentColors = tex.CreateParams.FixTransparentColors;
			_multiplyByAlpha = tex.CreateParams.MultiplyByAlpha;
			_compression = tex.CreateParams.Compression;
			_performanceMode = tex.PerformanceMode;
			_resize = null;
		}

		public bool Equals(TextureKey other)
		{
			if (object.Equals(_filePath, other._filePath) && _colorKey.Equals(other._colorKey) && _fixTransparentColors == other._fixTransparentColors && _multiplyByAlpha == other._multiplyByAlpha && _compression == other._compression && _performanceMode == other._performanceMode)
			{
				IntVector2? resize = _resize;
				IntVector2? resize2 = other._resize;
				if (resize.HasValue != resize2.HasValue)
				{
					return false;
				}
				if (!resize.HasValue)
				{
					return true;
				}
				return resize.GetValueOrDefault() == resize2.GetValueOrDefault();
			}
			return false;
		}

		public override bool Equals(object? obj)
		{
			if (obj is TextureKey other)
			{
				return Equals(other);
			}
			return false;
		}

		public override int GetHashCode()
		{
			return HashCode.Combine(_filePath, _colorKey, _fixTransparentColors, _multiplyByAlpha, (int)_compression, (int)_performanceMode, _resize);
		}
	}

	private readonly Dictionary<TextureKey, WeakCollection<Texture>> _textures = new Dictionary<TextureKey, WeakCollection<Texture>>();

	/// <summary>
	/// Gets or sets the default value to use when the 'colorKey' parameter of TextureFactory.Load() is null.
	/// </summary>
	public IntColor DefaultColorKey { get; set; } = IntColor.Zero;

	/// <summary>
	/// Gets or sets the default value to use when the 'multiplyByAlpha' parameter of TextureFactory.Load() is null.
	/// </summary>
	public bool DefaultMultiplyByAlpha { get; set; }

	/// <summary>
	/// Gets or sets the default value to use when the 'fixTransparentColors' parameter of TextureFactory.Load() is null.
	/// </summary>
	public bool DefaultFixTransparentColors { get; set; }

	/// <summary>
	/// Gets or sets the default value to use when the 'mipLevels' parameter of TextureFactory.Load() is null.
	/// </summary>
	public int DefaultMipLevels { get; set; } = 1;

	/// <summary>
	/// Gets or sets the default value to use when the 'compression' parameter of TextureFactory.Load() is null and the texture is immutable.
	/// If the texture is not immutable, no compression will be used because compression is not supported for immutable textures.
	/// </summary>
	public CompressionFormat DefaultCompression { get; set; }

	/// <summary>
	/// Gets or sets the default value to use when the 'sampleMode' parameter of TextureFactory.Load() or Create() is null.
	/// </summary>
	public TextureSampleMode DefaultSampleMode { get; set; }

	/// <summary>
	/// Gets or sets the default value to use when the 'uMode' parameter of TextureFactory.Load() or Create() is null.
	/// </summary>
	public TextureUVMode DefaultUMode { get; set; }

	/// <summary>
	/// Gets or sets the default value to use when the 'vMode' parameter of TextureFactory.Load() or Create() is null.
	/// </summary>
	public TextureUVMode DefaultVMode { get; set; }

	/// <summary>
	/// Gets or sets the default value to use when the 'perfMode' parameter of TextureFactory.Load() or Create() is null.
	/// </summary>
	public PerformanceMode DefaultPerfMode { get; set; }

	/// <summary>
	/// Gets or sets the default value to use when the 'useExisting' parameter of TextureFactory.Load() is null.
	/// </summary>
	public bool DefaultUseExisting { get; set; } = true;

	/// <summary>
	/// Gets or sets the default value to use when the 'hotReload' parameter of TextureFactory.Load() is null.
	/// </summary>
	public bool DefaultHotReload { get; set; }

	/// <summary>
	/// Gets or sets the CustomTextureLoader delegate that, if not null, will be used to load textures from files.
	/// </summary>
	public CustomTextureLoader? CustomTextureLoader { get; set; }

	/// <summary>
	/// Loads a Texture from an existing image file.
	/// </summary>
	/// <param name="mipLevels">The number of mipmap levels to create, or 0 to automatically compute the maximum number of mipmap levels for the size of the image.
	/// If null, DefaultMipLevels will be used.</param>
	/// <param name="colorKey">If not default(IntColor), specifies the color in the source data that will be replaced with transparent black.
	/// If null, DefaultColorKey will be used.</param>
	/// <param name="multiplyByAlpha">If true, multiplies the reg, green, and blue color channels of every pixel of every mipmap level
	/// by their corresponding alpha channels. All values will be normalized to the range 0.0 to 1.0. If null, DefaultMultiplyByAlpha will be used.</param>
	/// <param name="fixTransparentColors">If true, sets the color values of every fully-transparent pixel to the average of its neighboring pixels.
	/// This can be used to fix graphical issues when using interpolation on textures with transparent pixels. If null, DefaultFixTransparentColors will be used.</param>
	/// <param name="compression">If not default or None, causes the texture data to be compressed using this format after all other post-processing is applied.
	/// If null, DefaultCompression will be used.</param>
	/// <param name="sampleMode">How the texture is sampled. If null, DefaultSampleMode will be used.</param>
	/// <param name="uMode">How texture U coordinates are used to lookup a particular sample on the texture. If null, DefaultUMode will be used.</param>
	/// <param name="vMode">How texture V coordinates are used to lookup a particular sample on the texture. If null, DefaultVMode will be used.</param>
	/// <param name="perfMode">Specifies how modifications to the Texture should be optimized. If null, DefaultPerfMode will be used.</param>
	/// <param name="resize">If not null, the loaded file will be resized to the specified size.</param>
	/// <param name="useExisting">If true and there is an existing texture loaded with identical parameters, that existing shader will be returned instead of loading a new one.</param>
	/// <param name="hotReload">If true, changes to the source image will be automatically detected and cause the texture to be automatically reloaded.</param>
	[return: NotNullIfNotNull("filepath")]
	public Texture? Load(string? filepath, int? mipLevels = null, IntColor? colorKey = null, bool? multiplyByAlpha = null, bool? fixTransparentColors = null, CompressionFormat? compression = null, TextureSampleMode? sampleMode = null, TextureUVMode? uMode = null, TextureUVMode? vMode = null, PerformanceMode? perfMode = null, IntVector2? resize = null, bool? useExisting = null, bool? hotReload = null)
	{
		return LoadInternal(null, filepath, mipLevels, colorKey, multiplyByAlpha, fixTransparentColors, compression, sampleMode, uMode, vMode, perfMode, resize, useExisting, hotReload);
	}

	/// <summary>
	/// Loads a Texture from a Stream object.
	/// </summary>
	/// <param name="mipLevels">The number of mipmap levels to create, or 0 to automatically compute the maximum number of mipmap levels for the size of the image.
	/// If null, DefaultMipLevels will be used.</param>
	/// <param name="colorKey">If not default(IntColor), specifies the color in the source data that will be replaced with transparent black.
	/// If null, DefaultColorKey will be used.</param>
	/// <param name="multiplyByAlpha">If true, multiplies the reg, green, and blue color channels of every pixel of every mipmap level
	/// by their corresponding alpha channels. All values will be normalized to the range 0.0 to 1.0. If null, DefaultMultiplyByAlpha will be used.</param>
	/// <param name="fixTransparentColors">If true, sets the color values of every fully-transparent pixel to the average of its neighboring pixels.
	/// This can be used to fix graphical issues when using interpolation on textures with transparent pixels. If null, DefaultFixTransparentColors will be used.</param>
	/// <param name="compression">If not default or None, causes the texture data to be compressed using this format after all other post-processing is applied.
	/// If null, DefaultCompression will be used.</param>
	/// <param name="sampleMode">How the texture is sampled. If null, DefaultSampleMode will be used.</param>
	/// <param name="uMode">How texture U coordinates are used to lookup a particular sample on the texture. If null, DefaultUMode will be used.</param>
	/// <param name="vMode">How texture V coordinates are used to lookup a particular sample on the texture. If null, DefaultVMode will be used.</param>
	/// <param name="perfMode">Specifies how modifications to the Texture should be optimized. If null, DefaultPerfMode will be used.</param>
	/// <param name="resize">If not null, the loaded file will be resized to the specified size.</param>
	[return: NotNullIfNotNull("stream")]
	public Texture? Load(Stream? stream, int? mipLevels = null, IntColor? colorKey = null, bool? multiplyByAlpha = null, bool? fixTransparentColors = null, CompressionFormat? compression = null, TextureSampleMode? sampleMode = null, TextureUVMode? uMode = null, TextureUVMode? vMode = null, PerformanceMode? perfMode = null, IntVector2? resize = null)
	{
		return LoadInternal(stream, null, mipLevels, colorKey, multiplyByAlpha, fixTransparentColors, compression, sampleMode, uMode, vMode, perfMode, resize, false, false);
	}

	/// <summary>
	/// Creates a Texture from the specified raw TextureData object.
	/// </summary>
	/// <param name="sampleMode">How the texture is sampled.</param>
	/// <param name="uMode">How texture U coordinates are used to lookup a particular sample on the texture.</param>
	/// <param name="vMode">How texture V coordinates are used to lookup a particular sample on the texture.</param>
	/// <param name="perfMode">Specifies how modifications to the Texture should be optimized.</param>
	/// <param name="sourceSize">If not null, specifies the original source size of the texture.</param>
	[return: NotNullIfNotNull("data")]
	public Texture? Create(TextureData? data, TextureSampleMode sampleMode = TextureSampleMode.Linear, TextureUVMode uMode = TextureUVMode.Clamp, TextureUVMode vMode = TextureUVMode.Clamp, PerformanceMode perfMode = PerformanceMode.Immutable, IntVector2? sourceSize = null)
	{
		if (!Enum.IsDefined(sampleMode))
		{
			throw new InvalidEnumArgumentException("sampleMode", (int)sampleMode, typeof(TextureSampleMode));
		}
		if (!Enum.IsDefined(uMode))
		{
			throw new InvalidEnumArgumentException("uMode", (int)uMode, typeof(TextureUVMode));
		}
		if (!Enum.IsDefined(vMode))
		{
			throw new InvalidEnumArgumentException("vMode", (int)vMode, typeof(TextureUVMode));
		}
		if (!Enum.IsDefined(perfMode))
		{
			throw new InvalidEnumArgumentException("perfMode", (int)perfMode, typeof(PerformanceMode));
		}
		if (data == null)
		{
			return null;
		}
		if (data.Format != TextureFormat.B8G8R8A8 && perfMode != PerformanceMode.Immutable)
		{
			throw new InvalidEnumArgumentException("Compression cannot be used with non-immutable textures.");
		}
		Texture ret = CreateTexture(data, ownsData: false, new Texture.CreationParameters(null, IntColor.Zero, fixTransparentColors: false, multiplyByAlpha: false, CompressionFormat.None), sampleMode, uMode, vMode, perfMode, sourceSize ?? data.PixelSize);
		WeakCollection<Texture> collection;
		lock (_textures)
		{
			TextureKey key = new TextureKey(ret);
			if (!_textures.TryGetValue(key, out collection))
			{
				_textures.Add(key, collection = new WeakCollection<Texture>());
			}
		}
		lock (collection)
		{
			collection.Add(ret);
			return ret;
		}
	}

	/// <summary>
	/// Creates a blank Texture of the specified size and number of mipmap levels.
	/// </summary>
	/// <param name="mipLevels">The number of mipmap levels to create, or 0 to automatically compute the maximum number of mipmap levels for the given pixelSize.</param>
	/// <param name="sampleMode">How the texture is sampled.</param>
	/// <param name="uMode">How texture U coordinates are used to lookup a particular sample on the texture.</param>
	/// <param name="vMode">How texture V coordinates are used to lookup a particular sample on the texture.</param>
	/// <param name="perfMode">Specifies how modifications to the Texture should be optimized. This cannot be Immutable with this method overload.</param>
	public Texture Create(IntVector2 size, int mipLevels, TextureSampleMode sampleMode = TextureSampleMode.Linear, TextureUVMode uMode = TextureUVMode.Clamp, TextureUVMode vMode = TextureUVMode.Clamp, PerformanceMode perfMode = PerformanceMode.Static)
	{
		if (size.X < 1 || size.Y < 1)
		{
			throw new ArgumentException("Size must be at least 1x1.", "size");
		}
		if (!Enum.IsDefined(sampleMode))
		{
			throw new InvalidEnumArgumentException("sampleMode", (int)sampleMode, typeof(TextureSampleMode));
		}
		if (!Enum.IsDefined(uMode))
		{
			throw new InvalidEnumArgumentException("uMode", (int)uMode, typeof(TextureUVMode));
		}
		if (!Enum.IsDefined(vMode))
		{
			throw new InvalidEnumArgumentException("vMode", (int)vMode, typeof(TextureUVMode));
		}
		if (!Enum.IsDefined(perfMode))
		{
			throw new InvalidEnumArgumentException("perfMode", (int)perfMode, typeof(PerformanceMode));
		}
		if (perfMode == PerformanceMode.Immutable)
		{
			throw new ArgumentException("Cannot create immutable textures without specifying initial pixel data.", "perfMode");
		}
		TextureData data = TextureData.CreateEmpty(size, mipLevels);
		Texture ret = CreateTexture(data, ownsData: true, new Texture.CreationParameters(null, IntColor.Zero, fixTransparentColors: false, multiplyByAlpha: false, CompressionFormat.None), sampleMode, uMode, vMode, perfMode, size);
		WeakCollection<Texture> collection;
		lock (_textures)
		{
			TextureKey key = new TextureKey(ret);
			if (!_textures.TryGetValue(key, out collection))
			{
				_textures.Add(key, collection = new WeakCollection<Texture>());
			}
		}
		lock (collection)
		{
			collection.Add(ret);
			return ret;
		}
	}

	/// <summary>
	/// Returns the PostProcessParams the correspond to the specified parameters.
	/// </summary>
	/// <param name="mipLevels">The number of mipmap levels to create, or 0 to automatically compute the maximum number of mipmap levels for the size of the image.
	/// If null, DefaultMipLevels will be used.</param>
	/// <param name="colorKey">If not default(IntColor), specifies the color in the source data that will be replaced with transparent black.
	/// If null, DefaultColorKey will be used.</param>
	/// <param name="multiplyByAlpha">If true, multiplies the reg, green, and blue color channels of every pixel of every mipmap level
	/// by their corresponding alpha channels. All values will be normalized to the range 0.0 to 1.0. If null, DefaultMultiplyByAlpha will be used.</param>
	/// <param name="fixTransparentColors">If true, sets the color values of every fully-transparent pixel to the average of its neighboring pixels.
	/// This can be used to fix graphical issues when using interpolation on textures with transparent pixels. If null, DefaultFixTransparentColors will be used.</param>
	/// <param name="compression">If not default or None, causes the texture data to be compressed using this format after all other post-processing is applied.
	/// If null, DefaultCompression will be used.</param>
	/// <param name="perfMode">Specifies how modifications to the Texture should be optimized. If null, DefaultPerfMode will be used.</param>
	/// <param name="isNormalMap">If true, the texture will be processed as a normal map.</param>
	public PostProcessParams GetPostProcessParams(int? mipLevels = null, IntColor? colorKey = null, bool? multiplyByAlpha = null, bool? fixTransparentColors = null, CompressionFormat? compression = null, PerformanceMode? perfMode = null, bool isNormalMap = false, IntVector2? resize = null)
	{
		if (perfMode.HasValue && !Enum.IsDefined(perfMode.Value))
		{
			throw new InvalidEnumArgumentException("perfMode", (int)perfMode.Value, typeof(PerformanceMode));
		}
		PostProcessParams ret = default;
		ret.MipLevels = mipLevels ?? DefaultMipLevels;
		ret.ColorKey = colorKey ?? DefaultColorKey;
		ret.MultiplyByAlpha = multiplyByAlpha ?? DefaultMultiplyByAlpha;
		ret.FixTransparentColors = fixTransparentColors ?? DefaultFixTransparentColors;
		ret.IsNormalMap = isNormalMap;
		ret.ResizeTo = resize;
		PerformanceMode valueOrDefault = perfMode.GetValueOrDefault();
		if (!perfMode.HasValue)
		{
			valueOrDefault = DefaultPerfMode;
			perfMode = valueOrDefault;
		}
		if (!compression.HasValue)
		{
			if (perfMode == PerformanceMode.Immutable)
			{
				ret.Compression = DefaultCompression;
			}
			else
			{
				ret.Compression = CompressionFormat.None;
			}
		}
		else
		{
			if (compression.Value != CompressionFormat.None && perfMode != PerformanceMode.Immutable)
			{
				throw new InvalidEnumArgumentException("Compression cannot be used with non-immutable textures.");
			}
			ret.Compression = compression.Value;
		}
		return ret;
	}

	/// <summary>
	/// Returns an enumerator that iterates through all currently-existing textures.
	/// Note that this TextureFactory does not keep strong references to textures
	/// and thus textures may be garbage collected if not referenced anywhere else.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all currently-existing textures.
	/// Note that this TextureFactory does not keep strong references to textures
	/// and thus textures may be garbage collected if not referenced anywhere else.
	/// </summary>
	public IEnumerator<Texture> GetEnumerator()
	{
		lock (_textures)
		{
			TempList<TextureKey> toRemove = null;
			foreach (var (key, collection) in _textures)
			{
				bool empty = true;
				lock (collection)
				{
					foreach (Texture item in collection)
					{
						yield return item;
						empty = false;
					}
					if (empty)
					{
						collection.Dispose();
						if (toRemove == null)
						{
							toRemove = TempList<TextureKey>.Alloc();
						}
						toRemove.Add(key);
					}
				}
			}
			if (toRemove == null)
			{
				yield break;
			}
			foreach (TextureKey key2 in toRemove)
			{
				_textures.Remove(key2);
			}
			toRemove.Dispose();
		}
	}

	/// <summary>
	/// Gets whether this factory can deserialize the specified type.
	/// </summary>
	bool IBaseSerializer<ObjectTextSerializer, IOTNode>.CanWrite(Type type)
	{
		if (type == null)
		{
			throw new ArgumentNullException("type");
		}
		return typeof(Texture).IsAssignableFrom(type);
	}

	/// <summary>
	/// Writes the specified Texture to the specified ObjectText node.
	/// </summary>
	void IBaseSerializer<ObjectTextSerializer, IOTNode>.Write(ObjectTextSerializer s, IOTNode node, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		Texture tex = (Texture)obj;
		string path = ((tex != null) ? ((string?)tex.CreateParams.FilePath) : "");
		if (path == null)
		{
			throw new SerializeException("Cannot serialize the path of a Texture that was not originally created from a file.");
		}
		int texMipLevels = ((tex != null && tex.MipLevels != TextureData.CalculateMaxMipmapLevels(tex.ActualSize)) ? tex.MipLevels : 0);
		if (node is OTFieldNode && (tex == null || (tex.CreateParams.ColorKey == DefaultColorKey && tex.CreateParams.FixTransparentColors == DefaultFixTransparentColors && tex.CreateParams.MultiplyByAlpha == DefaultMultiplyByAlpha && tex.CreateParams.Compression == DefaultCompression && tex.SampleMode == DefaultSampleMode && tex.UMode == DefaultUMode && tex.VMode == DefaultVMode && tex.PerformanceMode == DefaultPerfMode && texMipLevels == DefaultMipLevels)))
		{
			if (path == "")
			{
				s.Write(node, "");
			}
			else
			{
				s.Write(node, (FilePath?)path);
			}
			return;
		}
		OTGroupNode g = node as OTGroupNode;
		if (g == null)
		{
			g = OTGroupNode.Replace(node, Array.Empty<string>(), Array.Empty<string>());
		}
		if (path != "" || s.HasPath(g, "File"))
		{
			s.WriteToPath(g, "File", (FilePath?)path);
		}
		if (tex == null)
		{
			return;
		}
		if (texMipLevels != DefaultMipLevels || s.HasPath(g, "MipLevels"))
		{
			if (texMipLevels == 0)
			{
				s.WriteToPath(g, "MipLevels", "max");
			}
			else
			{
				s.WriteToPath(g, "MipLevels", texMipLevels);
			}
		}
		if (tex.CreateParams.ColorKey != DefaultColorKey || s.HasPath(g, "ColorKey"))
		{
			s.WriteToPath(g, "ColorKey", tex.CreateParams.ColorKey);
		}
		if (tex.CreateParams.FixTransparentColors != DefaultFixTransparentColors || s.HasPath(g, "FixTransparentColors"))
		{
			s.WriteToPath(g, "FixTransparentColors", tex.CreateParams.FixTransparentColors);
		}
		if (tex.CreateParams.MultiplyByAlpha != DefaultMultiplyByAlpha || s.HasPath(g, "MultiplyByAlpha"))
		{
			s.WriteToPath(g, "MultiplyByAlpha", tex.CreateParams.MultiplyByAlpha);
		}
		if ((tex.PerformanceMode == PerformanceMode.Immutable && tex.CreateParams.Compression != DefaultCompression) || s.HasPath(g, "Compression"))
		{
			s.WriteToPath(g, "Compression", tex.CreateParams.Compression);
		}
		if (tex.SampleMode != DefaultSampleMode || s.HasPath(g, "SampleMode"))
		{
			s.WriteToPath(g, "SampleMode", tex.SampleMode);
		}
		if (tex.UMode != DefaultUMode || s.HasPath(g, "UMode"))
		{
			s.WriteToPath(g, "UMode", tex.UMode);
		}
		if (tex.VMode != DefaultVMode || s.HasPath(g, "VMode"))
		{
			s.WriteToPath(g, "VMode", tex.VMode);
		}
		if (tex.PerformanceMode != DefaultPerfMode || s.HasPath(g, "PerformanceMode"))
		{
			s.WriteToPath(g, "PerformanceMode", tex.PerformanceMode);
		}
	}

	/// <summary>
	/// Gets whether this factory can deserialize the specified type.
	/// </summary>
	bool IBaseDeserializer<ObjectTextSerializer, IOTNode>.CanRead(Type type)
	{
		if (type == null)
		{
			throw new ArgumentNullException("type");
		}
		return type == typeof(Texture);
	}

	/// <summary>
	/// Deserializes a Texture from an ObjectText node.
	/// </summary>
	object? IBaseDeserializer<ObjectTextSerializer, IOTNode>.Read(ObjectTextSerializer s, IOTNode node, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		AbsolutePath path = null;
		TextureSampleMode? sampleMode = null;
		int? mipLevels = null;
		IntColor? colorKey = null;
		bool? fixTransparentColors = null;
		bool? multiplyByAlpha = null;
		CompressionFormat? compression = null;
		TextureUVMode? uMode = null;
		TextureUVMode? vMode = null;
		PerformanceMode? perfMode = null;
		IntVector2? resize = null;
		if (node is OTFieldNode)
		{
			string str = s.Read<string>(node);
			if (str != "")
			{
				path = s.Read<AbsolutePath>(node);
			}
		}
		else
		{
			OTGroupNode g = (OTGroupNode)node;
			if (s.TryReadFromPath<string>(g, "File", out var file) && file != "")
			{
				path = s.ReadFromPath<AbsolutePath>(g, "File");
			}
			if (s.TryReadFromPath<string>(g, "MipLevels", out var mipLevelsStr))
			{
				mipLevels = ((!mipLevelsStr.Equals("max", StringComparison.InvariantCultureIgnoreCase)) ? new int?(s.ReadFromPath<int>(g, "MipLevels")) : new int?(0));
			}
			if (s.TryReadFromPath<IntColor>(g, "ColorKey", out var ck))
			{
				colorKey = ck;
			}
			if (s.TryReadFromPath<bool>(g, "FixTransparentColors", out var ftc))
			{
				fixTransparentColors = ftc;
			}
			if (s.TryReadFromPath<bool>(g, "MultiplyByAlpha", out var mba))
			{
				multiplyByAlpha = mba;
			}
			if (s.TryReadFromPath<CompressionFormat>(g, "Compression", out var cf))
			{
				compression = cf;
			}
			if (s.TryReadFromPath<TextureSampleMode>(g, "SampleMode", out var tsm))
			{
				sampleMode = tsm;
			}
			if (s.TryReadFromPath<TextureUVMode>(g, "UVMode", out var uvMode))
			{
				uMode = uvMode;
				vMode = uvMode;
			}
			else
			{
				if (s.TryReadFromPath<TextureUVMode>(g, "UMode", out var u))
				{
					uMode = u;
				}
				if (s.TryReadFromPath<TextureUVMode>(g, "VMode", out var v))
				{
					vMode = v;
				}
			}
			if (s.TryReadFromPath<PerformanceMode>(g, "PerformanceMode", out var pm))
			{
				perfMode = pm;
			}
			if (s.TryReadFromPath<IntVector2>(g, "Resize", out var r))
			{
				resize = r;
			}
		}
		return Load(path, mipLevels, colorKey, multiplyByAlpha, fixTransparentColors, compression, sampleMode, uMode, vMode, perfMode, resize);
	}

	/// <summary>
	/// Loads a Texture from an existing image file.
	/// </summary>
	/// <param name="mipLevels">The number of mipmap levels to create, or 0 to automatically compute the maximum number of mipmap levels for the size of the image.
	/// If null, DefaultMipLevels will be used.</param>
	/// <param name="colorKey">If not default(IntColor), specifies the color in the source data that will be replaced with transparent black.
	/// If null, DefaultColorKey will be used.</param>
	/// <param name="multiplyByAlpha">If true, multiplies the reg, green, and blue color channels of every pixel of every mipmap level
	/// by their corresponding alpha channels. All values will be normalized to the range 0.0 to 1.0. If null, DefaultMultiplyByAlpha will be used.</param>
	/// <param name="fixTransparentColors">If true, sets the color values of every fully-transparent pixel to the average of its neighboring pixels.
	/// This can be used to fix graphical issues when using interpolation on textures with transparent pixels. If null, DefaultFixTransparentColors will be used.</param>
	/// <param name="compression">If not default or None, causes the texture data to be compressed using this format after all other post-processing is applied.
	/// If null, DefaultCompression will be used.</param>
	/// <param name="sampleMode">How the texture is sampled. If null, DefaultSampleMode will be used.</param>
	/// <param name="uMode">How texture U coordinates are used to lookup a particular sample on the texture. If null, DefaultUMode will be used.</param>
	/// <param name="vMode">How texture V coordinates are used to lookup a particular sample on the texture. If null, DefaultVMode will be used.</param>
	/// <param name="perfMode">Specifies how modifications to the Texture should be optimized. If null, DefaultPerfMode will be used.</param>
	/// <param name="useExisting">If true and there is an existing texture loaded with identical parameters, that existing shader will be returned instead of loading a new one.</param>
	/// <param name="hotReload">If true, changes to the source image will be automatically detected and cause the texture to be automatically reloaded.</param>
	[return: NotNullIfNotNull("stream")]
	[return: NotNullIfNotNull("filepath")]
	private Texture? LoadInternal(Stream? stream, string? filepath, int? mipLevels, IntColor? colorKey, bool? multiplyByAlpha, bool? fixTransparentColors, CompressionFormat? compression, TextureSampleMode? sampleMode, TextureUVMode? uMode, TextureUVMode? vMode, PerformanceMode? perfMode, IntVector2? resize, bool? useExisting, bool? hotReload)
	{
		if (sampleMode.HasValue && !Enum.IsDefined(sampleMode.Value))
		{
			throw new InvalidEnumArgumentException("sampleMode", (int)sampleMode.Value, typeof(TextureSampleMode));
		}
		if (uMode.HasValue && !Enum.IsDefined(uMode.Value))
		{
			throw new InvalidEnumArgumentException("uMode", (int)uMode.Value, typeof(TextureUVMode));
		}
		if (vMode.HasValue && !Enum.IsDefined(vMode.Value))
		{
			throw new InvalidEnumArgumentException("vMode", (int)vMode.Value, typeof(TextureUVMode));
		}
		if (perfMode.HasValue && !Enum.IsDefined(perfMode.Value))
		{
			throw new InvalidEnumArgumentException("perfMode", (int)perfMode.Value, typeof(PerformanceMode));
		}
		AbsolutePath path = ((filepath != null) ? new AbsolutePath(filepath) : null);
		int valueOrDefault = mipLevels.GetValueOrDefault();
		if (!mipLevels.HasValue)
		{
			valueOrDefault = DefaultMipLevels;
			mipLevels = valueOrDefault;
		}
		IntColor valueOrDefault2 = colorKey.GetValueOrDefault();
		if (!colorKey.HasValue)
		{
			valueOrDefault2 = DefaultColorKey;
			colorKey = valueOrDefault2;
		}
		bool valueOrDefault3 = multiplyByAlpha == true;
		if (!multiplyByAlpha.HasValue)
		{
			valueOrDefault3 = DefaultMultiplyByAlpha;
			multiplyByAlpha = valueOrDefault3;
		}
		valueOrDefault3 = fixTransparentColors == true;
		if (!fixTransparentColors.HasValue)
		{
			valueOrDefault3 = DefaultFixTransparentColors;
			fixTransparentColors = valueOrDefault3;
		}
		TextureSampleMode valueOrDefault4 = sampleMode.GetValueOrDefault();
		if (!sampleMode.HasValue)
		{
			valueOrDefault4 = DefaultSampleMode;
			sampleMode = valueOrDefault4;
		}
		TextureUVMode valueOrDefault5 = uMode.GetValueOrDefault();
		if (!uMode.HasValue)
		{
			valueOrDefault5 = DefaultUMode;
			uMode = valueOrDefault5;
		}
		valueOrDefault5 = vMode.GetValueOrDefault();
		if (!vMode.HasValue)
		{
			valueOrDefault5 = DefaultVMode;
			vMode = valueOrDefault5;
		}
		PerformanceMode valueOrDefault6 = perfMode.GetValueOrDefault();
		if (!perfMode.HasValue)
		{
			valueOrDefault6 = DefaultPerfMode;
			perfMode = valueOrDefault6;
		}
		valueOrDefault3 = useExisting == true;
		if (!useExisting.HasValue)
		{
			valueOrDefault3 = DefaultUseExisting;
			useExisting = valueOrDefault3;
		}
		if (!compression.HasValue)
		{
			compression = ((perfMode != PerformanceMode.Immutable) ? new CompressionFormat?(CompressionFormat.None) : new CompressionFormat?(DefaultCompression));
		}
		else if (compression.Value != CompressionFormat.None && perfMode != PerformanceMode.Immutable)
		{
			throw new InvalidEnumArgumentException("Compression cannot be used with non-immutable textures.");
		}
		if (stream == null && filepath == null)
		{
			return null;
		}
		WeakCollection<Texture> collection;
		lock (_textures)
		{
			TextureKey key = new TextureKey(path, colorKey.Value, fixTransparentColors.Value, multiplyByAlpha.Value, compression.Value, perfMode.Value, resize);
			if (!_textures.TryGetValue(key, out collection))
			{
				_textures.Add(key, collection = new WeakCollection<Texture>());
			}
		}
		lock (collection)
		{
			if (useExisting.Value)
			{
				Texture existing = collection.FirstOrDefault((Texture t) => t.SampleMode == sampleMode.Value && t.UMode == uMode.Value && t.VMode == vMode.Value && (t.MipLevels == mipLevels.Value || (mipLevels.Value == 0 && t.MipLevels == TextureData.CalculateMaxMipmapLevels(t.ActualSize))));
				if (existing != null)
				{
					return existing;
				}
			}
			PostProcessParams ppp = new PostProcessParams
			{
				MipLevels = mipLevels.Value,
				ColorKey = colorKey.Value,
				MultiplyByAlpha = multiplyByAlpha.Value,
				FixTransparentColors = fixTransparentColors.Value,
				Compression = compression.Value,
				ResizeTo = resize
			};
			IntVector2 sourceSize = default;
			TextureData data = null;
			if (filepath != null)
			{
				data = CustomTextureLoader?.Invoke(filepath, ppp, out sourceSize);
				if (data == null)
				{
					data = TextureData.LoadFrom(filepath);
					sourceSize = resize ?? data.PixelSize;
					data.ApplyPostProcessParams(ppp);
				}
			}
			else
			{
				data = TextureData.LoadFrom(stream);
				sourceSize = resize ?? data.PixelSize;
				data.ApplyPostProcessParams(ppp);
			}
			Texture ret = CreateTexture(data, ownsData: true, new Texture.CreationParameters(path, colorKey.Value, fixTransparentColors.Value, multiplyByAlpha.Value, compression.Value), sampleMode.Value, uMode.Value, vMode.Value, perfMode.Value, sourceSize);
			if ((hotReload ?? DefaultHotReload) && ret.CreateParams.FilePath != null)
			{
				SetupHotReloading(ret, ppp);
			}
			collection.Add(ret);
			return ret;
		}
	}

	/// <summary>
	/// Sets up source image modification detection and reloading for the specified texture.
	/// </summary>
	private void SetupHotReloading(Texture tex, PostProcessParams ppp)
	{
		WeakReference<Texture> wr = new WeakReference<Texture>(tex);
		AbsolutePath path = tex.CreateParams.FilePath;
		AbsolutePath watchPath = new AbsolutePath(App.Platform?.ResolveAssetPath(path) ?? path);
		FileChangeWatcher.Subscribe(watchPath, _OnHotReloadChangeDetected);
		void _OnHotReloadChangeDetected(object sender, FileSystemEventArgs e)
		{
			if (!wr.TryGetTarget(out Texture t))
			{
				FileChangeWatcher.Unsubscribe(watchPath, _OnHotReloadChangeDetected);
			}
			else
			{
				Thread.Sleep(500);
				App.Director.ExecuteOnMainThread(() =>
				{
					while (App.Director.PeekState() is OneButtonDialog oneButtonDialog && oneButtonDialog.RootWidget.UserData == t)
					{
						App.Director.PopState(oneButtonDialog);
					}
					TextureData textureData = null;
					IntVector2 sourceSize = default;
					try
					{
						textureData = CustomTextureLoader?.Invoke(path, ppp, out var _);
						if (textureData == null)
						{
							textureData = TextureData.LoadFrom(path);
							textureData.ApplyPostProcessParams(ppp);
						}
						sourceSize = ppp.ResizeTo ?? textureData.PixelSize;
					}
					catch (Exception ex)
					{
						OneButtonDialog oneButtonDialog2 = new OneButtonDialog(ex.Message);
						oneButtonDialog2.RootWidget.UserData = t;
						App.Director.PushState(oneButtonDialog2);
					}
					if (textureData != null)
					{
						t.Reload(textureData);
						t.SourceSize = sourceSize;
					}
				});
			}
		}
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
	/// <param name="sourceSize">The size of the original image source, before it was possibly up-scaled to the next-nearest power of 2.</param>
	protected abstract Texture CreateTexture(TextureData data, bool ownsData, Texture.CreationParameters createParams, TextureSampleMode sampleMode, TextureUVMode uMode, TextureUVMode vMode, PerformanceMode perfMode, IntVector2 sourceSize);
}
