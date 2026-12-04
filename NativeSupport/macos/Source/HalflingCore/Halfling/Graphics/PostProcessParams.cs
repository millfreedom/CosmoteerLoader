using System;
using System.IO;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Halfling.Graphics;

/// <summary>
/// Specifies whether and how texture data should be processed after it is loaded.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
public struct PostProcessParams : IEquatable<PostProcessParams>
{
	/// <summary>
	/// If not default(IntColor), specifies the color in the source texture that will be replaced with transparent black.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public IntColor ColorKey;

	/// <summary>
	/// If true, multiplies the reg, green, and blue color channels of every pixel of every mipmap level
	/// by their corresponding alpha channels. All values will be normalized to the range 0.0 to 1.0.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool MultiplyByAlpha;

	/// <summary>
	/// If true, sets the color values of every fully-transparent pixel to the average of its neighboring pixels.
	/// This can be used to fix graphical issues when using interpolation on textures with transparent pixels.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool FixTransparentColors;

	/// <summary>
	/// If not null, resizes the texture data to the specified size.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public IntVector2? ResizeTo;

	/// <summary>
	/// Creates this many mipmap levels (including level 0).
	/// If 0, the maximum number of mipmap levels will be created.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public int MipLevels;

	/// <summary>
	/// If not None, causes the texture data to be compressed using this format after all other post-processing is applied.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public CompressionFormat Compression;

	/// <summary>
	/// If true, the texture will be processed as if it is a normal map.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool IsNormalMap;

	/// <summary>
	/// Returns whether this PostProcessParams is equal to the specified other PostProcessParams.
	/// </summary>
	public readonly bool Equals(PostProcessParams other)
	{
		if (ColorKey.Equals(other.ColorKey) && MultiplyByAlpha == other.MultiplyByAlpha && FixTransparentColors == other.FixTransparentColors)
		{
			IntVector2? resizeTo = ResizeTo;
			IntVector2? resizeTo2 = other.ResizeTo;
			if (resizeTo.HasValue == resizeTo2.HasValue && (!resizeTo.HasValue || resizeTo.GetValueOrDefault() == resizeTo2.GetValueOrDefault()) && MipLevels == other.MipLevels && Compression == other.Compression)
			{
				return IsNormalMap == other.IsNormalMap;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether this PostProcessParams is equal to the specified other object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is PostProcessParams p)
		{
			return Equals(p);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this PostProcessParams.
	/// </summary>
	/// <returns></returns>
	public override readonly int GetHashCode()
	{
		return HashCode.Combine(ColorKey, MultiplyByAlpha, FixTransparentColors, ResizeTo, MipLevels, Compression, IsNormalMap);
	}

	/// <summary>
	/// Writes this PostProcessParams struct to the specified BinaryWriter.
	/// </summary>
	public readonly void WriteTo(BinaryWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(ColorKey);
		writer.Write(MultiplyByAlpha);
		writer.Write(FixTransparentColors);
		IntVector2? resizeTo = ResizeTo;
		if (resizeTo.HasValue)
		{
			IntVector2 resizeTo2 = resizeTo.GetValueOrDefault();
			writer.Write(value: true);
			writer.Write(resizeTo2);
		}
		else
		{
			writer.Write(value: false);
		}
		writer.Write(MipLevels);
		writer.Write((byte)Compression);
		writer.Write(IsNormalMap);
	}

	/// <summary>
	/// Reads a PostProcessParams from the specified BinaryReader.
	/// </summary>
	public PostProcessParams ReadFrom(BinaryReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		PostProcessParams ret = default;
		ret.ColorKey = reader.ReadIntColor();
		ret.MultiplyByAlpha = reader.ReadBoolean();
		ret.FixTransparentColors = reader.ReadBoolean();
		ret.ResizeTo = (reader.ReadBoolean() ? new IntVector2?(reader.ReadIntVector2()) : ((IntVector2?)null));
		ret.MipLevels = reader.ReadInt32();
		ret.Compression = (CompressionFormat)reader.ReadByte();
		ret.IsNormalMap = reader.ReadBoolean();
		return ret;
	}

	/// <summary>
	/// Returns whether the specified PostProcessParams structs are equal.
	/// </summary>
	public static bool operator ==(PostProcessParams p1, PostProcessParams p2)
	{
		return p1.Equals(p2);
	}

	/// <summary>
	/// Returns whether the specified PostProcessParams structs are not equal.
	/// </summary>
	public static bool operator !=(PostProcessParams p1, PostProcessParams p2)
	{
		return !p1.Equals(p2);
	}
}
