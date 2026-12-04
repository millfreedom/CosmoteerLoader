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
/// Specifies the behavior of the stencil buffer.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
public struct StencilBufferMode : IEquatable<StencilBufferMode>, IBinarySerializable, IBaseSerializable<BinarySerializer, BinaryWriter>, IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IObjectBitsSerializable, IBaseSerializable<ObjectBitsSerializer, OBNode>, IBinaryContentDeserializable, IBaseContentDeserializable<BinarySerializer, BinaryReader>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>, IObjectBitsContentDeserializable, IBaseContentDeserializable<ObjectBitsSerializer, OBNode>
{
	/// <summary>
	/// The stencil buffer will be neither tested or modified.
	/// </summary>
	public static readonly StencilBufferMode Disabled;

	private static readonly Dictionary<string, StencilBufferMode> s_builtinModes;

	private const int MODE_TEST_MASK_OFFSET = 0;

	private const uint MODE_TEST_MASK_MASK = 255u;

	private const int MODE_WRITE_MASK_OFFSET = 8;

	private const uint MODE_WRITE_MASK_MASK = 65280u;

	private const int MODE_REFERENCE_OFFSET = 16;

	private const uint MODE_REFERENCE_MASK = 16711680u;

	private const int MODE_COMPARISON_OFFSET = 24;

	private const uint MODE_COMPARISON_MASK = 251658240u;

	private const int MODE_MODIFICATION_OFFSET = 28;

	private const uint MODE_MODIFICATION_MASK = 4026531840u;

	private uint _mode = 0u;

	/// <summary>
	/// Gets or sets the bit mask applied to existing values in the stencil buffer before those
	/// values are compared (using the current StencilComparison) against the current StencilReference.
	/// </summary>
	[Serialize(Optional = true, DefaultValue = byte.MaxValue, InheritMember = true)]
	[PortableHash]
	public byte TestMask
	{
		readonly get
		{
			return (byte)_mode;
		}
		set
		{
			_mode &= 4294967040u;
			_mode |= value;
		}
	}

	/// <summary>
	/// Gets or sets the bit mask that indicates which bits of each pixel in the stencil buffer
	/// will be modified (assuming StencilWritingEnabled is true) for each pixel that passes the
	/// stencil test.
	/// </summary>
	[Serialize(Optional = true, DefaultValue = byte.MaxValue, InheritMember = true)]
	[PortableHash]
	public byte WriteMask
	{
		readonly get
		{
			return (byte)(_mode >> 8);
		}
		set
		{
			_mode &= 4294902015u;
			_mode |= (uint)(value << 8);
		}
	}

	/// <summary>
	/// Gets or sets the value against which existing stencil values are compared
	/// when TestMask is non-zero.
	/// </summary>
	[Serialize(Optional = true, DefaultValue = 0, InheritMember = true)]
	[PortableHash]
	public byte Reference
	{
		readonly get
		{
			return (byte)(_mode >> 16);
		}
		set
		{
			_mode &= 4278255615u;
			_mode |= (uint)(value << 16);
		}
	}

	/// <summary>
	/// Gets or sets the function used to compare existing stencil buffer values (masked with TestMask)
	/// of each rendered pixel with the current StencilReference value. If the test fails, then the
	/// pixel won't be drawn.
	/// </summary>
	[Serialize(Optional = true, DefaultValue = StencilComparison.AlwaysPass, InheritMember = true)]
	[PortableHash]
	public StencilComparison Comparison
	{
		readonly get
		{
			return (StencilComparison)((_mode & 0xF000000) >> 24);
		}
		set
		{
			if (!Enum.IsDefined(value))
			{
				throw new InvalidEnumArgumentException("value", (int)value, typeof(StencilComparison));
			}
			_mode &= 4043309055u;
			_mode |= (uint)value << 24;
		}
	}

	/// <summary>
	/// Gets or sets how the existing pixels in the stencil should be modified for every pixel
	/// that passes the stencil test. Only the bits set in WriteMask will actually be changed.
	/// </summary>
	[Serialize(Optional = true, DefaultValue = StencilModification.ReplaceWithReference, InheritMember = true)]
	[PortableHash]
	public StencilModification Modification
	{
		readonly get
		{
			return (StencilModification)((_mode & 0xF0000000u) >> 28);
		}
		set
		{
			if (!Enum.IsDefined(value))
			{
				throw new InvalidEnumArgumentException("value", (int)value, typeof(StencilModification));
			}
			_mode &= 268435455u;
			_mode |= (uint)value << 28;
		}
	}

	/// <summary>
	/// Static initializer.
	/// </summary>
	static StencilBufferMode()
	{
		Disabled = new StencilBufferMode(0, 0, 0, StencilComparison.AlwaysPass, StencilModification.None);
		s_builtinModes = new Dictionary<string, StencilBufferMode>(StringComparer.OrdinalIgnoreCase);
		Type type = typeof(StencilBufferMode);
		FieldInfo[] fields = type.GetFields(BindingFlags.Static | BindingFlags.Public);
		foreach (FieldInfo fi in fields)
		{
			if (fi.FieldType == type)
			{
				s_builtinModes.Add(fi.Name, (StencilBufferMode)fi.GetValue(null));
			}
		}
	}

	/// <summary>
	/// Initializes a new StencilBufferMode.
	/// </summary>
	/// <param name="testMask">
	/// The bit mask applied to existing values in the stencil buffer before those
	/// values are compared (using the current StencilComparison) against the current StencilReference.
	/// </param>
	/// <param name="writeMask">
	/// The bit mask that indicates which bits of each pixel in the stencil buffer
	/// will be modified (assuming StencilWritingEnabled is true) for each pixel that passes the
	/// stencil test.
	/// </param>
	/// <param name="reference">
	/// The value against which existing stencil values are compared
	/// when TestMask is non-zero.
	/// </param>
	/// <param name="comparison">
	/// The function used to compare existing stencil buffer values (masked with TestMask)
	/// of each rendered pixel with the current StencilReference value. If the test fails, then the
	/// pixel won't be drawn.
	/// </param>
	/// <param name="modification">
	/// How the existing pixels in the stencil should be modified for every pixel
	/// that passes the stencil test. Only the bits set in WriteMask will actually be changed.
	/// </param>
	public StencilBufferMode(byte testMask, byte writeMask, byte reference, StencilComparison comparison, StencilModification modification)
	{
		TestMask = testMask;
		WriteMask = writeMask;
		Reference = reference;
		Comparison = comparison;
		Modification = modification;
	}

	/// <summary>
	/// Returns whether this StencilBufferMode is equal to the specified other StencilBufferMode.
	/// </summary>
	public readonly bool Equals(StencilBufferMode other)
	{
		return _mode == other._mode;
	}

	/// <summary>
	/// Returns whether this StencilBufferMode is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is StencilBufferMode sbm)
		{
			return Equals(sbm);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this StencilBufferMode.
	/// </summary>
	public override readonly int GetHashCode()
	{
		return (int)_mode;
	}

	/// <summary>
	/// Returns the string representation of this StencilBufferMode.
	/// </summary>
	public override readonly string ToString()
	{
		return $"TestMask: {TestMask}, WriteMask: {WriteMask}, Reference: {Reference}, Comparison: {Comparison}, Modification: {Modification}";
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
			StencilBufferMode sbm = this;
			s.Write(node, s_builtinModes.First((KeyValuePair<string, StencilBufferMode> kvp) => kvp.Value == sbm).Key);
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
		object sbm = default(StencilBufferMode);
		s.ReflectiveRead(source, sbm, forceNoOption: false, null, member);
		_mode = ((StencilBufferMode)sbm)._mode;
	}

	/// <summary>
	/// Returns whether the specified StencilBufferMode objects are equal.
	/// </summary>
	public static bool operator ==(StencilBufferMode sbm1, StencilBufferMode sbm2)
	{
		return sbm1.Equals(sbm2);
	}

	/// <summary>
	/// Returns whether the specified StencilBufferMode objects are not equal.
	/// </summary>
	public static bool operator !=(StencilBufferMode sbm1, StencilBufferMode sbm2)
	{
		return !sbm1.Equals(sbm2);
	}

	/// <summary>
	/// Explicitly converts a StencilBufferMode to an unsigned 32-bit integer.
	/// </summary>
	public static explicit operator uint(StencilBufferMode sbm)
	{
		return sbm._mode;
	}
}
