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
/// Stores one of any kind of supported particle value type.
/// </summary>
[StructLayout(LayoutKind.Explicit)]
public struct FlexValue : IEquatable<FlexValue>, IGenericSerializable, IEditable
{
	/// <summary>
	/// The type of value being stored.
	/// </summary>
	[FieldOffset(0)]
	public ParticleDataType Type;

	[FieldOffset(4)]
	public float FloatValue;

	[FieldOffset(4)]
	public Angle AngleValue;

	[FieldOffset(4)]
	public Vector2 Vector2Value;

	[FieldOffset(4)]
	public Vector3 Vector3Value;

	[FieldOffset(4)]
	public Vector4 Vector4Value;

	[FieldOffset(4)]
	public Color ColorValue;

	[FieldOffset(4)]
	public int IntValue;

	[FieldOffset(4)]
	public IntVector2 IntVector2Value;

	[FieldOffset(4)]
	public IntVector3 IntVector3Value;

	[FieldOffset(4)]
	public IntVector4 IntVector4Value;

	/// <summary>
	/// Initializes a new FlexValue that stores a single float.
	/// </summary>
	public FlexValue(float floatValue)
	{
		Type = ParticleDataType.Float;
		FloatValue = floatValue;
		Unsafe.SkipInit<Angle>(out AngleValue);
		Unsafe.SkipInit<Vector2>(out Vector2Value);
		Unsafe.SkipInit<Vector3>(out Vector3Value);
		Unsafe.SkipInit<Vector4>(out Vector4Value);
		Unsafe.SkipInit<Color>(out ColorValue);
		Unsafe.SkipInit<int>(out IntValue);
		Unsafe.SkipInit<IntVector2>(out IntVector2Value);
		Unsafe.SkipInit<IntVector3>(out IntVector3Value);
		Unsafe.SkipInit<IntVector4>(out IntVector4Value);
	}

	/// <summary>
	/// Initializes a new FlexValue that stores a single Angle.
	/// </summary>
	public FlexValue(Angle angleValue)
	{
		Type = ParticleDataType.Angle;
		AngleValue = angleValue;
		Unsafe.SkipInit<float>(out FloatValue);
		Unsafe.SkipInit<Vector2>(out Vector2Value);
		Unsafe.SkipInit<Vector3>(out Vector3Value);
		Unsafe.SkipInit<Vector4>(out Vector4Value);
		Unsafe.SkipInit<Color>(out ColorValue);
		Unsafe.SkipInit<int>(out IntValue);
		Unsafe.SkipInit<IntVector2>(out IntVector2Value);
		Unsafe.SkipInit<IntVector3>(out IntVector3Value);
		Unsafe.SkipInit<IntVector4>(out IntVector4Value);
	}

	/// <summary>
	/// Initializes a new FlexValue that stores a Vector2.
	/// </summary>
	public FlexValue(Vector2 vector2Value)
	{
		Type = ParticleDataType.Vector2;
		Vector2Value = vector2Value;
		Unsafe.SkipInit<float>(out FloatValue);
		Unsafe.SkipInit<Angle>(out AngleValue);
		Unsafe.SkipInit<Vector3>(out Vector3Value);
		Unsafe.SkipInit<Vector4>(out Vector4Value);
		Unsafe.SkipInit<Color>(out ColorValue);
		Unsafe.SkipInit<int>(out IntValue);
		Unsafe.SkipInit<IntVector2>(out IntVector2Value);
		Unsafe.SkipInit<IntVector3>(out IntVector3Value);
		Unsafe.SkipInit<IntVector4>(out IntVector4Value);
	}

	/// <summary>
	/// Initializes a new FlexValue that stores a Vector3.
	/// </summary>
	public FlexValue(Vector3 vector3Value)
	{
		Type = ParticleDataType.Vector3;
		Vector3Value = vector3Value;
		Unsafe.SkipInit<float>(out FloatValue);
		Unsafe.SkipInit<Angle>(out AngleValue);
		Unsafe.SkipInit<Vector2>(out Vector2Value);
		Unsafe.SkipInit<Vector4>(out Vector4Value);
		Unsafe.SkipInit<Color>(out ColorValue);
		Unsafe.SkipInit<int>(out IntValue);
		Unsafe.SkipInit<IntVector2>(out IntVector2Value);
		Unsafe.SkipInit<IntVector3>(out IntVector3Value);
		Unsafe.SkipInit<IntVector4>(out IntVector4Value);
	}

	/// <summary>
	/// Initializes a new FlexValue that stores a Vector4.
	/// </summary>
	public FlexValue(Vector4 vector4Value)
	{
		Type = ParticleDataType.Vector4;
		Vector4Value = vector4Value;
		Unsafe.SkipInit<float>(out FloatValue);
		Unsafe.SkipInit<Angle>(out AngleValue);
		Unsafe.SkipInit<Vector2>(out Vector2Value);
		Unsafe.SkipInit<Vector3>(out Vector3Value);
		Unsafe.SkipInit<Color>(out ColorValue);
		Unsafe.SkipInit<int>(out IntValue);
		Unsafe.SkipInit<IntVector2>(out IntVector2Value);
		Unsafe.SkipInit<IntVector3>(out IntVector3Value);
		Unsafe.SkipInit<IntVector4>(out IntVector4Value);
	}

	/// <summary>
	/// Initialies a new FlexValue that stores a Color.
	/// </summary>
	public FlexValue(Color colorValue)
	{
		Type = ParticleDataType.Color;
		ColorValue = colorValue;
		Unsafe.SkipInit<float>(out FloatValue);
		Unsafe.SkipInit<Angle>(out AngleValue);
		Unsafe.SkipInit<Vector2>(out Vector2Value);
		Unsafe.SkipInit<Vector3>(out Vector3Value);
		Unsafe.SkipInit<Vector4>(out Vector4Value);
		Unsafe.SkipInit<int>(out IntValue);
		Unsafe.SkipInit<IntVector2>(out IntVector2Value);
		Unsafe.SkipInit<IntVector3>(out IntVector3Value);
		Unsafe.SkipInit<IntVector4>(out IntVector4Value);
	}

	/// <summary>
	/// Initializes a new FlexValue that stores a single int.
	/// </summary>
	public FlexValue(int intValue)
	{
		Type = ParticleDataType.Int;
		IntValue = intValue;
		Unsafe.SkipInit<float>(out FloatValue);
		Unsafe.SkipInit<Angle>(out AngleValue);
		Unsafe.SkipInit<Vector2>(out Vector2Value);
		Unsafe.SkipInit<Vector3>(out Vector3Value);
		Unsafe.SkipInit<Vector4>(out Vector4Value);
		Unsafe.SkipInit<Color>(out ColorValue);
		Unsafe.SkipInit<IntVector2>(out IntVector2Value);
		Unsafe.SkipInit<IntVector3>(out IntVector3Value);
		Unsafe.SkipInit<IntVector4>(out IntVector4Value);
	}

	/// <summary>
	/// Initializes a new FlexValue that stores an IntVector2.
	/// </summary>
	public FlexValue(IntVector2 intVector2Value)
	{
		Type = ParticleDataType.IntVector2;
		IntVector2Value = intVector2Value;
		Unsafe.SkipInit<float>(out FloatValue);
		Unsafe.SkipInit<Angle>(out AngleValue);
		Unsafe.SkipInit<Vector2>(out Vector2Value);
		Unsafe.SkipInit<Vector3>(out Vector3Value);
		Unsafe.SkipInit<Vector4>(out Vector4Value);
		Unsafe.SkipInit<Color>(out ColorValue);
		Unsafe.SkipInit<int>(out IntValue);
		Unsafe.SkipInit<IntVector3>(out IntVector3Value);
		Unsafe.SkipInit<IntVector4>(out IntVector4Value);
	}

	/// <summary>
	/// Initializes a new FlexValue that stores an IntVector3.
	/// </summary>
	public FlexValue(IntVector3 intVector3Value)
	{
		Type = ParticleDataType.IntVector3;
		IntVector3Value = intVector3Value;
		Unsafe.SkipInit<float>(out FloatValue);
		Unsafe.SkipInit<Angle>(out AngleValue);
		Unsafe.SkipInit<Vector2>(out Vector2Value);
		Unsafe.SkipInit<Vector3>(out Vector3Value);
		Unsafe.SkipInit<Vector4>(out Vector4Value);
		Unsafe.SkipInit<Color>(out ColorValue);
		Unsafe.SkipInit<int>(out IntValue);
		Unsafe.SkipInit<IntVector2>(out IntVector2Value);
		Unsafe.SkipInit<IntVector4>(out IntVector4Value);
	}

	/// <summary>
	/// Initializes a new FlexValue that stores an IntVector4.
	/// </summary>
	public FlexValue(IntVector4 intVector4Value)
	{
		Type = ParticleDataType.IntVector4;
		IntVector4Value = intVector4Value;
		Unsafe.SkipInit<float>(out FloatValue);
		Unsafe.SkipInit<Angle>(out AngleValue);
		Unsafe.SkipInit<Vector2>(out Vector2Value);
		Unsafe.SkipInit<Vector3>(out Vector3Value);
		Unsafe.SkipInit<Vector4>(out Vector4Value);
		Unsafe.SkipInit<Color>(out ColorValue);
		Unsafe.SkipInit<int>(out IntValue);
		Unsafe.SkipInit<IntVector2>(out IntVector2Value);
		Unsafe.SkipInit<IntVector3>(out IntVector3Value);
	}

	/// <summary>
	/// Deserializes a FlexValue from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	private FlexValue(GenericSerialReader reader, MemberInfo member)
	{
		Type = reader.ReadFromPath<ParticleDataType>("ValueType", ReadFlags.None, null, member);
		Unsafe.SkipInit<float>(out FloatValue);
		Unsafe.SkipInit<Angle>(out AngleValue);
		Unsafe.SkipInit<Vector2>(out Vector2Value);
		Unsafe.SkipInit<Vector3>(out Vector3Value);
		Unsafe.SkipInit<Vector4>(out Vector4Value);
		Unsafe.SkipInit<Color>(out ColorValue);
		Unsafe.SkipInit<int>(out IntValue);
		Unsafe.SkipInit<IntVector2>(out IntVector2Value);
		Unsafe.SkipInit<IntVector3>(out IntVector3Value);
		Unsafe.SkipInit<IntVector4>(out IntVector4Value);
		switch (Type)
		{
		case ParticleDataType.Float:
			FloatValue = reader.ReadFromPath<float>("Value", ReadFlags.None, null, member);
			break;
		case ParticleDataType.Angle:
			AngleValue = reader.ReadFromPath<Angle>("Value", ReadFlags.None, null, member);
			break;
		case ParticleDataType.Vector2:
			Vector2Value = reader.ReadFromPath<Vector2>("Value", ReadFlags.None, null, member);
			break;
		case ParticleDataType.Vector3:
			Vector3Value = reader.ReadFromPath<Vector3>("Value", ReadFlags.None, null, member);
			break;
		case ParticleDataType.Vector4:
			Vector4Value = reader.ReadFromPath<Vector4>("Value", ReadFlags.None, null, member);
			break;
		case ParticleDataType.Color:
			ColorValue = reader.ReadFromPath<Color>("Value", ReadFlags.None, null, member);
			break;
		case ParticleDataType.Int:
			IntValue = reader.ReadFromPath<int>("Value", ReadFlags.None, null, member);
			break;
		case ParticleDataType.IntVector2:
			IntVector2Value = reader.ReadFromPath<IntVector2>("Value", ReadFlags.None, null, member);
			break;
		case ParticleDataType.IntVector3:
			IntVector3Value = reader.ReadFromPath<IntVector3>("Value", ReadFlags.None, null, member);
			break;
		case ParticleDataType.IntVector4:
			IntVector4Value = reader.ReadFromPath<IntVector4>("Value", ReadFlags.None, null, member);
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Returns whether this FlexValue is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is FlexValue fv)
		{
			return Equals(fv);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this FlexValue is equal to another FlexValue.
	/// </summary>
	public readonly bool Equals(FlexValue other)
	{
		if (Type != other.Type)
		{
			return false;
		}
		return Type switch
		{
			ParticleDataType.Float => FloatValue.Equals(other.FloatValue), 
			ParticleDataType.Angle => AngleValue.Equals(other.AngleValue), 
			ParticleDataType.Vector2 => Vector2Value.Equals(in other.Vector2Value), 
			ParticleDataType.Vector3 => Vector3Value.Equals(in other.Vector3Value), 
			ParticleDataType.Vector4 => Vector4Value.Equals(in other.Vector4Value), 
			ParticleDataType.Color => ColorValue.Equals(in other.ColorValue), 
			ParticleDataType.Int => IntValue.Equals(other.IntValue), 
			ParticleDataType.IntVector2 => IntVector2Value.Equals(in other.IntVector2Value), 
			ParticleDataType.IntVector3 => IntVector3Value.Equals(in other.IntVector3Value), 
			ParticleDataType.IntVector4 => IntVector4Value.Equals(in other.IntVector4Value), 
			_ => throw new ArgumentOutOfRangeException(), 
		};
	}

	/// <summary>
	/// Returns the hash code for this FlexValue.
	/// </summary>
	public override readonly int GetHashCode()
	{
		int ret = Type.GetHashCode() * 397;
		return Type switch
		{
			ParticleDataType.Float => ret ^ FloatValue.GetHashCode(), 
			ParticleDataType.Angle => ret ^ AngleValue.GetHashCode(), 
			ParticleDataType.Vector2 => ret ^ Vector2Value.GetHashCode(), 
			ParticleDataType.Vector3 => ret ^ Vector3Value.GetHashCode(), 
			ParticleDataType.Vector4 => ret ^ Vector4Value.GetHashCode(), 
			ParticleDataType.Color => ret ^ ColorValue.GetHashCode(), 
			ParticleDataType.Int => ret ^ IntValue.GetHashCode(), 
			ParticleDataType.IntVector2 => ret ^ IntVector2Value.GetHashCode(), 
			ParticleDataType.IntVector3 => ret ^ IntVector3Value.GetHashCode(), 
			ParticleDataType.IntVector4 => ret ^ IntVector4Value.GetHashCode(), 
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
			writer.WriteToPath("Value", FloatValue, WriteFlags.None, null, member);
			break;
		case ParticleDataType.Angle:
			writer.WriteToPath("Value", AngleValue, WriteFlags.None, null, member);
			break;
		case ParticleDataType.Vector2:
			writer.WriteToPath("Value", Vector2Value, WriteFlags.None, null, member);
			break;
		case ParticleDataType.Vector3:
			writer.WriteToPath("Value", Vector3Value, WriteFlags.None, null, member);
			break;
		case ParticleDataType.Vector4:
			writer.WriteToPath("Value", Vector4Value, WriteFlags.None, null, member);
			break;
		case ParticleDataType.Color:
			writer.WriteToPath("Value", ColorValue, WriteFlags.None, null, member);
			break;
		case ParticleDataType.Int:
			writer.WriteToPath("Value", IntValue, WriteFlags.None, null, member);
			break;
		case ParticleDataType.IntVector2:
			writer.WriteToPath("Value", IntVector2Value, WriteFlags.None, null, member);
			break;
		case ParticleDataType.IntVector3:
			writer.WriteToPath("Value", IntVector3Value, WriteFlags.None, null, member);
			break;
		case ParticleDataType.IntVector4:
			writer.WriteToPath("Value", IntVector4Value, WriteFlags.None, null, member);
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
		using (gui.InlineLabelLayout("Value"))
		{
			switch (Type)
			{
			case ParticleDataType.Float:
				FloatValue = (float)ef.OnEditorGui(gui, typeof(float), FloatValue, curPath + "/Value", flags);
				break;
			case ParticleDataType.Angle:
				AngleValue = (Angle)ef.OnEditorGui(gui, typeof(Angle), AngleValue, curPath + "/Value", flags);
				break;
			case ParticleDataType.Vector2:
				Vector2Value = (Vector2)ef.OnEditorGui(gui, typeof(Vector2), Vector2Value, curPath + "/Value", flags);
				break;
			case ParticleDataType.Vector3:
				Vector3Value = (Vector3)ef.OnEditorGui(gui, typeof(Vector3), Vector3Value, curPath + "/Value", flags);
				break;
			case ParticleDataType.Vector4:
				Vector4Value = (Vector4)ef.OnEditorGui(gui, typeof(Vector4), Vector4Value, curPath + "/Value", flags);
				break;
			case ParticleDataType.Color:
				ColorValue = (Color)ef.OnEditorGui(gui, typeof(Color), ColorValue, curPath + "/Value", flags);
				break;
			case ParticleDataType.Int:
				IntValue = (int)ef.OnEditorGui(gui, typeof(int), IntValue, curPath + "/Value", flags);
				break;
			case ParticleDataType.IntVector2:
				IntVector2Value = (IntVector2)ef.OnEditorGui(gui, typeof(IntVector2), IntVector2Value, curPath + "/Value", flags);
				break;
			case ParticleDataType.IntVector3:
				IntVector3Value = (IntVector3)ef.OnEditorGui(gui, typeof(IntVector3), IntVector3Value, curPath + "/Value", flags);
				break;
			case ParticleDataType.IntVector4:
				IntVector4Value = (IntVector4)ef.OnEditorGui(gui, typeof(IntVector4), IntVector4Value, curPath + "/Value", flags);
				break;
			default:
				throw new ArgumentOutOfRangeException();
			}
		}
		return this;
	}

	/// <summary>
	/// Returns whether the specified FlexValues are equal.
	/// </summary>
	public static bool operator ==(FlexValue left, FlexValue right)
	{
		if (left.Type != right.Type)
		{
			return false;
		}
		return left.Type switch
		{
			ParticleDataType.Float => left.FloatValue == right.FloatValue, 
			ParticleDataType.Vector2 => left.Vector2Value == right.Vector2Value, 
			ParticleDataType.Vector3 => left.Vector3Value == right.Vector3Value, 
			ParticleDataType.Vector4 => left.Vector4Value == right.Vector4Value, 
			ParticleDataType.Color => left.ColorValue == right.ColorValue, 
			ParticleDataType.Int => left.IntValue == right.IntValue, 
			ParticleDataType.IntVector2 => left.IntVector2Value == right.IntVector2Value, 
			ParticleDataType.IntVector3 => left.IntVector3Value == right.IntVector3Value, 
			ParticleDataType.IntVector4 => left.IntVector4Value == right.IntVector4Value, 
			_ => throw new ArgumentOutOfRangeException(), 
		};
	}

	/// <summary>
	/// Returns whether the specified FlexValues are not equal.
	/// </summary>
	public static bool operator !=(FlexValue left, FlexValue right)
	{
		return !(left == right);
	}
}
