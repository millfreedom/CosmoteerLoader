using System;
using System.Globalization;
using System.IO;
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
/// Stores a direction in radians within [-PI,PI).
/// </summary>
[ReflectivePortableHashing(Explicit = true)]
public readonly struct Direction : IBinarySerializable, IBaseSerializable<BinarySerializer, BinaryWriter>, IObjectBitsSerializable, IBaseSerializable<ObjectBitsSerializer, OBNode>, IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IEquatable<Direction>, IComparable, IComparable<Direction>, IEditable, IFormattable
{
	/// <summary>
	/// The open lower-bound of the possible Direction values.
	/// </summary>
	public static readonly float LowerBound = -(float)Math.PI;

	/// <summary>
	/// The closed upper-bound of the possible Direction values.
	/// </summary>
	public static readonly float UpperBound = (float)Math.PI;

	public static readonly Direction Zero = new Direction(0f);

	public static readonly Direction UpLeft = new Direction((float)Math.PI * -3f / 4f);

	public static readonly Direction Up = new Direction(-(float)Math.PI / 2f);

	public static readonly Direction UpRight = new Direction(-(float)Math.PI / 4f);

	public static readonly Direction Right = new Direction(0f);

	public static readonly Direction DownRight = new Direction((float)Math.PI / 4f);

	public static readonly Direction Down = new Direction((float)Math.PI / 2f);

	public static readonly Direction DownLeft = new Direction((float)Math.PI * 3f / 4f);

	public static readonly Direction Left = new Direction(-(float)Math.PI);

	[PortableHash]
	private readonly float _radians;

	/// <summary>
	/// Gets the quadrant in which this Direction is pointing.
	/// </summary>
	public Quadrant Quadrant
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			if (_radians < 0f)
			{
				if (_radians < -(float)Math.PI / 2f)
				{
					return Quadrant.TopLeft;
				}
				return Quadrant.TopRight;
			}
			if (_radians > (float)Math.PI / 2f)
			{
				return Quadrant.BottomLeft;
			}
			return Quadrant.BottomRight;
		}
	}

	/// <summary>
	/// Creates a new Direction equivalent to the specified radian value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Direction(float radians)
	{
		_radians = Mathx.WrapAngle(radians);
		if (_radians < LowerBound)
		{
			_radians += (float)Math.PI * 2f;
		}
		else if (_radians >= UpperBound)
		{
			_radians -= (float)Math.PI * 2f;
		}
	}

	/// <summary>
	/// Deserializes a new Direction from an ObjectText node.
	/// </summary>
	[ObjectTextConstructor]
	private Direction(IOTNode node)
	{
		if (node is OTFieldNode f)
		{
			if (float.TryParse(f.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
			{
				this = new Direction(value);
			}
			else
			{
				this = new Direction(ExpressionEvaluator.Evaluate<float>(f));
			}
			return;
		}
		throw new DeserializeException("Cannot read Direction from non-Field node at path " + node.PathAndPosWithFile + ".");
	}

	/// <summary>
	/// Deserializes a new Direction from a BinaryReader.
	/// </summary>
	[BinaryConstructor]
	[ObjectBitsConstructor]
	private Direction(BinaryReader reader)
		: this(reader.ReadSingle())
	{
	}

	/// <summary>
	/// Returns whether this Direction is equal to the specified object.
	/// </summary>
	public override bool Equals(object? obj)
	{
		if (obj is Direction d)
		{
			return Equals(d);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Direction is equal to the specified Direction.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public bool Equals(Direction d)
	{
		return _radians.Equals(d._radians);
	}

	/// <summary>
	/// Compares this Direction to the specified object.
	/// </summary>
	int IComparable.CompareTo(object? obj)
	{
		return CompareTo((Direction)obj);
	}

	/// <summary>
	/// Compares this Direction to the specified Direction.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public int CompareTo(Direction d)
	{
		return _radians.CompareTo(d._radians);
	}

	/// <summary>
	/// Returns the hash code for this Direction.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override int GetHashCode()
	{
		return _radians.GetHashCode();
	}

	/// <summary>
	/// Finds the smallest Angle between this Direction and the specified Direction.
	/// </summary>
	public Angle AngleTo(Direction d)
	{
		float subtract;
		float add;
		if (_radians > d._radians)
		{
			float diff = _radians - d._radians;
			subtract = diff;
			add = (float)Math.PI * 2f - diff;
		}
		else
		{
			float diff2 = d._radians - _radians;
			subtract = (float)Math.PI * 2f - diff2;
			add = diff2;
		}
		return (subtract < add) ? (0f - subtract) : add;
	}

	/// <summary>
	/// Finds the positive angle by which this direction would need to be rotated to equal the specified direction.
	/// </summary>
	public Angle PositiveAngleTo(Direction d)
	{
		if (_radians <= d._radians)
		{
			return d._radians - _radians;
		}
		return d._radians - _radians + (float)Math.PI * 2f;
	}

	/// <summary>
	/// Finds the shortest angular distance between this Direction and the specified Direction.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Angle AngularDistanceTo(Direction d)
	{
		return Mathx.Abs(AngleTo(d));
	}

	/// <summary>
	/// Returns the angular sign of the smallest Angle that may be added to this Direction to get the specified Direction.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public int AngularSignTo(Direction d)
	{
		return Mathx.Sign(AngleTo(d));
	}

	/// <summary>
	/// Rotates this Direction towards the specified Direction by the specified radian angle and returns the resulting Direction.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Direction RotateToward(Direction d, float radians)
	{
		radians = Mathx.Min(radians, AngularDistanceTo(d));
		return this + (float)AngularSignTo(d) * radians;
	}

	/// <summary>
	/// Rotates this Direction towards the specified Direction by the specified radian angle and returns the resulting Direction.
	/// </summary>
	/// <param name="allowedArc">The arc through which this Direction is allowed to rotate.</param>
	public Direction RotateToward(Direction d, float radians, Arc allowedArc)
	{
		if ((float)allowedArc.Width < (float)Angle.ThreeSixty)
		{
			d = allowedArc.ClampDirection(d);
			if ((float)AngularDistanceTo(d) > radians)
			{
				float a1 = allowedArc.NearEdge.PositiveAngleTo(this);
				float a2 = allowedArc.NearEdge.PositiveAngleTo(d);
				float a3 = Mathx.MoveToward(a1, a2, radians);
				return allowedArc.NearEdge + a3;
			}
			return d;
		}
		return RotateToward(d, radians);
	}

	/// <summary>
	/// Rotates this Direction by the specified radians, but not passed the specified Direction, and not away from the specified Direction.
	/// </summary>
	public Direction ReconcileToward(Direction d, float radians)
	{
		Angle signToD = AngularSignTo(d);
		float signRadians = Mathx.Sign(radians);
		if (signToD == signRadians)
		{
			radians = Mathx.Min(Mathx.Abs(radians), AngularDistanceTo(d));
			return this + (float)signToD * radians;
		}
		return this;
	}

	/// <summary>
	/// Returns the Direction exactly opposite this Direction.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Direction Opposite()
	{
		return new Direction(_radians + (float)Math.PI);
	}

	/// <summary>
	/// Returns this Direction clamped to within the specified Arc.
	/// </summary>
	public Direction Clamp(Arc arc)
	{
		if (arc.Contains(this))
		{
			return this;
		}
		if ((float)arc.NearEdge.AngularDistanceTo(this) <= (float)arc.FarEdge.AngularDistanceTo(this))
		{
			return arc.NearEdge;
		}
		return arc.FarEdge;
	}

	/// <summary>
	/// Returns the equivalent of this Direction in radians.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public float ToRadians()
	{
		return _radians;
	}

	/// <summary>
	/// Returns the equivalent of this Direction in degrees.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public float ToDegrees()
	{
		return _radians / ((float)Math.PI * 2f) * 360f;
	}

	/// <summary>
	/// Returns the string representation of this Direction.
	/// </summary>
	public override string ToString()
	{
		return ToDegrees() + "\ufffd";
	}

	/// <summary>
	/// Returns the string representation of this Direction using the specified formatting.
	/// </summary>
	public string ToString(string format)
	{
		return ToDegrees().ToString(format) + "\ufffd";
	}

	/// <summary>
	/// Returns the string representation of this Direction.
	/// </summary>
	public string ToString(IFormatProvider provider)
	{
		return ToDegrees().ToString(provider) + "\ufffd";
	}

	/// <summary>
	/// Returns the string representation of this Direction using the specified formatting.
	/// </summary>
	public string ToString(string? format, IFormatProvider? provider)
	{
		return ToDegrees().ToString(format, provider) + "\ufffd";
	}

	/// <summary>
	/// Returns a 16-bit unsigned integer that is approximately equivalent to this Direction.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public ushort ToUInt16()
	{
		float t = Mathx.InverseLerp(LowerBound, UpperBound, _radians);
		return (ushort)(t * 65535f);
	}

	/// <summary>
	/// Returns an 8-bit unsigned integer that is approximately equivalent to this Direction.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public byte ToByte()
	{
		float t = Mathx.InverseLerp(LowerBound, UpperBound, _radians);
		return (byte)(t * 255f);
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
	/// Writes this direction to a ObjectText node.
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
	/// Creates a Direction from the specified number of degrees.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Direction FromDegrees(float f)
	{
		return new Direction(f / 360f * ((float)Math.PI * 2f));
	}

	/// <summary>
	/// Creates a Direction from the specified 16-bit unsigned integer.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Direction FromUInt16(ushort val)
	{
		float t = (float)(int)val / 65535f;
		return new Direction(Mathx.Lerp(LowerBound, UpperBound, t));
	}

	/// <summary>
	/// Creates a new Direction from the specified 8-bit unsigned integer.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Direction FromByte(byte val)
	{
		float t = (float)(int)val / 255f;
		return new Direction(Mathx.Lerp(LowerBound, UpperBound, t));
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	public static Direction Lerp(Direction from, Direction to, float t)
	{
		float fromVal = from._radians;
		float toVal = to._radians;
		if (toVal > fromVal)
		{
			float diff = toVal - fromVal;
			if ((double)diff <= Math.PI)
			{
				return (Direction)Mathx.Lerp(fromVal, toVal, t);
			}
			float wrappedDiff = (float)Math.PI * 2f - diff;
			return (Direction)Mathx.Lerp(fromVal, fromVal - wrappedDiff, t);
		}
		float diff2 = fromVal - toVal;
		if ((double)diff2 <= Math.PI)
		{
			return (Direction)Mathx.Lerp(fromVal, toVal, t);
		}
		float wrappedDiff2 = (float)Math.PI * 2f - diff2;
		return (Direction)Mathx.Lerp(fromVal, fromVal + wrappedDiff2, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	public static Direction EaseIn(Direction from, Direction to, float t)
	{
		float fromVal = from._radians;
		float toVal = to._radians;
		if (toVal > fromVal)
		{
			float diff = toVal - fromVal;
			if ((double)diff <= Math.PI)
			{
				return (Direction)Mathx.EaseIn(fromVal, toVal, t);
			}
			float wrappedDiff = (float)Math.PI * 2f - diff;
			return (Direction)Mathx.EaseIn(fromVal, fromVal - wrappedDiff, t);
		}
		float diff2 = fromVal - toVal;
		if ((double)diff2 <= Math.PI)
		{
			return (Direction)Mathx.EaseIn(fromVal, toVal, t);
		}
		float wrappedDiff2 = (float)Math.PI * 2f - diff2;
		return (Direction)Mathx.EaseIn(fromVal, fromVal + wrappedDiff2, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	public static Direction EaseOut(Direction from, Direction to, float t)
	{
		float fromVal = from._radians;
		float toVal = to._radians;
		if (toVal > fromVal)
		{
			float diff = toVal - fromVal;
			if ((double)diff <= Math.PI)
			{
				return (Direction)Mathx.EaseOut(fromVal, toVal, t);
			}
			float wrappedDiff = (float)Math.PI * 2f - diff;
			return (Direction)Mathx.EaseOut(fromVal, fromVal - wrappedDiff, t);
		}
		float diff2 = fromVal - toVal;
		if ((double)diff2 <= Math.PI)
		{
			return (Direction)Mathx.EaseOut(fromVal, toVal, t);
		}
		float wrappedDiff2 = (float)Math.PI * 2f - diff2;
		return (Direction)Mathx.EaseOut(fromVal, fromVal + wrappedDiff2, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	public static Direction EaseInOut(Direction from, Direction to, float t)
	{
		float fromVal = from._radians;
		float toVal = to._radians;
		if (toVal > fromVal)
		{
			float diff = toVal - fromVal;
			if ((double)diff <= Math.PI)
			{
				return (Direction)Mathx.EaseInOut(fromVal, toVal, t);
			}
			float wrappedDiff = (float)Math.PI * 2f - diff;
			return (Direction)Mathx.EaseInOut(fromVal, fromVal - wrappedDiff, t);
		}
		float diff2 = fromVal - toVal;
		if ((double)diff2 <= Math.PI)
		{
			return (Direction)Mathx.EaseInOut(fromVal, toVal, t);
		}
		float wrappedDiff2 = (float)Math.PI * 2f - diff2;
		return (Direction)Mathx.EaseInOut(fromVal, fromVal + wrappedDiff2, t);
	}

	/// <summary>
	/// Returns the near edge of 'arc' linearly interpolated towards its far edge by 't', sweeping through the arc
	/// (even if the arc is wider than 180 degrees).
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns the near edge. If 't' is 1, returns the far edge.
	/// If 't' is .5, returns the center of the arc.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Direction Lerp(Arc arc, float t)
	{
		return arc.NearEdge + Mathx.Lerp(0f, arc.Width, t);
	}

	/// <summary>
	/// Returns the near edge of 'arc' interpolated towards its far edge by 't', sweeping through the arc
	/// (even if the arc is wider than 180 degrees).
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns the near edge. If 't' is 1, returns the far edge.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Direction EaseIn(Arc arc, float t)
	{
		return arc.NearEdge + Mathx.EaseIn(0f, arc.Width, t);
	}

	/// <summary>
	/// Returns the near edge of 'arc' interpolated towards its far edge by 't', sweeping through the arc
	/// (even if the arc is wider than 180 degrees).
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns the near edge. If 't' is 1, returns the far edge.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Direction EaseOut(Arc arc, float t)
	{
		return arc.NearEdge + Mathx.EaseOut(0f, arc.Width, t);
	}

	/// <summary>
	/// Returns the near edge of 'arc' interpolated towards its far edge by 't', sweeping through the arc
	/// (even if the arc is wider than 180 degrees).
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns the near edge. If 't' is 1, returns the far edge.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Direction EaseInOut(Arc arc, float t)
	{
		return arc.NearEdge + Mathx.EaseInOut(0f, arc.Width, t);
	}

	/// <summary>
	/// Returns a 't' value that indicates where 'value' exists along the shortest rotation from 'from' to 'to'.
	/// If 'value' is 'from', returns 0. If 'value' is 'to', returns 1.
	/// If 'value' is halfway between 'from' and 'to', returns .5.
	/// If 'value' is not between 'from' and 'to', returns 0 or 1 depending on which of them is closer to 'value'.
	/// </summary>
	public static float InverseLerp(Direction from, Direction to, Direction value)
	{
		float sweep = to._radians - from._radians;
		if ((double)sweep > Math.PI)
		{
			sweep -= (float)Math.PI * 2f;
		}
		else if ((double)sweep < -Math.PI)
		{
			sweep += (float)Math.PI * 2f;
		}
		if (sweep >= 0f)
		{
			return InverseLerp(new Arc(from, sweep), value);
		}
		return 1f - InverseLerp(new Arc(to, 0f - sweep), value);
	}

	/// <summary>
	/// Returns a 't' value that indicates where 'value' exists within 'arc' (even if the arc is wider than 180 degrees).
	/// If 'value' is the near edge, returns 0. If 'value' is the far edge, returns 1.
	/// If 'value' is the center of the arc, returns .5.
	/// If 'value' is not within the arc, returns 0 or 1 depending on which edge is closer to 'value'.
	/// </summary>
	public static float InverseLerp(Arc arc, Direction value)
	{
		float width = arc.Width;
		if (width <= 0f)
		{
			return 0f;
		}
		float angle = arc.NearEdge.PositiveAngleTo(value);
		if (angle <= width)
		{
			return angle / width;
		}
		return (angle - width < (float)Math.PI * 2f - angle) ? 1 : 0;
	}

	/// <summary>
	/// Returns whether the specified Directions are equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(Direction d1, Direction d2)
	{
		return d1._radians == d2._radians;
	}

	/// <summary>
	/// Returns whether the specified Directions are not equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(Direction d1, Direction d2)
	{
		return d1._radians != d2._radians;
	}

	/// <summary>
	/// Adds the specified radian angle to the specified Direction and returns the result as a Direction.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Direction operator +(Direction d, float radians)
	{
		return new Direction(d._radians + radians);
	}

	/// <summary>
	/// Adds the specified radian angle to the specified Direction and returns the result as a Direction.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Direction operator +(float radians, Direction d)
	{
		return new Direction(radians + d._radians);
	}

	/// <summary>
	/// Subtracts the specified radian angle from the specified Direction and returns the result as a Direction.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Direction operator -(Direction d, float radians)
	{
		return new Direction(d._radians - radians);
	}

	/// <summary>
	/// Subtracts the specified Direction from the specified radian angle and returns the result as a Direction.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Direction operator -(float radians, Direction d)
	{
		return new Direction(radians - d._radians);
	}

	/// <summary>
	/// Implicitly converts a Direction to a float.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator float(Direction a)
	{
		return a._radians;
	}

	/// <summary>
	/// Explicitly converts a float to a Direction.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator Direction(float f)
	{
		return new Direction(f);
	}

	/// <summary>
	/// Implicitly converts a Direction to an Angle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Angle(Direction d)
	{
		return new Angle(d._radians);
	}

	/// <summary>
	/// Explicitly converts an Angle to a Direction.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator Direction(Angle a)
	{
		return new Direction(a);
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
		QuickVar<bool> useSlider = gui.GetVariable(curPath + ".useSlider", defaultValue: true);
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
				return (Direction)gui.HorizontalScrollBar(_radians, contextMenu, QuickWidgetModifiers.MinValue(-(float)Math.PI), QuickWidgetModifiers.MaxValue((float)Math.PI), QuickWidgetModifiers.IncrementAmount((float)Math.PI / 50f), QuickWidgetModifiers.PageSize((float)Math.PI / 5f), QuickWidgetModifiers.ShowValueText, QuickWidgetModifiers.ValueTextFormat("0.00"));
			}
			return FromDegrees(gui.HorizontalScrollBar(ToDegrees(), contextMenu, QuickWidgetModifiers.MinValue(-180f), QuickWidgetModifiers.MaxValue(180f), QuickWidgetModifiers.IncrementAmount(1f), QuickWidgetModifiers.PageSize(10f), QuickWidgetModifiers.ShowValueText, QuickWidgetModifiers.ValueTextFormat("0.0")));
		}
		if ((bool)isRadians)
		{
			return (Direction)gui.SingleEditField(_radians, contextMenu, EditorHelpers.ContextMenuTooltip, EditorHelpers.ReadOnly(flags));
		}
		return FromDegrees(gui.SingleEditField(ToDegrees(), contextMenu, EditorHelpers.ContextMenuTooltip, EditorHelpers.ReadOnly(flags)));
	}
}
