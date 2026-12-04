using System;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using Halfling.Developer.Editing;
using Halfling.Gui;
using Halfling.Gui.Quick;
using Halfling.ObjectBits;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.Binary;
using Halfling.Serialization.ObjectBits;
using Halfling.Serialization.ObjectText;

namespace Halfling.Geometry;

/// <summary>
/// Stores in radians a total rotational/angular distance.
/// </summary>
[ReflectivePortableHashing(Explicit = true)]
public readonly struct Angle : IBinarySerializable, IBaseSerializable<BinarySerializer, BinaryWriter>, IObjectBitsSerializable, IBaseSerializable<ObjectBitsSerializer, OBNode>, IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IEquatable<Angle>, IComparable, IComparable<Angle>, IEditable, IFormattable, IMinMaxValue<Angle>
{
	public static readonly Angle Zero = new Angle(0f);

	public static readonly Angle Ninety = new Angle((float)Math.PI / 2f);

	public static readonly Angle OneEighty = new Angle((float)Math.PI);

	public static readonly Angle ThreeSixty = new Angle((float)Math.PI * 2f);

	[PortableHash]
	private readonly float _radians;

	public static Angle MaxValue => float.PositiveInfinity;

	public static Angle MinValue => float.NegativeInfinity;

	/// <summary>
	/// Returns whether this Angle is 0.
	/// </summary>
	public bool IsEmpty
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return this == Zero;
		}
	}

	/// <summary>
	/// Creates a new angle equivalent to the specified radian value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Angle(float radians)
	{
		_radians = radians;
	}

	/// <summary>
	/// Deserializes an angle from an ObjectText node.
	/// </summary>
	[ObjectTextConstructor]
	private Angle(IOTNode node)
	{
		if (node is OTFieldNode f)
		{
			if (!float.TryParse(f.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out _radians))
			{
				_radians = ExpressionEvaluator.Evaluate<float>(f);
			}
			return;
		}
		throw new DeserializeException("Cannot read Angle from non-Field node at path " + node.PathAndPosWithFile + ".");
	}

	/// <summary>
	/// Deserializes an angle from a BinaryReader.
	/// </summary>
	[BinaryConstructor]
	[ObjectBitsConstructor]
	private Angle(BinaryReader reader)
	{
		_radians = reader.ReadSingle();
	}

	/// <summary>
	/// Returns whether this Angle is equal to the specified object.
	/// </summary>
	public override bool Equals(object? obj)
	{
		if (obj is Angle a)
		{
			return Equals(a);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Angle is equal to the specified Angle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public bool Equals(Angle a)
	{
		return _radians.Equals(a._radians);
	}

	/// <summary>
	/// Compares this Angle to the specified object.
	/// </summary>
	int IComparable.CompareTo(object? obj)
	{
		return CompareTo((Angle)obj);
	}

	/// <summary>
	/// Compares this Angle to the specified Angle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public int CompareTo(Angle a)
	{
		if (_radians > a._radians)
		{
			return 1;
		}
		if (_radians < a._radians)
		{
			return -1;
		}
		return 0;
	}

	/// <summary>
	/// Returns the hash code of this Angle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override int GetHashCode()
	{
		return _radians.GetHashCode();
	}

	/// <summary>
	/// Returns the equivalent of this Angle in radians.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public float ToRadians()
	{
		return _radians;
	}

	/// <summary>
	/// Returns the equivalent of this Angle in degrees.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public float ToDegrees()
	{
		return _radians / ((float)Math.PI * 2f) * 360f;
	}

	/// <summary>
	/// Returns the string representation of this Angle.
	/// </summary>
	public override string ToString()
	{
		return ToDegrees() + "°";
	}

	/// <summary>
	/// Returns the string representation of this Angle using the specified formatting.
	/// </summary>
	public string ToString(string format)
	{
		return ToDegrees().ToString(format) + "°";
	}

	/// <summary>
	/// Returns the string representation of this Angle.
	/// </summary>
	public string ToString(IFormatProvider provider)
	{
		return ToDegrees().ToString(provider) + "°";
	}

	/// <summary>
	/// Returns the string representation of this Angle using the specified formatting.
	/// </summary>
	public string ToString(string? format, IFormatProvider? provider)
	{
		return ToDegrees().ToString(format, provider) + "°";
	}

	/// <summary>
	/// Writes this object to the specified BinaryWriter.
	/// </summary>
	void IBaseSerializable<BinarySerializer, BinaryWriter>.WriteTo(BinarySerializer s, BinaryWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.Write(_radians);
	}

	/// <summary>
	/// Writes this object to the specified ObjectBits node.
	/// </summary>
	void IBaseSerializable<ObjectBitsSerializer, OBNode>.WriteTo(ObjectBitsSerializer s, OBNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryWriter writer = node.GetDataWriter();
		writer.Write(_radians);
	}

	/// <summary>
	/// Writes this angle to a ObjectText node.
	/// </summary>
	void IBaseSerializable<ObjectTextSerializer, IOTNode>.WriteTo(ObjectTextSerializer s, IOTNode node, ProgressTracker? pt, MemberInfo? member)
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		s.Write(node, ToDegrees().ToString(CultureInfo.InvariantCulture) + "d", WriteFlags.None, null, member);
	}

	/// <summary>
	/// Returns an Angle created from the specified degree value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Angle FromDegrees(float degrees)
	{
		return degrees / 360f * ((float)Math.PI * 2f);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Angle Lerp(Angle from, Angle to, float t)
	{
		return Mathx.Lerp((float)from, (float)to, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Angle EaseIn(Angle from, Angle to, float t)
	{
		return Mathx.EaseIn(from, to, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Angle EaseOut(Angle from, Angle to, float t)
	{
		return Mathx.EaseOut(from, to, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Angle EaseInOut(Angle from, Angle to, float t)
	{
		return Mathx.EaseInOut(from, to, t);
	}

	/// <summary>
	/// Returns whether the specified angles are equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(Angle a1, Angle a2)
	{
		return a1._radians == a2._radians;
	}

	/// <summary>
	/// Returns whether the specified angles are not equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(Angle a1, Angle a2)
	{
		return a1._radians != a2._radians;
	}

	/// <summary>
	/// Implicitly converts an Angle to a double.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator float(Angle a)
	{
		return a._radians;
	}

	/// <summary>
	/// Implicitly converts a double to an Angle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Angle(float radians)
	{
		return new Angle(radians);
	}

	/// <summary>
	/// Returns the EditorFormFactor which indicates how the GUI created by OnEditorGui should be inserted into its parent GUI.
	/// </summary>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	EditorFormFactor IEditable.GetEditorFormFactor(EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
	{
		return EditorFormFactor.Inline;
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
		QuickVar<bool> isRadians = gui.GetVariable<bool>(curPath + ".isRadians");
		QuickVar<bool> useSlider = gui.GetVariable(curPath + ".useSlider", defaultValue: false);
		ContextMenuRef contextMenu;
		bool open;
		using (gui.ContextMenu(out contextMenu, out open))
		{
			if (open)
			{
				bool wasRadians = isRadians;
				if (gui.MenuToggleItem(ToggleButton.Style.Radio, "Degrees", !wasRadians) & wasRadians)
				{
					isRadians.Value = false;
				}
				if (gui.MenuToggleItem(ToggleButton.Style.Radio, "Radians", wasRadians) && !wasRadians)
				{
					isRadians.Value = true;
				}
				gui.MenuSeparator();
				bool wasSlider = useSlider;
				if (gui.MenuToggleItem(ToggleButton.Style.Radio, "Text", !wasSlider) & wasSlider)
				{
					useSlider.Value = false;
				}
				if (gui.MenuToggleItem(ToggleButton.Style.Radio, "Slider", wasSlider) && !wasSlider)
				{
					useSlider.Value = true;
				}
			}
		}
		if ((bool)useSlider)
		{
			if ((bool)isRadians)
			{
				return (Angle)gui.HorizontalScrollBar(_radians, contextMenu, QuickWidgetModifiers.MinValue(0f), QuickWidgetModifiers.MaxValue((float)Math.PI * 2f), QuickWidgetModifiers.IncrementAmount((float)Math.PI / 50f), QuickWidgetModifiers.PageSize((float)Math.PI / 5f), QuickWidgetModifiers.ShowValueText, QuickWidgetModifiers.ValueTextFormat("0.00"));
			}
			return FromDegrees(gui.HorizontalScrollBar(ToDegrees(), contextMenu, QuickWidgetModifiers.MinValue(0f), QuickWidgetModifiers.MaxValue(360f), QuickWidgetModifiers.IncrementAmount(1f), QuickWidgetModifiers.PageSize(10f), QuickWidgetModifiers.ShowValueText, QuickWidgetModifiers.ValueTextFormat("0.0")));
		}
		if ((bool)isRadians)
		{
			return (Angle)gui.SingleEditField(this, contextMenu, EditorHelpers.ContextMenuTooltip, EditorHelpers.ReadOnly(flags));
		}
		return FromDegrees(gui.SingleEditField(ToDegrees(), contextMenu, EditorHelpers.ContextMenuTooltip, EditorHelpers.ReadOnly(flags)));
	}
}
