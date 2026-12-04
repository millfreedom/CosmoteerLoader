using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Quick;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Halfling.Particles.Updaters;

/// <summary>
/// Stores one of any kind of supported particle value type range.
/// </summary>
[StructLayout(LayoutKind.Explicit)]
public struct FlexRange : IEquatable<FlexRange>, IGenericSerializable, IEditable
{
	/// <summary>
	/// The type of value being stored.
	/// </summary>
	[FieldOffset(0)]
	public ParticleDataType Type;

	[FieldOffset(4)]
	public Range<float> FloatRange;

	[FieldOffset(4)]
	public Range<Angle> AngleRange;

	[FieldOffset(4)]
	public Range<Vector2> Vector2Range;

	[FieldOffset(4)]
	public Range<Vector3> Vector3Range;

	[FieldOffset(4)]
	public Range<Vector4> Vector4Range;

	[FieldOffset(4)]
	public Range<Color> ColorRange;

	[FieldOffset(4)]
	public Range<int> IntRange;

	[FieldOffset(4)]
	public Range<IntVector2> IntVector2Range;

	[FieldOffset(4)]
	public Range<IntVector3> IntVector3Range;

	[FieldOffset(4)]
	public Range<IntVector4> IntVector4Range;

	/// <summary>
	/// Initializes a new FlexRange that stores two floats.
	/// </summary>
	public FlexRange(Range<float> floatRange)
	{
		Type = ParticleDataType.Float;
		FloatRange = floatRange;
		Unsafe.SkipInit<Range<Angle>>(out AngleRange);
		Unsafe.SkipInit<Range<Vector2>>(out Vector2Range);
		Unsafe.SkipInit<Range<Vector3>>(out Vector3Range);
		Unsafe.SkipInit<Range<Vector4>>(out Vector4Range);
		Unsafe.SkipInit<Range<Color>>(out ColorRange);
		Unsafe.SkipInit<Range<int>>(out IntRange);
		Unsafe.SkipInit<Range<IntVector2>>(out IntVector2Range);
		Unsafe.SkipInit<Range<IntVector3>>(out IntVector3Range);
		Unsafe.SkipInit<Range<IntVector4>>(out IntVector4Range);
	}

	/// <summary>
	/// Initializes a new FlexRange that stores two angles.
	/// </summary>
	public FlexRange(Range<Angle> angleRange)
	{
		Type = ParticleDataType.Angle;
		AngleRange = angleRange;
		Unsafe.SkipInit<Range<float>>(out FloatRange);
		Unsafe.SkipInit<Range<Vector2>>(out Vector2Range);
		Unsafe.SkipInit<Range<Vector3>>(out Vector3Range);
		Unsafe.SkipInit<Range<Vector4>>(out Vector4Range);
		Unsafe.SkipInit<Range<Color>>(out ColorRange);
		Unsafe.SkipInit<Range<int>>(out IntRange);
		Unsafe.SkipInit<Range<IntVector2>>(out IntVector2Range);
		Unsafe.SkipInit<Range<IntVector3>>(out IntVector3Range);
		Unsafe.SkipInit<Range<IntVector4>>(out IntVector4Range);
	}

	/// <summary>
	/// Initializes a new FlexRange that stores twoVector2s.
	/// </summary>
	public FlexRange(Range<Vector2> vector2DRange)
	{
		Type = ParticleDataType.Vector2;
		Vector2Range = vector2DRange;
		Unsafe.SkipInit<Range<float>>(out FloatRange);
		Unsafe.SkipInit<Range<Angle>>(out AngleRange);
		Unsafe.SkipInit<Range<Vector3>>(out Vector3Range);
		Unsafe.SkipInit<Range<Vector4>>(out Vector4Range);
		Unsafe.SkipInit<Range<Color>>(out ColorRange);
		Unsafe.SkipInit<Range<int>>(out IntRange);
		Unsafe.SkipInit<Range<IntVector2>>(out IntVector2Range);
		Unsafe.SkipInit<Range<IntVector3>>(out IntVector3Range);
		Unsafe.SkipInit<Range<IntVector4>>(out IntVector4Range);
	}

	/// <summary>
	/// Initializes a new FlexRange that stores two Vector3s.
	/// </summary>
	public FlexRange(Range<Vector3> vector3DRange)
	{
		Type = ParticleDataType.Vector3;
		Vector3Range = vector3DRange;
		Unsafe.SkipInit<Range<float>>(out FloatRange);
		Unsafe.SkipInit<Range<Angle>>(out AngleRange);
		Unsafe.SkipInit<Range<Vector2>>(out Vector2Range);
		Unsafe.SkipInit<Range<Vector4>>(out Vector4Range);
		Unsafe.SkipInit<Range<Color>>(out ColorRange);
		Unsafe.SkipInit<Range<int>>(out IntRange);
		Unsafe.SkipInit<Range<IntVector2>>(out IntVector2Range);
		Unsafe.SkipInit<Range<IntVector3>>(out IntVector3Range);
		Unsafe.SkipInit<Range<IntVector4>>(out IntVector4Range);
	}

	/// <summary>
	/// Initializes a new FlexRange that stores two Vector4s.
	/// </summary>
	public FlexRange(Range<Vector4> vector4DRange)
	{
		Type = ParticleDataType.Vector4;
		Vector4Range = vector4DRange;
		Unsafe.SkipInit<Range<float>>(out FloatRange);
		Unsafe.SkipInit<Range<Angle>>(out AngleRange);
		Unsafe.SkipInit<Range<Vector2>>(out Vector2Range);
		Unsafe.SkipInit<Range<Vector3>>(out Vector3Range);
		Unsafe.SkipInit<Range<Color>>(out ColorRange);
		Unsafe.SkipInit<Range<int>>(out IntRange);
		Unsafe.SkipInit<Range<IntVector2>>(out IntVector2Range);
		Unsafe.SkipInit<Range<IntVector3>>(out IntVector3Range);
		Unsafe.SkipInit<Range<IntVector4>>(out IntVector4Range);
	}

	/// <summary>
	/// Initialies a new FlexRange that stores two Colors.
	/// </summary>
	public FlexRange(Range<Color> colorRange)
	{
		Type = ParticleDataType.Color;
		ColorRange = colorRange;
		Unsafe.SkipInit<Range<float>>(out FloatRange);
		Unsafe.SkipInit<Range<Angle>>(out AngleRange);
		Unsafe.SkipInit<Range<Vector2>>(out Vector2Range);
		Unsafe.SkipInit<Range<Vector3>>(out Vector3Range);
		Unsafe.SkipInit<Range<Vector4>>(out Vector4Range);
		Unsafe.SkipInit<Range<int>>(out IntRange);
		Unsafe.SkipInit<Range<IntVector2>>(out IntVector2Range);
		Unsafe.SkipInit<Range<IntVector3>>(out IntVector3Range);
		Unsafe.SkipInit<Range<IntVector4>>(out IntVector4Range);
	}

	/// <summary>
	/// Initializes a new FlexRange that stores two ints.
	/// </summary>
	public FlexRange(Range<int> intRange)
	{
		Type = ParticleDataType.Int;
		IntRange = intRange;
		Unsafe.SkipInit<Range<float>>(out FloatRange);
		Unsafe.SkipInit<Range<Angle>>(out AngleRange);
		Unsafe.SkipInit<Range<Vector2>>(out Vector2Range);
		Unsafe.SkipInit<Range<Vector3>>(out Vector3Range);
		Unsafe.SkipInit<Range<Vector4>>(out Vector4Range);
		Unsafe.SkipInit<Range<Color>>(out ColorRange);
		Unsafe.SkipInit<Range<IntVector2>>(out IntVector2Range);
		Unsafe.SkipInit<Range<IntVector3>>(out IntVector3Range);
		Unsafe.SkipInit<Range<IntVector4>>(out IntVector4Range);
	}

	/// <summary>
	/// Initializes a new FlexRange that stores two IntVector2s.
	/// </summary>
	public FlexRange(Range<IntVector2> intVector2Range)
	{
		Type = ParticleDataType.IntVector2;
		IntVector2Range = intVector2Range;
		Unsafe.SkipInit<Range<float>>(out FloatRange);
		Unsafe.SkipInit<Range<Angle>>(out AngleRange);
		Unsafe.SkipInit<Range<Vector2>>(out Vector2Range);
		Unsafe.SkipInit<Range<Vector3>>(out Vector3Range);
		Unsafe.SkipInit<Range<Vector4>>(out Vector4Range);
		Unsafe.SkipInit<Range<Color>>(out ColorRange);
		Unsafe.SkipInit<Range<int>>(out IntRange);
		Unsafe.SkipInit<Range<IntVector3>>(out IntVector3Range);
		Unsafe.SkipInit<Range<IntVector4>>(out IntVector4Range);
	}

	/// <summary>
	/// Initializes a new FlexRange that stores two IntVector3s.
	/// </summary>
	public FlexRange(Range<IntVector3> intVector3Range)
	{
		Type = ParticleDataType.IntVector3;
		IntVector3Range = intVector3Range;
		Unsafe.SkipInit<Range<float>>(out FloatRange);
		Unsafe.SkipInit<Range<Angle>>(out AngleRange);
		Unsafe.SkipInit<Range<Vector2>>(out Vector2Range);
		Unsafe.SkipInit<Range<Vector3>>(out Vector3Range);
		Unsafe.SkipInit<Range<Vector4>>(out Vector4Range);
		Unsafe.SkipInit<Range<Color>>(out ColorRange);
		Unsafe.SkipInit<Range<int>>(out IntRange);
		Unsafe.SkipInit<Range<IntVector2>>(out IntVector2Range);
		Unsafe.SkipInit<Range<IntVector4>>(out IntVector4Range);
	}

	/// <summary>
	/// Initializes a new FlexRange that stores two IntVector4s.
	/// </summary>
	public FlexRange(Range<IntVector4> intVector4Range)
	{
		Type = ParticleDataType.IntVector4;
		IntVector4Range = intVector4Range;
		Unsafe.SkipInit<Range<float>>(out FloatRange);
		Unsafe.SkipInit<Range<Angle>>(out AngleRange);
		Unsafe.SkipInit<Range<Vector2>>(out Vector2Range);
		Unsafe.SkipInit<Range<Vector3>>(out Vector3Range);
		Unsafe.SkipInit<Range<Vector4>>(out Vector4Range);
		Unsafe.SkipInit<Range<Color>>(out ColorRange);
		Unsafe.SkipInit<Range<int>>(out IntRange);
		Unsafe.SkipInit<Range<IntVector2>>(out IntVector2Range);
		Unsafe.SkipInit<Range<IntVector3>>(out IntVector3Range);
	}

	/// <summary>
	/// Deserializes a FlexRange from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	private FlexRange(GenericSerialReader reader, MemberInfo member)
	{
		Type = reader.ReadFromPath<ParticleDataType>("ValueType", ReadFlags.None, null, member);
		Unsafe.SkipInit<Range<float>>(out FloatRange);
		Unsafe.SkipInit<Range<Angle>>(out AngleRange);
		Unsafe.SkipInit<Range<Vector2>>(out Vector2Range);
		Unsafe.SkipInit<Range<Vector3>>(out Vector3Range);
		Unsafe.SkipInit<Range<Vector4>>(out Vector4Range);
		Unsafe.SkipInit<Range<Color>>(out ColorRange);
		Unsafe.SkipInit<Range<int>>(out IntRange);
		Unsafe.SkipInit<Range<IntVector2>>(out IntVector2Range);
		Unsafe.SkipInit<Range<IntVector3>>(out IntVector3Range);
		Unsafe.SkipInit<Range<IntVector4>>(out IntVector4Range);
		switch (Type)
		{
		case ParticleDataType.Float:
			FloatRange.Min = reader.ReadFromPath<float>("FromValue", ReadFlags.None, null, member);
			FloatRange.Max = reader.ReadFromPath<float>("ToValue", ReadFlags.None, null, member);
			break;
		case ParticleDataType.Angle:
			AngleRange.Min = reader.ReadFromPath<Angle>("FromValue", ReadFlags.None, null, member);
			AngleRange.Max = reader.ReadFromPath<Angle>("ToValue", ReadFlags.None, null, member);
			break;
		case ParticleDataType.Vector2:
			Vector2Range.Min = reader.ReadFromPath<Vector2>("FromValue", ReadFlags.None, null, member);
			Vector2Range.Max = reader.ReadFromPath<Vector2>("ToValue", ReadFlags.None, null, member);
			break;
		case ParticleDataType.Vector3:
			Vector3Range.Min = reader.ReadFromPath<Vector3>("FromValue", ReadFlags.None, null, member);
			Vector3Range.Max = reader.ReadFromPath<Vector3>("ToValue", ReadFlags.None, null, member);
			break;
		case ParticleDataType.Vector4:
			Vector4Range.Min = reader.ReadFromPath<Vector4>("FromValue", ReadFlags.None, null, member);
			Vector4Range.Max = reader.ReadFromPath<Vector4>("ToValue", ReadFlags.None, null, member);
			break;
		case ParticleDataType.Color:
			ColorRange.Min = reader.ReadFromPath<Color>("FromValue", ReadFlags.None, null, member);
			ColorRange.Max = reader.ReadFromPath<Color>("ToValue", ReadFlags.None, null, member);
			break;
		case ParticleDataType.Int:
			IntRange.Min = reader.ReadFromPath<int>("FromValue", ReadFlags.None, null, member);
			IntRange.Max = reader.ReadFromPath<int>("ToValue", ReadFlags.None, null, member);
			break;
		case ParticleDataType.IntVector2:
			IntVector2Range.Min = reader.ReadFromPath<IntVector2>("FromValue", ReadFlags.None, null, member);
			IntVector2Range.Max = reader.ReadFromPath<IntVector2>("ToValue", ReadFlags.None, null, member);
			break;
		case ParticleDataType.IntVector3:
			IntVector3Range.Min = reader.ReadFromPath<IntVector3>("FromValue", ReadFlags.None, null, member);
			IntVector3Range.Max = reader.ReadFromPath<IntVector3>("ToValue", ReadFlags.None, null, member);
			break;
		case ParticleDataType.IntVector4:
			IntVector4Range.Min = reader.ReadFromPath<IntVector4>("FromValue", ReadFlags.None, null, member);
			IntVector4Range.Max = reader.ReadFromPath<IntVector4>("ToValue", ReadFlags.None, null, member);
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Returns whether this FlexRange is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is FlexRange fr)
		{
			return Equals(fr);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this FlexRange is equal to another FlexRange.
	/// </summary>
	public readonly bool Equals(FlexRange other)
	{
		if (Type != other.Type)
		{
			return false;
		}
		return Type switch
		{
			ParticleDataType.Float => FloatRange.Equals(other.FloatRange), 
			ParticleDataType.Angle => AngleRange.Equals(other.AngleRange), 
			ParticleDataType.Vector2 => Vector2Range.Equals(other.Vector2Range), 
			ParticleDataType.Vector3 => Vector3Range.Equals(other.Vector3Range), 
			ParticleDataType.Vector4 => Vector4Range.Equals(other.Vector4Range), 
			ParticleDataType.Color => ColorRange.Equals(other.ColorRange), 
			ParticleDataType.Int => IntRange.Equals(other.IntRange), 
			ParticleDataType.IntVector2 => IntVector2Range.Equals(other.IntVector2Range), 
			ParticleDataType.IntVector3 => IntVector3Range.Equals(other.IntVector3Range), 
			ParticleDataType.IntVector4 => IntVector4Range.Equals(other.IntVector4Range), 
			_ => throw new ArgumentOutOfRangeException(), 
		};
	}

	/// <summary>
	/// Returns the hash code for this FlexRange.
	/// </summary>
	public override readonly int GetHashCode()
	{
		int ret = Type.GetHashCode() * 397;
		return Type switch
		{
			ParticleDataType.Float => ret ^ FloatRange.GetHashCode(), 
			ParticleDataType.Angle => ret ^ AngleRange.GetHashCode(), 
			ParticleDataType.Vector2 => ret ^ Vector2Range.GetHashCode(), 
			ParticleDataType.Vector3 => ret ^ Vector3Range.GetHashCode(), 
			ParticleDataType.Vector4 => ret ^ Vector4Range.GetHashCode(), 
			ParticleDataType.Color => ret ^ ColorRange.GetHashCode(), 
			ParticleDataType.Int => ret ^ IntRange.GetHashCode(), 
			ParticleDataType.IntVector2 => ret ^ IntVector2Range.GetHashCode(), 
			ParticleDataType.IntVector3 => ret ^ IntVector3Range.GetHashCode(), 
			ParticleDataType.IntVector4 => ret ^ IntVector4Range.GetHashCode(), 
			_ => throw new ArgumentOutOfRangeException(), 
		};
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	readonly void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.WriteToPath("ValueType", Type, WriteFlags.None, null, member);
		switch (Type)
		{
		case ParticleDataType.Float:
			writer.WriteToPath("FromValue", FloatRange.Min, WriteFlags.None, null, member);
			writer.WriteToPath("ToValue", FloatRange.Max, WriteFlags.None, null, member);
			break;
		case ParticleDataType.Angle:
			writer.WriteToPath("FromValue", AngleRange.Min, WriteFlags.None, null, member);
			writer.WriteToPath("ToValue", AngleRange.Max, WriteFlags.None, null, member);
			break;
		case ParticleDataType.Vector2:
			writer.WriteToPath("FromValue", Vector2Range.Min, WriteFlags.None, null, member);
			writer.WriteToPath("ToValue", Vector2Range.Max, WriteFlags.None, null, member);
			break;
		case ParticleDataType.Vector3:
			writer.WriteToPath("FromValue", Vector3Range.Min, WriteFlags.None, null, member);
			writer.WriteToPath("ToValue", Vector3Range.Max, WriteFlags.None, null, member);
			break;
		case ParticleDataType.Vector4:
			writer.WriteToPath("FromValue", Vector4Range.Min, WriteFlags.None, null, member);
			writer.WriteToPath("ToValue", Vector4Range.Max, WriteFlags.None, null, member);
			break;
		case ParticleDataType.Color:
			writer.WriteToPath("FromValue", ColorRange.Min, WriteFlags.None, null, member);
			writer.WriteToPath("ToValue", ColorRange.Max, WriteFlags.None, null, member);
			break;
		case ParticleDataType.Int:
			writer.WriteToPath("FromValue", IntRange.Min, WriteFlags.None, null, member);
			writer.WriteToPath("ToValue", IntRange.Max, WriteFlags.None, null, member);
			break;
		case ParticleDataType.IntVector2:
			writer.WriteToPath("FromValue", IntVector2Range.Min, WriteFlags.None, null, member);
			writer.WriteToPath("ToValue", IntVector2Range.Max, WriteFlags.None, null, member);
			break;
		case ParticleDataType.IntVector3:
			writer.WriteToPath("FromValue", IntVector3Range.Min, WriteFlags.None, null, member);
			writer.WriteToPath("ToValue", IntVector3Range.Max, WriteFlags.None, null, member);
			break;
		case ParticleDataType.IntVector4:
			writer.WriteToPath("FromValue", IntVector4Range.Min, WriteFlags.None, null, member);
			writer.WriteToPath("ToValue", IntVector4Range.Max, WriteFlags.None, null, member);
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Returns the EditorFormFactor which indicates how the GUI created by OnEditorGui should be inserted into its parent GUI.
	/// </summary>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	readonly EditorFormFactor IEditable.GetEditorFormFactor(EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
	{
		return EditorFormFactor.Below;
	}

	/// <summary>
	/// Uses the passed QuickGui object to create an editor GUI for this object.
	/// </summary>
	/// <param name="gui">The QuickGui object used to create the GUI.</param>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	/// <returns>The new object value as edited by the user.</returns>
	object? IEditable.OnEditorGui(QuickGui gui, EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
	{
		using (gui.InlineLabelLayout("Type"))
		{
			Type = (ParticleDataType)ef.OnEditorGui(gui, typeof(ParticleDataType), Type, curPath + "/Type", flags);
		}
		using (gui.InlineLabelLayout("From Value"))
		{
			switch (Type)
			{
			case ParticleDataType.Float:
				FloatRange.Min = (float)ef.OnEditorGui(gui, typeof(float), FloatRange.Min, curPath + "/FromValue", flags);
				break;
			case ParticleDataType.Angle:
				AngleRange.Min = (Angle)ef.OnEditorGui(gui, typeof(Angle), AngleRange.Min, curPath + "/FromValue", flags);
				break;
			case ParticleDataType.Vector2:
				Vector2Range.Min = (Vector2)ef.OnEditorGui(gui, typeof(Vector2), Vector2Range.Min, curPath + "/FromValue", flags);
				break;
			case ParticleDataType.Vector3:
				Vector3Range.Min = (Vector3)ef.OnEditorGui(gui, typeof(Vector3), Vector3Range.Min, curPath + "/FromValue", flags);
				break;
			case ParticleDataType.Vector4:
				Vector4Range.Min = (Vector4)ef.OnEditorGui(gui, typeof(Vector4), Vector4Range.Min, curPath + "/FromValue", flags);
				break;
			case ParticleDataType.Color:
				ColorRange.Min = (Color)ef.OnEditorGui(gui, typeof(Color), ColorRange.Min, curPath + "/FromValue", flags);
				break;
			case ParticleDataType.Int:
				IntRange.Min = (int)ef.OnEditorGui(gui, typeof(int), IntRange.Min, curPath + "/FromValue", flags);
				break;
			case ParticleDataType.IntVector2:
				IntVector2Range.Min = (IntVector2)ef.OnEditorGui(gui, typeof(IntVector2), IntVector2Range.Min, curPath + "/FromValue", flags);
				break;
			case ParticleDataType.IntVector3:
				IntVector3Range.Min = (IntVector3)ef.OnEditorGui(gui, typeof(IntVector3), IntVector3Range.Min, curPath + "/FromValue", flags);
				break;
			case ParticleDataType.IntVector4:
				IntVector4Range.Min = (IntVector4)ef.OnEditorGui(gui, typeof(IntVector4), IntVector4Range.Min, curPath + "/FromValue", flags);
				break;
			default:
				throw new ArgumentOutOfRangeException();
			}
		}
		using (gui.InlineLabelLayout("To Value"))
		{
			switch (Type)
			{
			case ParticleDataType.Float:
				FloatRange.Max = (float)ef.OnEditorGui(gui, typeof(float), FloatRange.Max, curPath + "/ToValue", flags);
				break;
			case ParticleDataType.Angle:
				AngleRange.Max = (Angle)ef.OnEditorGui(gui, typeof(Angle), AngleRange.Max, curPath + "/ToValue", flags);
				break;
			case ParticleDataType.Vector2:
				Vector2Range.Max = (Vector2)ef.OnEditorGui(gui, typeof(Vector2), Vector2Range.Max, curPath + "/ToValue", flags);
				break;
			case ParticleDataType.Vector3:
				Vector3Range.Max = (Vector3)ef.OnEditorGui(gui, typeof(Vector3), Vector3Range.Max, curPath + "/ToValue", flags);
				break;
			case ParticleDataType.Vector4:
				Vector4Range.Max = (Vector4)ef.OnEditorGui(gui, typeof(Vector4), Vector4Range.Max, curPath + "/ToValue", flags);
				break;
			case ParticleDataType.Color:
				ColorRange.Max = (Color)ef.OnEditorGui(gui, typeof(Color), ColorRange.Max, curPath + "/ToValue", flags);
				break;
			case ParticleDataType.Int:
				IntRange.Max = (int)ef.OnEditorGui(gui, typeof(int), IntRange.Max, curPath + "/ToValue", flags);
				break;
			case ParticleDataType.IntVector2:
				IntVector2Range.Max = (IntVector2)ef.OnEditorGui(gui, typeof(IntVector2), IntVector2Range.Max, curPath + "/ToValue", flags);
				break;
			case ParticleDataType.IntVector3:
				IntVector3Range.Max = (IntVector3)ef.OnEditorGui(gui, typeof(IntVector3), IntVector3Range.Max, curPath + "/ToValue", flags);
				break;
			case ParticleDataType.IntVector4:
				IntVector4Range.Max = (IntVector4)ef.OnEditorGui(gui, typeof(IntVector4), IntVector4Range.Max, curPath + "/ToValue", flags);
				break;
			default:
				throw new ArgumentOutOfRangeException();
			}
		}
		return this;
	}

	/// <summary>
	/// Returns whether the specified FlexRanges are equal.
	/// </summary>
	public static bool operator ==(FlexRange left, FlexRange right)
	{
		return left.Equals(right);
	}

	/// <summary>
	/// Returns whether the specified FlexRanges are not equal.
	/// </summary>
	public static bool operator !=(FlexRange left, FlexRange right)
	{
		return !left.Equals(right);
	}
}
