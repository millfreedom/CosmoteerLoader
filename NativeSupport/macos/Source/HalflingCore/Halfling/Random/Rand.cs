using System;
using System.Collections.Generic;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Timing;

namespace Halfling.Random;

/// <summary>
/// A base class for classes that implements the IRand interface.
/// </summary>
public abstract class Rand
{
	/// <summary>
	/// Returns a pseudorandom signed 8-bit integer.
	/// </summary>
	public virtual sbyte Int8()
	{
		return (sbyte)(UInt64() & 0xFF);
	}

	/// <summary>
	/// Returns a pseudorandom signed 8-bit integer between low and high, inclusive.
	/// </summary>
	public virtual sbyte Int8(sbyte low, sbyte high)
	{
		if (high < low)
		{
			throw new ArgumentOutOfRangeException("high", "The high parameter must be greater than or equal to the low parameter.");
		}
		if (low == sbyte.MinValue && high == sbyte.MaxValue)
		{
			return Int8();
		}
		if (low == high)
		{
			return low;
		}
		uint range = (uint)(high - low + 1);
		uint numBuckets = 255 / range;
		uint max = numBuckets * range;
		byte r;
		do
		{
			r = UInt8();
		}
		while (r >= max);
		return (sbyte)(r / numBuckets + low);
	}

	/// <summary>
	/// Returns a pseudorandom signed 8-bit integer within the specified range, inclusive.
	/// </summary>
	public sbyte Int8(Range<sbyte> range)
	{
		return Int8(range.Min, range.Max);
	}

	/// <summary>
	/// Returns a pseudorandom unsigned 8-bit integer.
	/// </summary>
	public virtual byte UInt8()
	{
		return (byte)(UInt64() & 0xFF);
	}

	/// <summary>
	/// Returns a pseudorandom unsigned 8-bit integer between low and high, inclusive.
	/// </summary>
	public virtual byte UInt8(byte low, byte high)
	{
		if (high < low)
		{
			throw new ArgumentOutOfRangeException("high", "The high parameter must be greater than or equal to the low parameter.");
		}
		if (low == 0 && high == byte.MaxValue)
		{
			return UInt8();
		}
		if (low == high)
		{
			return low;
		}
		uint range = (uint)(high - low + 1);
		uint numBuckets = 255 / range;
		uint max = numBuckets * range;
		byte r;
		do
		{
			r = UInt8();
		}
		while (r >= max);
		return (byte)(r / numBuckets + low);
	}

	/// <summary>
	/// Returns a pseudorandom unsigned 8-bit integer within the specified range, inclusive.
	/// </summary>
	public byte UInt8(Range<byte> range)
	{
		return UInt8(range.Min, range.Max);
	}

	/// <summary>
	/// Returns a pseudorandom signed 16-bit integer.
	/// </summary>
	public virtual short Int16()
	{
		return (short)(UInt64() & 0xFFFF);
	}

	/// <summary>
	/// Returns a pseudorandom signed 16-bit integer between low and high, inclusive.
	/// </summary>
	public virtual short Int16(short low, short high)
	{
		if (high < low)
		{
			throw new ArgumentOutOfRangeException("high", "The high parameter must be greater than or equal to the low parameter.");
		}
		if (low == short.MinValue && high == short.MaxValue)
		{
			return Int16();
		}
		if (low == high)
		{
			return low;
		}
		uint range = (uint)(high - low + 1);
		uint numBuckets = 65535 / range;
		uint max = numBuckets * range;
		ushort r;
		do
		{
			r = UInt16();
		}
		while (r >= max);
		return (short)(r / numBuckets + low);
	}

	/// <summary>
	/// Returns a pseudorandom signed 16-bit integer within the specified range, inclusive.
	/// </summary>
	public short Int16(Range<short> range)
	{
		return Int16(range.Min, range.Max);
	}

	/// <summary>
	/// Returns a pseudorandom unsigned 16-bit integer.
	/// </summary>
	public virtual ushort UInt16()
	{
		return (ushort)(UInt64() & 0xFFFF);
	}

	/// <summary>
	/// Returns a pseudorandom unsigned 16-bit integer between low and high, inclusive.
	/// </summary>
	public virtual ushort UInt16(ushort low, ushort high)
	{
		if (high < low)
		{
			throw new ArgumentOutOfRangeException("high", "The high parameter must be greater than or equal to the low parameter.");
		}
		if (low == 0 && high == ushort.MaxValue)
		{
			return UInt16();
		}
		if (low == high)
		{
			return low;
		}
		uint range = (uint)(high - low + 1);
		uint numBuckets = 65535 / range;
		uint max = numBuckets * range;
		ushort r;
		do
		{
			r = UInt16();
		}
		while (r >= max);
		return (ushort)(r / numBuckets + low);
	}

	/// <summary>
	/// Returns a pseudorandom unsigned 16-bit integer within the specified range, inclusive.
	/// </summary>
	public ushort UInt16(Range<ushort> range)
	{
		return UInt16(range.Min, range.Max);
	}

	/// <summary>
	/// Returns a pseudorandom signed 32-bit integer.
	/// </summary>
	public virtual int Int32()
	{
		return (int)(UInt64() & 0xFFFFFFFFu);
	}

	/// <summary>
	/// Returns a pseudorandom signed 32-bit integer between low and high, inclusive.
	/// </summary>
	public virtual int Int32(int low, int high)
	{
		if (high < low)
		{
			throw new ArgumentOutOfRangeException("high", "The high parameter must be greater than or equal to the low parameter.");
		}
		if (low == int.MinValue && high == int.MaxValue)
		{
			return Int32();
		}
		if (low == high)
		{
			return low;
		}
		uint range = (uint)(high - low + 1);
		uint numBuckets = uint.MaxValue / range;
		uint max = numBuckets * range;
		uint r;
		do
		{
			r = UInt32();
		}
		while (r >= max);
		return (int)(r / numBuckets + low);
	}

	/// <summary>
	/// Returns a pseudorandom signed 32-bit integer within the specified range, inclusive.
	/// </summary>
	public int Int32(Range<int> range)
	{
		return Int32(range.Min, range.Max);
	}

	/// <summary>
	/// Returns a pseudorandom unsigned 32-bit integer.
	/// </summary>
	public virtual uint UInt32()
	{
		return (uint)(UInt64() & 0xFFFFFFFFu);
	}

	/// <summary>
	/// Returns a pseudorandom unsigned 32-bit integer between low and high, inclusive.
	/// </summary>
	public virtual uint UInt32(uint low, uint high)
	{
		if (high < low)
		{
			throw new ArgumentOutOfRangeException("high", "The high parameter must be greater than or equal to the low parameter.");
		}
		if (low == 0 && high == uint.MaxValue)
		{
			return UInt32();
		}
		if (low == high)
		{
			return low;
		}
		uint range = high - low + 1;
		uint numBuckets = uint.MaxValue / range;
		uint max = numBuckets * range;
		uint r;
		do
		{
			r = UInt32();
		}
		while (r >= max);
		return r / numBuckets + low;
	}

	/// <summary>
	/// Returns a pseudorandom unsigned 32-bit integer within the specified range, inclusive.
	/// </summary>
	public uint UInt32(Range<uint> range)
	{
		return UInt32(range.Min, range.Max);
	}

	/// <summary>
	/// Returns a pseudorandom signed 64-bit integer.
	/// </summary>
	public virtual long Int64()
	{
		return (long)UInt64();
	}

	/// <summary>
	/// Returns a pseudorandom signed 64-bit integer between low and high, inclusive.
	/// </summary>
	public virtual long Int64(long low, long high)
	{
		if (high < low)
		{
			throw new ArgumentOutOfRangeException("high", "The high parameter must be greater than or equal to the low parameter.");
		}
		if (low == long.MinValue && high == long.MaxValue)
		{
			return Int64();
		}
		if (low == high)
		{
			return low;
		}
		ulong range = (ulong)(high - low + 1);
		ulong numBuckets = ulong.MaxValue / range;
		ulong max = numBuckets * range;
		ulong r;
		do
		{
			r = UInt64();
		}
		while (r >= max);
		return (long)(r / numBuckets) + low;
	}

	/// <summary>
	/// Returns a pseudorandom signed 64-bit integer within the specified range, inclusive.
	/// </summary>
	public long Int64(Range<long> range)
	{
		return Int64(range.Min, range.Max);
	}

	/// <summary>
	/// Returns a pseudorandom unsigned 64-bit integer.
	/// </summary>
	public abstract ulong UInt64();

	/// <summary>
	/// Returns a pseudorandom unsigned 64-bit integer between low and high, inclusive.
	/// </summary>
	public virtual ulong UInt64(ulong low, ulong high)
	{
		if (high < low)
		{
			throw new ArgumentOutOfRangeException("high", "The high parameter must be greater than or equal to the low parameter.");
		}
		if (low == 0L && high == ulong.MaxValue)
		{
			return UInt64();
		}
		if (low == high)
		{
			return low;
		}
		ulong range = high - low + 1;
		ulong numBuckets = ulong.MaxValue / range;
		ulong max = numBuckets * range;
		ulong r;
		do
		{
			r = UInt64();
		}
		while (r >= max);
		return r / numBuckets + low;
	}

	/// <summary>
	/// Returns a pseudorandom unsigned 64-bit integer within the specified range, inclusive.
	/// </summary>
	public ulong UInt64(Range<ulong> range)
	{
		return UInt64(range.Min, range.Max);
	}

	/// <summary>
	/// Returns a pseudorandom single-precision floating-point number between 0 and 1, inclusive.
	/// </summary>
	public virtual float Single()
	{
		uint val = UInt32();
		return (float)(val >> 8) / 16777216f;
	}

	/// <summary>
	/// Returns a pseudorandom single-precision floating-point number between low and high, inclusive.
	/// </summary>
	public virtual float Single(float low, float high)
	{
		high = Mathx.Max(low, high);
		return Single() * (high - low) + low;
	}

	/// <summary>
	/// Returns a pseudorandom single-precision floating-point number within the specified range, inclusive.
	/// </summary>
	public float Single(Range<float> range)
	{
		return Single(range.Min, range.Max);
	}

	/// <summary>
	/// Returns a pseudorandom double-precision floating-point number between 0 and 1, inclusive.
	/// </summary>
	public virtual double Double()
	{
		ulong val = UInt64();
		return (double)(val >> 11) / 9007199254740992.0;
	}

	/// <summary>
	/// Returns a pseudorandom double-precision floating-point number between low and high, inclusive.
	/// </summary>
	public virtual double Double(double low, double high)
	{
		high = Mathx.Max(low, high);
		return Double() * (high - low) + low;
	}

	/// <summary>
	/// Returns a pseudorandom double-precision floating-point number within the specified range, inclusive.
	/// </summary>
	public double Double(Range<double> range)
	{
		return Double(range.Min, range.Max);
	}

	/// <summary>
	/// Returns a pseudorandom boolean, either true of false.
	/// </summary>
	public virtual bool Boolean()
	{
		return Int64() < 0;
	}

	/// <summary>
	/// Returns a pseudorandom Direction.
	/// </summary>
	public Direction Direction()
	{
		return (Direction)Single(Halfling.Geometry.Direction.LowerBound, Halfling.Geometry.Direction.UpperBound - float.Epsilon);
	}

	/// <summary>
	/// Returns a pseudorandom Direction within the specified Arc.
	/// </summary>
	public Direction Direction(Arc arc)
	{
		return arc.NearEdge + Single(0f, arc.Width);
	}

	/// <summary>
	/// Returns a pseudorandom angle between 0 and 2 PI.
	/// </summary>
	public Angle Angle()
	{
		return Single() * ((float)Math.PI * 2f);
	}

	/// <summary>
	/// Returns a pseudorandom angle between low and high, inclusive.
	/// </summary>
	public Angle Angle(Angle low, Angle high)
	{
		return Single(low, high);
	}

	/// <summary>
	/// Returns a pseudorandom angle within the specified range, inclusive.
	/// </summary>
	public Angle Angle(Range<Angle> range)
	{
		return Angle(range.Min, range.Max);
	}

	/// <summary>
	/// Returns a pseudorandom normal vector.
	/// </summary>
	public Vector2 Normal()
	{
		return Halfling.Geometry.Vector2.FromAngle(Direction());
	}

	/// <summary>
	/// Returns a pseudorandom normal vector within the specified Arc..
	/// </summary>
	public Vector2 Normal(Arc arc)
	{
		return Halfling.Geometry.Vector2.FromAngle(Direction(arc));
	}

	/// <summary>
	/// Returns a pseudorandom (uniformly likely) point within the specified Rect.
	/// </summary>
	public Vector2 PointInside(Rect rect)
	{
		return new Vector2(Single(rect.Left, rect.Right), Single(rect.Top, rect.Bottom));
	}

	/// <summary>
	/// Returns a pseudorandom (uniformly likely) point within the specified RotRect.
	/// </summary>
	public Vector2 PointInside(RotRect rotRect)
	{
		return PointInside(rotRect.Rect).RotateAround(rotRect.Corner1, rotRect.Rotation);
	}

	/// <summary>
	/// Returns a pseudorandom (uniformly likely) point within the specified IntRect.
	/// </summary>
	public IntVector2 PointInside(IntRect rect)
	{
		return new IntVector2(Int32(rect.Left, rect.Right - 1), Int32(rect.Top, rect.Bottom - 1));
	}

	/// <summary>
	/// Returns a pseudorandom (uniformly likely) point within the specified Circle.
	/// </summary>
	public Vector2 PointInside(Circle circle)
	{
		float t = Single(0f, (float)Math.PI * 2f);
		float u = Single() + Single();
		float r = ((u > 1f) ? (2f - u) : u);
		Mathx.SinCos(t, out var sinT, out var cosT);
		return circle.Center + new Vector2(r * cosT, r * sinT) * circle.Radius;
	}

	/// <summary>
	/// Returns a pseudorandom (uniformly likely) point that lies between the specified points.
	/// </summary>
	public Vector2 PointBetween(Vector2 p1, Vector2 p2)
	{
		float t = Single();
		return p1 + (p2 - p1) * t;
	}

	/// <summary>
	/// Returns a pseudorandom (uniformly likely) point that lies between the specified points.
	/// </summary>
	public Vector3 PointBetween(Vector3 p1, Vector3 p2)
	{
		float t = Single();
		return p1 + (p2 - p1) * t;
	}

	/// <summary>
	/// Returns a pseudorandom (uniformly likely) point that lies between the specified points.
	/// </summary>
	public Vector4 PointBetween(Vector4 p1, Vector4 p2)
	{
		float t = Single();
		return p1 + (p2 - p1) * t;
	}

	/// <summary>
	/// Fills a byte array with pseudorandom bytes.
	/// </summary>
	/// <param name="buf">The array to which pseudorandom bytes are written.</param>
	public void FillBytes(byte[] buf)
	{
		if (buf == null)
		{
			throw new ArgumentNullException("buf");
		}
		FillBytes(buf, 0, buf.Length);
	}

	/// <summary>
	/// Fills a byte array with pseudorandom bytes.
	/// </summary>
	/// <param name="buf">The array to which pseudorandom bytes are written.</param>
	/// <param name="count">The index in the array at which to start writing pseudorandom bytes.</param>
	/// <param name="index">The number of pseudorandom bytes to write.</param>
	public virtual void FillBytes(byte[] buf, int index, int count)
	{
		if (buf == null)
		{
			throw new ArgumentNullException("buf");
		}
		for (int i = 0; i < count; i++)
		{
			buf[index + i] = UInt8();
		}
	}

	/// <summary>
	/// Randomizes the order of the specified array.
	/// </summary>
	public void RandomizeOrder<T>(T[] array)
	{
		RandomizeOrder(array, 0, array.Length);
	}

	/// <summary>
	/// Randomizes the order of the specified array.
	/// </summary>
	/// <param name="index">The starting index of the elements to randomize.</param>
	/// <param name="count">The number of elements from the starting index to randomize.</param>
	public void RandomizeOrder<T>(T[] array, int index, int count)
	{
		if (array == null)
		{
			throw new ArgumentNullException("array");
		}
		for (int i = index; i < index + count; i++)
		{
			int i2 = Int32(i, index + count - 1);
			Util.Swap(ref array[i], ref array[i2]);
		}
	}

	/// <summary>
	/// Randomizes the order of the specified list.
	/// </summary>
	public void RandomizeOrder<T>(IList<T> list)
	{
		RandomizeOrder(list, 0, list.Count);
	}

	/// <summary>
	/// Randomizes the order of the specified list.
	/// </summary>
	/// <param name="index">The starting index of the elements to randomize.</param>
	/// <param name="count">The number of elements from the starting index to randomize.</param>
	public void RandomizeOrder<T>(IList<T> list, int index, int count)
	{
		if (list == null)
		{
			throw new ArgumentNullException("list");
		}
		for (int i = index; i < index + count; i++)
		{
			int i2 = Int32(i, index + count - 1);
			T temp = list[i];
			list[i] = list[i2];
			list[i2] = temp;
		}
	}

	/// <summary>
	/// Returns an element selected at random from the specified array.
	/// </summary>
	public T SelectElement<T>(T[] array)
	{
		return SelectElement(array, 0, array.Length);
	}

	/// <summary>
	/// Returns an element selected at random from the specified array.
	/// </summary>
	/// <param name="index">The starting index of the subset of elements to select from.</param>
	/// <param name="count">The number of elements from the starting index to select from.</param>
	public T SelectElement<T>(T[] array, int index, int count)
	{
		if (count == 1)
		{
			return array[index];
		}
		return array[Int32(index, index + count - 1)];
	}

	/// <summary>
	/// Returns an element selected at random from the specified list.
	/// </summary>
	public T SelectElement<T>(IReadOnlyList<T> list)
	{
		return SelectElement(list, 0, list.Count);
	}

	/// <summary>
	/// Returns an element selected at random from the specified list.
	/// </summary>
	/// <param name="index">The starting index of the subset of elements to select from.</param>
	/// <param name="count">The number of elements from the starting index to select from.</param>
	public T SelectElement<T>(IReadOnlyList<T> list, int index, int count)
	{
		if (count == 1)
		{
			return list[index];
		}
		return list[Int32(index, index + count - 1)];
	}

	/// <summary>
	/// Removes and returns an element selected at random from the specified list.
	/// </summary>
	public T RemoveElement<T>(IList<T> list)
	{
		return RemoveElement(list, 0, list.Count);
	}

	/// <summary>
	/// Removes and returns an element selected at random from the specified list.
	/// </summary>
	/// <param name="index">The starting index of the subset of elements to select from.</param>
	/// <param name="count">The number of elements from the starting index to select from.</param>
	public T RemoveElement<T>(IList<T> list, int index, int count)
	{
		if (count == 1)
		{
			T ret = list[index];
			list.RemoveAt(index);
			return ret;
		}
		int i = Int32(index, index + count - 1);
		T ret2 = list[i];
		list.RemoveAt(i);
		return ret2;
	}

	/// <summary>
	/// Returns a pseudorandom Vector2 where each component is between 0 and 1, inclusive.
	/// </summary>
	public Vector2 Vector2()
	{
		return new Vector2(Single(), Single());
	}

	/// <summary>
	/// Returns a pseudorandom Vector2 between low and high (per axis), inclusive.
	/// </summary>
	public Vector2 Vector2(Vector2 low, Vector2 high)
	{
		return new Vector2(Single(low.X, high.X), Single(low.Y, high.Y));
	}

	/// <summary>
	/// Returns a pseudorandom Vector2 within the specified range, inclusive.
	/// </summary>
	public Vector2 Vector2(Range<Vector2> range)
	{
		return Vector2(range.Min, range.Max);
	}

	/// <summary>
	/// Returns a pseudorandom IntVector2 where each component is between 0 and 1, inclusive.
	/// </summary>
	public IntVector2 IntVector2()
	{
		return new IntVector2(Int32(), Int32());
	}

	/// <summary>
	/// Returns a pseudorandom IntVector2 between low and high (per axis), inclusive.
	/// </summary>
	public IntVector2 IntVector2(IntVector2 low, IntVector2 high)
	{
		return new IntVector2(Int32(low.X, high.X), Int32(low.Y, high.Y));
	}

	/// <summary>
	/// Returns a pseudorandom IntVector2 within the specified range, inclusive.
	/// </summary>
	public IntVector2 IntVector2(Range<IntVector2> range)
	{
		return IntVector2(range.Min, range.Max);
	}

	/// <summary>
	/// Returns a pseudorandom Vector3 where each component is between 0 and 1, inclusive.
	/// </summary>
	public Vector3 Vector3()
	{
		return new Vector3(Single(), Single(), Single());
	}

	/// <summary>
	/// Returns a pseudorandom Vector3 between low and high (per axis), inclusive.
	/// </summary>
	public Vector3 Vector3(Vector3 low, Vector3 high)
	{
		return new Vector3(Single(low.X, high.X), Single(low.Y, high.Y), Single(low.Z, high.Z));
	}

	/// <summary>
	/// Returns a pseudorandom Vector3 within the specified range, inclusive.
	/// </summary>
	public Vector3 Vector3(Range<Vector3> range)
	{
		return Vector3(range.Min, range.Max);
	}

	/// <summary>
	/// Returns a pseudorandom IntVector3 where each component is between 0 and 1, inclusive.
	/// </summary>
	public IntVector3 IntVector3()
	{
		return new IntVector3(Int32(), Int32(), Int32());
	}

	/// <summary>
	/// Returns a pseudorandom IntVector3 between low and high (per axis), inclusive.
	/// </summary>
	public IntVector3 IntVector3(IntVector3 low, IntVector3 high)
	{
		return new IntVector3(Int32(low.X, high.X), Int32(low.Y, high.Y), Int32(low.Z, high.Z));
	}

	/// <summary>
	/// Returns a pseudorandom IntVector3 within the specified range, inclusive.
	/// </summary>
	public IntVector3 IntVector3(Range<IntVector3> range)
	{
		return IntVector3(range.Min, range.Max);
	}

	/// <summary>
	/// Returns a pseudorandom Vector4 where each component is between 0 and 1, inclusive.
	/// </summary>
	public Vector4 Vector4()
	{
		return new Vector4(Single(), Single(), Single(), Single());
	}

	/// <summary>
	/// Returns a pseudorandom Vector4 between low and high (per axis), inclusive.
	/// </summary>
	public Vector4 Vector4(Vector4 low, Vector4 high)
	{
		return new Vector4(Single(low.X, high.X), Single(low.Y, high.Y), Single(low.Z, high.Z), Single(low.W, high.W));
	}

	/// <summary>
	/// Returns a pseudorandom Vector4 within the specified range, inclusive.
	/// </summary>
	public Vector4 Vector4(Range<Vector4> range)
	{
		return Vector4(range.Min, range.Max);
	}

	/// <summary>
	/// Returns a pseudorandom IntVector4 where each component is between 0 and 1, inclusive.
	/// </summary>
	public IntVector4 IntVector4()
	{
		return new IntVector4(Int32(), Int32(), Int32(), Int32());
	}

	/// <summary>
	/// Returns a pseudorandom IntVector4 between low and high (per axis), inclusive.
	/// </summary>
	public IntVector4 IntVector4(IntVector4 low, IntVector4 high)
	{
		return new IntVector4(Int32(low.X, high.X), Int32(low.Y, high.Y), Int32(low.Z, high.Z), Int32(low.W, high.W));
	}

	/// <summary>
	/// Returns a pseudorandom IntVector4 within the specified range, inclusive.
	/// </summary>
	public IntVector4 IntVector4(Range<IntVector4> range)
	{
		return IntVector4(range.Min, range.Max);
	}

	/// <summary>
	/// Returns a pseudorandom Color with a random alpha value.
	/// </summary>
	public Color Color()
	{
		return new Color(Single(), Single(), Single(), Single());
	}

	/// <summary>
	/// Returns a pseudorandom Color with a constant alpha value.
	/// </summary>
	public Color Color(float alpha)
	{
		return new Color(Single(), Single(), Single(), alpha);
	}

	/// <summary>
	/// Returns a pseudorandom Color between low and high (per color channel), inclusive.
	/// </summary>
	public Color Color(Color low, Color high)
	{
		return new Color(Single(low.R, high.R), Single(low.G, high.G), Single(low.B, high.B), Single(low.A, high.A));
	}

	/// <summary>
	/// Returns a pseudorandom Color within the specified range, inclusive.
	/// </summary>
	public Color Color(Range<Color> range)
	{
		return Color(range.Min, range.Max);
	}

	/// <summary>
	/// Returns a pseudorandom Time.
	/// </summary>
	public Time Time()
	{
		return Double();
	}

	/// <summary>
	/// Returns a pseudorandom Time between low and high, inclusive.
	/// </summary>
	public Time Time(Time low, Time high)
	{
		return Double(low, high);
	}

	/// <summary>
	/// Returns a pseudorandom Time within the specified range, inclusive.
	/// </summary>
	public Time Time(Range<Time> range)
	{
		return Time(range.Min, range.Max);
	}
}
