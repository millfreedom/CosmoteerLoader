using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using Halfling.ObjectBits;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.Binary;
using Halfling.Serialization.ObjectBits;
using Halfling.Serialization.ObjectText;

namespace Halfling.Graphics;

/// <summary>
/// Specifies how pixels in the color buffer are modified as additional pixels are rendered overtop.
/// </summary>
/// <remarks>
/// Blending of the RGB color channels is defined by the equation: RgbOperator([sourceRGB] * SourceRgbFactor, [destRGB] * DestRgbFactor)
/// Blending of the alpha channel is defined by the equation: AlphaOperator([sourceAlpha] * SourceAlphaFactor, [destAlpha] * DestAlphaFactor)
/// </remarks>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
public struct TargetBlendMode : IEquatable<TargetBlendMode>, IBinarySerializable, IBaseSerializable<BinarySerializer, BinaryWriter>, IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IObjectBitsSerializable, IBaseSerializable<ObjectBitsSerializer, OBNode>, IBinaryContentDeserializable, IBaseContentDeserializable<BinarySerializer, BinaryReader>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>, IObjectBitsContentDeserializable, IBaseContentDeserializable<ObjectBitsSerializer, OBNode>
{
	/// <summary>
	/// The source pixel will be interpolated onto the existing destination pixel using the source pixel's alpha value.
	/// </summary>
	public static readonly TargetBlendMode AlphaBlend;

	/// <summary>
	/// The source pixel will be interpolated onto the existing destination pixel using the source pixel's alpha value,
	/// except that it is assumed that the source pixel's RGB channels will already have been multiplied by its
	/// alpha channel by the pixel shader.
	/// </summary>
	public static readonly TargetBlendMode AlphaBlendPreMultiplied;

	/// <summary>
	/// The destination pixel will be set to equal the source pixel, regardless
	/// of the existing destination pixel.
	/// </summary>
	public static readonly TargetBlendMode ReplaceNoBlend;

	/// <summary>
	/// The color and alpha channels of the source pixel will be added to those of the existing destination pixel.
	/// </summary>
	public static readonly TargetBlendMode Add;

	/// <summary>
	/// The color and alpha channels of the source pixel will be added to those of the existing destination pixel.
	/// </summary>
	public static readonly TargetBlendMode AddAlphaBlend;

	/// <summary>
	/// The color and alpha channels of the source pixel will be subtracted from those of the existing destination pixel.
	/// </summary>
	public static readonly TargetBlendMode SubtractSourceFromDest;

	/// <summary>
	/// The color and alpha channels of the existing destination pixel will be subtracted from those of the source pixel.
	/// </summary>
	public static readonly TargetBlendMode SubtractDestFromSource;

	/// <summary>
	/// The color and alpha channels of the source pixel will be multiplied with those of the destination pixel.
	/// </summary>
	public static readonly TargetBlendMode Multiply;

	/// <summary>
	/// The color and alpha channels of the destination pixel will be individually set to the lesser of
	/// those of the source and existing destination pixels.
	/// </summary>
	public static readonly TargetBlendMode Min;

	/// <summary>
	/// The color and alpha channels of the destination pixel will be individually set to the greater of
	/// those of the source and existing destination pixels.
	/// </summary>
	public static readonly TargetBlendMode Max;

	private static readonly Dictionary<string, TargetBlendMode> s_builtinModes;

	private const int MODE_SOURCE_RGB_FACTOR_OFFSET = 0;

	private const uint MODE_SOURCE_RGB_FACTOR_MASK = 15u;

	private const int MODE_DEST_RGB_FACTOR_OFFSET = 4;

	private const uint MODE_DEST_RGB_FACTOR_MASK = 240u;

	private const int MODE_RGB_OPERATOR_OFFSET = 8;

	private const uint MODE_RGB_OPERATOR_MASK = 3840u;

	private const int MODE_SOURCE_ALPHA_FACTOR_OFFSET = 12;

	private const uint MODE_SOURCE_ALPHA_FACTOR_MASK = 61440u;

	private const int MODE_DEST_ALPHA_FACTOR_OFFSET = 16;

	private const uint MODE_DEST_ALPHA_FACTOR_MASK = 983040u;

	private const int MODE_ALPHA_OPERATOR_OFFSET = 20;

	private const uint MODE_ALPHA_OPERATOR_MASK = 15728640u;

	private uint _mode = 0u;

	/// <summary>
	/// Gets or sets the SourceRgbFactor parameter for every RGB channel in the equation:
	/// RgbOperator([sourceRGB] * SourceRgbFactor, [destRGB] * DestRgbFactor)
	/// </summary>
	[Serialize(Optional = true, DefaultValue = BlendFactor.SourceAlpha, InheritMember = true)]
	[PortableHash]
	public BlendFactor SourceRgbFactor
	{
		readonly get
		{
			return (BlendFactor)(_mode & 0xF);
		}
		set
		{
			if (!Enum.IsDefined(value))
			{
				throw new InvalidEnumArgumentException("value", (int)value, typeof(BlendFactor));
			}
			_mode &= 4294967280u;
			_mode |= (uint)value;
		}
	}

	/// <summary>
	/// Gets or sets the DestRgbFactor parameter for every RGB channel in the equation:
	/// RgbOperator([sourceRGB] * SourceRgbFactor, [destRGB] * DestRgbFactor)
	/// </summary>
	[Serialize(Optional = true, DefaultValue = BlendFactor.InverseSourceAlpha, InheritMember = true)]
	[PortableHash]
	public BlendFactor DestRgbFactor
	{
		readonly get
		{
			return (BlendFactor)((_mode & 0xF0) >> 4);
		}
		set
		{
			if (!Enum.IsDefined(value))
			{
				throw new InvalidEnumArgumentException("value", (int)value, typeof(BlendFactor));
			}
			_mode &= 4294967055u;
			_mode |= (uint)value << 4;
		}
	}

	/// <summary>
	/// Gets or sets the RgbOperator function for every RGB channel in the equation:
	/// RgbOperator([sourceRGB] * SourceRgbFactor, [destRGB] * DestRgbFactor)
	/// </summary>
	[Serialize(Optional = true, DefaultValue = BlendOperator.Add, InheritMember = true)]
	[PortableHash]
	public BlendOperator RgbOperator
	{
		readonly get
		{
			return (BlendOperator)((_mode & 0xF00) >> 8);
		}
		set
		{
			if (!Enum.IsDefined(value))
			{
				throw new InvalidEnumArgumentException("value", (int)value, typeof(BlendOperator));
			}
			_mode &= 4294963455u;
			_mode |= (uint)value << 8;
		}
	}

	/// <summary>
	/// Gets or sets the SourceAlphaFactor parameter for the alpha channel in the equation:
	/// AlphaOperator([sourceAlpha] * SourceAlphaFactor, [destAlpha] * DestAlphaFactor)
	/// </summary>
	[Serialize(Optional = true, DefaultValue = BlendFactor.InverseDestAlpha, InheritMember = true)]
	[PortableHash]
	public BlendFactor SourceAlphaFactor
	{
		readonly get
		{
			return (BlendFactor)((_mode & 0xF000) >> 12);
		}
		set
		{
			if (!Enum.IsDefined(value))
			{
				throw new InvalidEnumArgumentException("value", (int)value, typeof(BlendFactor));
			}
			if (value == BlendFactor.SourceColor || value == BlendFactor.InverseSourceColor || value == BlendFactor.DestColor || value == BlendFactor.InverseDestColor)
			{
				throw new ArgumentException("Cannot use a *Color BlendFactor with SourceAlphaFactor or DestAlphaFactor.", "value");
			}
			_mode &= 4294905855u;
			_mode |= (uint)value << 12;
		}
	}

	/// <summary>
	/// Gets or sets the DestAlphaFactor parameter for the alpha channel in the equation:
	/// AlphaOperator([sourceAlpha] * SourceAlphaFactor, [destAlpha] * DestAlphaFactor)
	/// </summary>
	[Serialize(Optional = true, DefaultValue = BlendFactor.One, InheritMember = true)]
	[PortableHash]
	public BlendFactor DestAlphaFactor
	{
		readonly get
		{
			return (BlendFactor)((_mode & 0xF0000) >> 16);
		}
		set
		{
			if (!Enum.IsDefined(value))
			{
				throw new InvalidEnumArgumentException("value", (int)value, typeof(BlendFactor));
			}
			if (value == BlendFactor.SourceColor || value == BlendFactor.InverseSourceColor || value == BlendFactor.DestColor || value == BlendFactor.InverseDestColor)
			{
				throw new ArgumentException("Cannot use a *Color BlendFactor with SourceAlphaFactor or DestAlphaFactor.", "value");
			}
			_mode &= 4293984255u;
			_mode |= (uint)value << 16;
		}
	}

	/// <summary>
	/// Gets or sets the AlphaOperator function for the alpha channel in the equation:
	/// AlphaOperator([sourceAlpha] * SourceAlphaFactor, [destAlpha] * DestAlphaFactor)
	/// </summary>
	[Serialize(Optional = true, DefaultValue = BlendOperator.Add, InheritMember = true)]
	[PortableHash]
	public BlendOperator AlphaOperator
	{
		readonly get
		{
			return (BlendOperator)((_mode & 0xF00000) >> 20);
		}
		set
		{
			if (!Enum.IsDefined(value))
			{
				throw new InvalidEnumArgumentException("value", (int)value, typeof(BlendOperator));
			}
			_mode &= 4279238655u;
			_mode |= (uint)value << 20;
		}
	}

	/// <summary>
	/// Static initializer.
	/// </summary>
	static TargetBlendMode()
	{
		AlphaBlend = new TargetBlendMode(BlendFactor.SourceAlpha, BlendFactor.InverseSourceAlpha, BlendOperator.Add, BlendFactor.InverseDestAlpha, BlendFactor.One, BlendOperator.Add);
		AlphaBlendPreMultiplied = new TargetBlendMode(BlendFactor.One, BlendFactor.InverseSourceAlpha, BlendOperator.Add, BlendFactor.InverseDestAlpha, BlendFactor.One, BlendOperator.Add);
		ReplaceNoBlend = new TargetBlendMode(BlendFactor.One, BlendFactor.Zero, BlendOperator.Add, BlendFactor.One, BlendFactor.Zero, BlendOperator.Add);
		Add = new TargetBlendMode(BlendFactor.One, BlendFactor.One, BlendOperator.Add, BlendFactor.One, BlendFactor.One, BlendOperator.Add);
		AddAlphaBlend = new TargetBlendMode(BlendFactor.SourceAlpha, BlendFactor.One, BlendOperator.Add, BlendFactor.One, BlendFactor.One, BlendOperator.Add);
		SubtractSourceFromDest = new TargetBlendMode(BlendFactor.One, BlendFactor.One, BlendOperator.SubtractSourceFromDest, BlendFactor.One, BlendFactor.One, BlendOperator.SubtractSourceFromDest);
		SubtractDestFromSource = new TargetBlendMode(BlendFactor.One, BlendFactor.One, BlendOperator.SubtractDestFromSource, BlendFactor.One, BlendFactor.One, BlendOperator.SubtractDestFromSource);
		Multiply = new TargetBlendMode(BlendFactor.DestColor, BlendFactor.Zero, BlendOperator.Add, BlendFactor.DestAlpha, BlendFactor.Zero, BlendOperator.Add);
		Min = new TargetBlendMode(BlendFactor.One, BlendFactor.One, BlendOperator.Min, BlendFactor.One, BlendFactor.One, BlendOperator.Min);
		Max = new TargetBlendMode(BlendFactor.One, BlendFactor.One, BlendOperator.Max, BlendFactor.One, BlendFactor.One, BlendOperator.Max);
		s_builtinModes = new Dictionary<string, TargetBlendMode>(StringComparer.OrdinalIgnoreCase);
		Type type = typeof(TargetBlendMode);
		FieldInfo[] fields = type.GetFields(BindingFlags.Static | BindingFlags.Public);
		foreach (FieldInfo fi in fields)
		{
			if (fi.FieldType == type)
			{
				s_builtinModes.Add(fi.Name, (TargetBlendMode)fi.GetValue(null));
			}
		}
	}

	/// <summary>
	/// Initializes a new TargetBlendMode.
	/// </summary>
	/// <param name="sourceRgbFactor">
	/// The SourceRgbFactor parameter for every RGB channel in the equation:
	/// RgbOperator([sourceRGB] * SourceRgbFactor, [destRGB] * DestRgbFactor)
	/// </param>
	/// <param name="destRgbFactor">
	/// The DestRgbFactor parameter for every RGB channel in the equation:
	/// RgbOperator([sourceRGB] * SourceRgbFactor, [destRGB] * DestRgbFactor)
	/// </param>
	/// <param name="rgbOperator">
	/// The RgbOperator function for every RGB channel in the equation:
	/// RgbOperator([sourceRGB] * SourceRgbFactor, [destRGB] * DestRgbFactor)
	/// </param>
	/// <param name="sourceAlphaFactor">
	/// The SourceAlphaFactor parameter for the alpha channel in the equation:
	/// AlphaOperator([sourceAlpha] * SourceAlphaFactor, [destAlpha] * DestAlphaFactor)
	/// </param>
	/// <param name="destAlphaFactor">
	/// The DestAlphaFactor parameter for the alpha channel in the equation:
	/// AlphaOperator([sourceAlpha] * SourceAlphaFactor, [destAlpha] * DestAlphaFactor)
	/// </param>
	/// <param name="alphaOperator">
	/// The AlphaOperator function for the alpha channel in the equation:
	/// AlphaOperator([sourceAlpha] * SourceAlphaFactor, [destAlpha] * DestAlphaFactor)
	/// </param>
	public TargetBlendMode(BlendFactor sourceRgbFactor, BlendFactor destRgbFactor, BlendOperator rgbOperator, BlendFactor sourceAlphaFactor, BlendFactor destAlphaFactor, BlendOperator alphaOperator)
	{
		SourceRgbFactor = sourceRgbFactor;
		DestRgbFactor = destRgbFactor;
		RgbOperator = rgbOperator;
		SourceAlphaFactor = sourceAlphaFactor;
		DestAlphaFactor = destAlphaFactor;
		AlphaOperator = alphaOperator;
	}

	/// <summary>
	/// Returns whether this TargetBlendMode is equal to the specified TargetBlendMode.
	/// </summary>
	public readonly bool Equals(TargetBlendMode other)
	{
		return _mode == other._mode;
	}

	/// <summary>
	/// Returns whether this TargetBlendMode is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is TargetBlendMode tbm)
		{
			return Equals(tbm);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this TargetBlendMode.
	/// </summary>
	public override readonly int GetHashCode()
	{
		return (int)_mode;
	}

	/// <summary>
	/// Returns the string representation of this TargetBlendMode.
	/// </summary>
	public override readonly string ToString()
	{
		return $"SourceRgbFactor: {SourceRgbFactor}, DestRgbFactor: {DestRgbFactor}, RgbOperator: {RgbOperator}, SourceAlphaFactor: {SourceAlphaFactor}, DestAlphaFactor: {DestAlphaFactor}, AlphaOperator: {AlphaOperator}";
	}

	/// <summary>
	/// Writes this object to the specified BinaryWriter.
	/// </summary>
	readonly void IBaseSerializable<BinarySerializer, BinaryWriter>.WriteTo(BinarySerializer s, BinaryWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.Write(_mode);
	}

	/// <summary>
	/// Writes this object to the specified ObjectBits node.
	/// </summary>
	readonly void IBaseSerializable<ObjectBitsSerializer, OBNode>.WriteTo(ObjectBitsSerializer s, OBNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryWriter writer = node.GetDataWriter();
		writer.Write(_mode);
	}

	/// <summary>
	/// Writes this object to the specified ObjectText node.
	/// </summary>
	readonly void IBaseSerializable<ObjectTextSerializer, IOTNode>.WriteTo(ObjectTextSerializer s, IOTNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if ((node is OTFieldNode || node is OTVoidNode) && s_builtinModes.Values.Contains(this))
		{
			TargetBlendMode tbm = this;
			s.Write(node, s_builtinModes.First((KeyValuePair<string, TargetBlendMode> kvp) => kvp.Value == tbm).Key, WriteFlags.None, null, member);
		}
		else
		{
			s.ReflectiveWrite(node, this, null, member);
		}
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<BinarySerializer, BinaryReader>.ReadContentFrom(BinarySerializer s, BinaryReader source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		_mode = source.ReadUInt32();
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectBitsSerializer, OBNode>.ReadContentFrom(ObjectBitsSerializer s, OBNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryReader reader = source.GetDataReader();
		_mode = reader.ReadUInt32();
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectTextSerializer, IOTNode>.ReadContentFrom(ObjectTextSerializer s, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (source is OTFieldNode)
		{
			_mode = s_builtinModes[s.Read<string>(source, ReadFlags.None, null, member)]._mode;
			return;
		}
		object tbm = default(TargetBlendMode);
		s.ReflectiveRead(source, tbm, forceNoOption: false, null, member);
		_mode = ((TargetBlendMode)tbm)._mode;
	}

	/// <summary>
	/// Returns whether the specified TargetBlendMode objects are equal.
	/// </summary>
	public static bool operator ==(TargetBlendMode tbm1, TargetBlendMode tbm2)
	{
		return tbm1.Equals(tbm2);
	}

	/// <summary>
	/// Returns whether the specified TargetBlendMode objects are not equal.
	/// </summary>
	public static bool operator !=(TargetBlendMode tbm1, TargetBlendMode tbm2)
	{
		return !tbm1.Equals(tbm2);
	}

	/// <summary>
	/// Implicitly converts a TargetBlendMode to an unsigned 32-bit integer.
	/// </summary>
	public static explicit operator uint(TargetBlendMode tbm)
	{
		return tbm._mode;
	}
}
