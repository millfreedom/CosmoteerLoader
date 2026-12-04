using System;
using System.Globalization;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using Halfling.Developer.Editing;
using Halfling.Gui.Quick;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Halfling.Timing;

/// <summary>
/// Stores a time value in fractions of a second.
/// Interchangeable with System.TimeSpan, System.Single, and System.Double.
/// Internal tracks time as a double-precision float of seconds.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
public readonly struct Time : IComparable<Time>, IEquatable<Time>, IEditable, IFormattable, IComparisonOperators<Time, Time, bool>, IEqualityOperators<Time, Time, bool>, IAdditionOperators<Time, Time, Time>, ISubtractionOperators<Time, Time, Time>, IDivisionOperators<Time, Time, float>, IModulusOperators<Time, Time, Time>, IUnaryNegationOperators<Time, Time>, IAdditiveIdentity<Time, Time>, IMultiplicativeIdentity<Time, Time>, IMinMaxValue<Time>
{
	public static readonly Time Epsilon = double.Epsilon;

	public static readonly Time MaxValue = double.MaxValue;

	public static readonly Time MinValue = double.MinValue;

	public static readonly Time Zero = 0f;

	public static readonly Time NaN = double.NaN;

	public static readonly Time NegativeInfinity = double.NegativeInfinity;

	public static readonly Time PositiveInfinity = double.PositiveInfinity;

	[Serialize(Alias = "", InheritMember = true)]
	[PortableHash]
	private readonly double _seconds;

	static Time IAdditiveIdentity<Time, Time>.AdditiveIdentity => Zero;

	static Time IMultiplicativeIdentity<Time, Time>.MultiplicativeIdentity => 1f;

	static Time IMinMaxValue<Time>.MaxValue => MaxValue;

	static Time IMinMaxValue<Time>.MinValue => MinValue;

	/// <summary>
	/// Gets the fractional number of days.
	/// </summary>
	public double Days
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Seconds / 86400.0;
		}
	}

	/// <summary>
	/// Gets the fractional number of hours.
	/// </summary>
	public double Hours
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Seconds / 3600.0;
		}
	}

	/// <summary>
	/// Gets the fractional number of minutes.
	/// </summary>
	public double Minutes
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Seconds / 60.0;
		}
	}

	/// <summary>
	/// Gets the fractional number of seconds.
	/// </summary>
	public double Seconds
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return _seconds;
		}
	}

	/// <summary>
	/// Gets the fractional number of milliseconds.
	/// </summary>
	public double Milliseconds
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Seconds * 1000.0;
		}
	}

	/// <summary>
	/// Creates a new Time initialized to the specified number of seconds.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Time(double seconds)
	{
		_seconds = seconds;
	}

	/// <summary>
	/// Reads a Time from the specified ObjectText node.
	/// </summary>
	[ObjectTextConstructor]
	private Time(ObjectTextSerializer s, IOTNode node)
	{
		if (node is OTFieldNode f && f.Value.Contains(':'))
		{
			string str = s.Read<string>(node);
			string[] parts = str.Split(':');
			if (parts.Length < 1 || parts.Length > 3)
			{
				throw new DeserializeException("The time string must have between 1 and 3 parts separated by a colon.");
			}
			_seconds = _ParseDouble(parts[^1]);
			if (parts.Length >= 2)
			{
				_seconds += _ParseDouble(parts[^2]) * 60.0;
			}
			if (parts.Length >= 3)
			{
				_seconds += _ParseDouble(parts[^3]) * 3600.0;
			}
		}
		else
		{
			_seconds = s.Read<double>(node);
		}
		static double _ParseDouble(string parse)
		{
			return double.Parse(parse, NumberStyles.Float, CultureInfo.InvariantCulture);
		}
	}

	/// <summary>
	/// Returns whether this Time is equal to the specified object.
	/// </summary>
	public override bool Equals(object? obj)
	{
		if (obj is Time t)
		{
			return Equals(t);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Time is equal to the specified Time.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public bool Equals(Time time)
	{
		return _seconds.Equals(time._seconds);
	}

	/// <summary>
	/// Returns the hash code for this Time.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override int GetHashCode()
	{
		return _seconds.GetHashCode();
	}

	/// <summary>
	/// Compares this Time to the specified Time.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public int CompareTo(Time time)
	{
		return _seconds.CompareTo(time._seconds);
	}

	/// <summary>
	/// Returns the string representation of this Time.
	/// </summary>
	public override string ToString()
	{
		return _seconds.ToString();
	}

	/// <summary>
	/// Returns the string representation of this Time.
	/// </summary>
	public string ToString(string format)
	{
		return _seconds.ToString(format);
	}

	/// <summary>
	/// Returns the string representation of this Time.
	/// </summary>
	public string ToString(IFormatProvider provider)
	{
		return _seconds.ToString(provider);
	}

	/// <summary>
	/// Returns the string representation of this Time.
	/// </summary>
	public string ToString(string? format, IFormatProvider? provider)
	{
		return _seconds.ToString(format, provider);
	}

	/// <summary>
	/// Creates a new Time from the specified number of days.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Time FromDays(double days)
	{
		return days * 86400.0;
	}

	/// <summary>
	/// Creates a new Time from the specified number of days.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Time FromHours(double hours)
	{
		return hours * 3600.0;
	}

	/// <summary>
	/// Creates a new Time from the specified number of minutes.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Time FromMinutes(double minutes)
	{
		return minutes * 60.0;
	}

	/// <summary>
	/// Creates a new Time from the specified number of seconds.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Time FromSeconds(double seconds)
	{
		return seconds;
	}

	/// <summary>
	/// Creates a new Time from the specified number of milliseconds.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Time FromMilliseconds(double ms)
	{
		return ms / 1000.0;
	}

	/// <summary>
	/// Parses a Time from a string.
	/// </summary>
	public static Time Parse(string s)
	{
		return double.Parse(s);
	}

	/// <summary>
	/// Parses a Time from a string.
	/// </summary>
	public static Time Parse(string s, NumberStyles style)
	{
		return double.Parse(s, style);
	}

	/// <summary>
	/// Parses a Time from a string.
	/// </summary>
	public static Time Parse(string s, IFormatProvider? provider)
	{
		return double.Parse(s, provider);
	}

	/// <summary>
	/// Parses a Time from a string.
	/// </summary>
	public static Time Parse(string s, NumberStyles style, IFormatProvider? provider)
	{
		return double.Parse(s, style, provider);
	}

	/// <summary>
	/// Attempts to parse a Time from a string.
	/// </summary>
	public static bool TryParse(string s, out Time result)
	{
		bool ret = double.TryParse(s, out var seconds);
		result = seconds;
		return ret;
	}

	/// <summary>
	/// Attempts to parse a Time from a string.
	/// </summary>
	public static bool TryParse(string? s, NumberStyles style, IFormatProvider? provider, out Time result)
	{
		bool ret = double.TryParse(s, style, provider, out var seconds);
		result = seconds;
		return ret;
	}

	/// <summary>
	/// Returns whether the specified Time value is either positive or negative infinity.
	/// </summary>
	public static bool IsInfinity(Time time)
	{
		return double.IsInfinity(time._seconds);
	}

	/// <summary>
	/// Returns whether the specified Time value is positive infinity.
	/// </summary>
	public static bool IsPositiveInfinity(Time time)
	{
		return double.IsPositiveInfinity(time._seconds);
	}

	/// <summary>
	/// Returns whether the specified Time value is negative infinity.
	/// </summary>
	public static bool IsNegativeInfinity(Time time)
	{
		return double.IsNegativeInfinity(time._seconds);
	}

	/// <summary>
	/// Returns whether the specified Time value is not a number (NaN).
	/// </summary>
	public static bool IsNaN(Time time)
	{
		return double.IsNaN(time._seconds);
	}

	/// <summary>
	/// Implicitly converts a Time to a float.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator float(Time time)
	{
		return (float)time._seconds;
	}

	/// <summary>
	/// Implicitly converts a Time to a double.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator double(Time time)
	{
		return time._seconds;
	}

	/// <summary>
	/// Implicitly converts a float to a Time.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Time(float seconds)
	{
		return new Time(seconds);
	}

	/// <summary>
	/// Explicitly converts a double to a Time.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Time(double seconds)
	{
		return new Time(seconds);
	}

	/// <summary>
	/// Implicitly converts a Time to a TimeSpan.
	/// </summary>
	public static implicit operator TimeSpan(Time time)
	{
		long ticks = (long)(time._seconds * 10000000.0);
		return new TimeSpan(ticks);
	}

	/// <summary>
	/// Implicitly converts a TimeSpan to a Time.
	/// </summary>
	public static implicit operator Time(TimeSpan ts)
	{
		return (double)ts.Ticks / 10000000.0;
	}

	/// <summary>
	/// Returns the negative of the specified Time.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Time operator -(Time time)
	{
		return 0.0 - time._seconds;
	}

	/// <summary>
	/// Returns the positive of the specified Time.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Time operator +(Time time)
	{
		return time;
	}

	/// <summary>
	/// Returns the difference between the specified Times.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Time operator -(Time time1, Time time2)
	{
		return time1._seconds - time2._seconds;
	}

	/// <summary>
	/// Returns the sum of the specified Times.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Time operator +(Time time1, Time time2)
	{
		return time1._seconds + time2._seconds;
	}

	/// <summary>
	/// Returns the specified numerator Time divided by the specified denominator Time.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float operator /(Time numer, Time denom)
	{
		return (float)(numer._seconds / denom._seconds);
	}

	/// <summary>
	/// Returns the specified numerator Time modded by the specified denominator Time.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Time operator %(Time numer, Time denom)
	{
		return numer._seconds % denom._seconds;
	}

	/// <summary>
	/// Returns whether the specified Times are equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(Time time1, Time time2)
	{
		return time1._seconds == time2._seconds;
	}

	/// <summary>
	/// Returns whether the specified Times are not equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(Time time1, Time time2)
	{
		return time1._seconds != time2._seconds;
	}

	/// <summary>
	/// Returns whether time1 is less than time2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator <(Time time1, Time time2)
	{
		return time1._seconds < time2._seconds;
	}

	/// <summary>
	/// Returns whether time1 is less than or equal to time2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator <=(Time time1, Time time2)
	{
		return time1._seconds <= time2._seconds;
	}

	/// <summary>
	/// Returns whether time1 is greater than time2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator >(Time time1, Time time2)
	{
		return time1._seconds > time2._seconds;
	}

	/// <summary>
	/// Returns whether time1 is greater than or equal to time2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator >=(Time time1, Time time2)
	{
		return time1._seconds >= time2._seconds;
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
		return (Time)gui.DoubleEditField(this, EditorHelpers.ReadOnly(flags));
	}
}
