using System;
using System.Collections.Generic;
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
/// Specifies the behavior of the depth buffer.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
public struct DepthBufferMode : IEquatable<DepthBufferMode>, IBinarySerializable, IBaseSerializable<BinarySerializer, BinaryWriter>, IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IObjectBitsSerializable, IBaseSerializable<ObjectBitsSerializer, OBNode>, IBinaryContentDeserializable, IBaseContentDeserializable<BinarySerializer, BinaryReader>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>, IObjectBitsContentDeserializable, IBaseContentDeserializable<ObjectBitsSerializer, OBNode>
{
	/// <summary>
	/// The depth buffer will be both tested and written.
	/// </summary>
	public static readonly DepthBufferMode Enabled;

	/// <summary>
	/// The depth buffer will neither be tested nor written.
	/// </summary>
	public static readonly DepthBufferMode Disabled;

	/// <summary>
	/// The depth buffer will be tested but not written.
	/// </summary>
	public static readonly DepthBufferMode TestOnly;

	/// <summary>
	/// The depth buffer will be written but not tested.
	/// </summary>
	public static readonly DepthBufferMode WriteOnly;

	private static readonly Dictionary<string, DepthBufferMode> s_builtinModes;

	private const byte FLAG_TESTING_ENABLED = 1;

	private const byte FLAG_WRITING_ENABLED = 2;

	private byte _flags = 0;

	/// <summary>
	/// Gets or sets whether the existing values in the depth buffer of the current RenderTarget (or
	/// window if RenderTarget is null) will be tested against the depth of each rendered pixel when
	/// drawing. If the depth of the new pixel is greater than the depth of the existing pixel,
	/// then the pixel won't be drawn.
	/// </summary>
	[Serialize(Optional = true, DefaultValue = false, InheritMember = true)]
	[PortableHash]
	public bool TestingEnabled
	{
		readonly get
		{
			return (_flags & 1) != 0;
		}
		set
		{
			if (value)
			{
				_flags |= 1;
			}
			else
			{
				_flags &= 254;
			}
		}
	}

	/// <summary>
	/// Gets or sets whether the values stored in the depth buffer of the current RenderTarget (or
	/// window if RenderTarget is null) will be set to the depth values of each new pixel that is drawn.
	/// </summary>
	[Serialize(Optional = true, DefaultValue = false, InheritMember = true)]
	[PortableHash]
	public bool WritingEnabled
	{
		readonly get
		{
			return (_flags & 2) != 0;
		}
		set
		{
			if (value)
			{
				_flags |= 2;
			}
			else
			{
				_flags &= 253;
			}
		}
	}

	/// <summary>
	/// Static initializer.
	/// </summary>
	static DepthBufferMode()
	{
		Enabled = new DepthBufferMode(testingEnabled: true, writingEnabled: true);
		Disabled = new DepthBufferMode(testingEnabled: false, writingEnabled: false);
		TestOnly = new DepthBufferMode(testingEnabled: true, writingEnabled: false);
		WriteOnly = new DepthBufferMode(testingEnabled: false, writingEnabled: true);
		s_builtinModes = new Dictionary<string, DepthBufferMode>(StringComparer.OrdinalIgnoreCase);
		Type type = typeof(DepthBufferMode);
		FieldInfo[] fields = type.GetFields(BindingFlags.Static | BindingFlags.Public);
		foreach (FieldInfo fi in fields)
		{
			if (fi.FieldType == type)
			{
				s_builtinModes.Add(fi.Name, (DepthBufferMode)fi.GetValue(null));
			}
		}
	}

	/// <summary>
	/// Initializes a new DepthBufferMode.
	/// </summary>
	/// <param name="testingEnabled">
	/// Whether the existing values in the depth buffer of the current RenderTarget (or
	/// window if RenderTarget is null) will be tested against the depth of each rendered pixel when
	/// drawing. If the depth of the new pixel is greater than the depth of the existing pixel,
	/// then the pixel won't be drawn.
	/// </param>
	/// <param name="writingEnabled">
	/// Whether the values stored in the depth buffer of the current RenderTarget (or
	/// window if RenderTarget is null) will be set to the depth values of each new pixel that is drawn.
	/// </param>
	public DepthBufferMode(bool testingEnabled, bool writingEnabled)
	{
		if (testingEnabled)
		{
			_flags |= 1;
		}
		if (writingEnabled)
		{
			_flags |= 2;
		}
	}

	/// <summary>
	/// Returns whether this DepthBufferMode is equal to the specified other DepthBufferMode.
	/// </summary>
	public readonly bool Equals(DepthBufferMode other)
	{
		return _flags == other._flags;
	}

	/// <summary>
	/// Returns whether this DepthBufferMode is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is DepthBufferMode dbm)
		{
			return Equals(dbm);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this DepthBufferMode.
	/// </summary>
	public override readonly int GetHashCode()
	{
		return _flags.GetHashCode();
	}

	/// <summary>
	/// Returns the string representation of this DepthBufferMode.
	/// </summary>
	public override readonly string ToString()
	{
		return $"TestingEnabled: {TestingEnabled}, WritingEnabled: {WritingEnabled}";
	}

	/// <summary>
	/// Writes this object to the specified BinaryWriter.
	/// </summary>
	readonly void IBaseSerializable<BinarySerializer, BinaryWriter>.WriteTo(BinarySerializer s, BinaryWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.Write(_flags);
	}

	/// <summary>
	/// Writes this object to the specified ObjectBits node.
	/// </summary>
	readonly void IBaseSerializable<ObjectBitsSerializer, OBNode>.WriteTo(ObjectBitsSerializer s, OBNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryWriter writer = node.GetDataWriter();
		writer.Write(_flags);
	}

	/// <summary>
	/// Writes this object to the specified ObjectText node.
	/// </summary>
	readonly void IBaseSerializable<ObjectTextSerializer, IOTNode>.WriteTo(ObjectTextSerializer s, IOTNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if ((node is OTFieldNode || node is OTVoidNode) && s_builtinModes.Values.Contains(this))
		{
			DepthBufferMode dbm = this;
			s.Write(node, s_builtinModes.First((KeyValuePair<string, DepthBufferMode> kvp) => kvp.Value == dbm).Key);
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
		_flags = source.ReadByte();
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectBitsSerializer, OBNode>.ReadContentFrom(ObjectBitsSerializer s, OBNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryReader reader = source.GetDataReader();
		_flags = reader.ReadByte();
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectTextSerializer, IOTNode>.ReadContentFrom(ObjectTextSerializer s, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (source is OTFieldNode)
		{
			_flags = s_builtinModes[s.Read<string>(source)]._flags;
			return;
		}
		object dbm = default(DepthBufferMode);
		s.ReflectiveRead(source, dbm, forceNoOption: false, null, member);
		_flags = ((DepthBufferMode)dbm)._flags;
	}

	/// <summary>
	/// Returns whether the specified DepthBufferMode objects are equal.
	/// </summary>
	public static bool operator ==(DepthBufferMode dbm1, DepthBufferMode dbm2)
	{
		return dbm1.Equals(dbm2);
	}

	/// <summary>
	/// Returns whether the specified DepthBufferMode objects are not equal.
	/// </summary>
	public static bool operator !=(DepthBufferMode dbm1, DepthBufferMode dbm2)
	{
		return !dbm1.Equals(dbm2);
	}

	/// <summary>
	/// Explicitly converts this DepthBufferMode to a single byte.
	/// </summary>
	public static explicit operator byte(DepthBufferMode dbm)
	{
		return dbm._flags;
	}
}
