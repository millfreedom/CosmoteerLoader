using System;
using System.IO;

namespace Halfling.Geometry;

/// <summary>
/// Contains extension methods related to geometric types.
/// </summary>
public static class Extensions
{
	/// <summary>
	/// Writes the specified Vector2 to this BinaryWriter.
	/// </summary>
	public static void Write(this BinaryWriter writer, Vector2 v)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(v.X);
		writer.Write(v.Y);
	}

	/// <summary>
	/// Writes the specified Vector3 to this BinaryWriter.
	/// </summary>
	public static void Write(this BinaryWriter writer, Vector3 v)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(v.X);
		writer.Write(v.Y);
		writer.Write(v.Z);
	}

	/// <summary>
	/// Writes the specified Vector4 to this BinaryWriter.
	/// </summary>
	public static void Write(this BinaryWriter writer, Vector4 v)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(v.X);
		writer.Write(v.Y);
		writer.Write(v.Z);
		writer.Write(v.W);
	}

	/// <summary>
	/// Writes the specified IntVector2 to this BinaryWriter.
	/// </summary>
	public static void Write(this BinaryWriter writer, IntVector2 v)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(v.X);
		writer.Write(v.Y);
	}

	/// <summary>
	/// Writes the specified IntVector3 to this BinaryWriter.
	/// </summary>
	public static void Write(this BinaryWriter writer, IntVector3 v)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(v.X);
		writer.Write(v.Y);
		writer.Write(v.Z);
	}

	/// <summary>
	/// Writes the specified IntVector4 to this BinaryWriter.
	/// </summary>
	public static void Write(this BinaryWriter writer, IntVector4 v)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(v.X);
		writer.Write(v.Y);
		writer.Write(v.Z);
		writer.Write(v.W);
	}

	/// <summary>
	/// Writes the specified Angle to this BinaryWriter.
	/// </summary>
	public static void Write(this BinaryWriter writer, Angle a)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(a);
	}

	/// <summary>
	/// Writes the specified Direction to this BinaryWriter.
	/// </summary>
	public static void Write(this BinaryWriter writer, Direction d)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(d);
	}

	/// <summary>
	/// Writes the specified Circle to this BinaryWriter.
	/// </summary>
	public static void Write(this BinaryWriter writer, Circle c)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(c.Center);
		writer.Write(c.Radius);
	}

	/// <summary>
	/// Writes the specified Arc to this BinaryWriter.
	/// </summary>
	public static void Write(this BinaryWriter writer, Arc a)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(a.NearEdge);
		writer.Write(a.Width);
	}

	/// <summary>
	/// Writes the specified Sector to this BinaryWriter.
	/// </summary>
	public static void Write(this BinaryWriter writer, Sector s)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(s.Circle);
		writer.Write(s.Arc);
	}

	/// <summary>
	/// Writes the specified Rect to this BinaryWriter.
	/// </summary>
	public static void Write(this BinaryWriter writer, Rect r)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(r.X);
		writer.Write(r.Y);
		writer.Write(r.Width);
		writer.Write(r.Height);
	}

	/// <summary>
	/// Writes the specified IntRect to this BinaryWriter.
	/// </summary>
	public static void Write(this BinaryWriter writer, IntRect ir)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(ir.X);
		writer.Write(ir.Y);
		writer.Write(ir.Width);
		writer.Write(ir.Height);
	}

	/// <summary>
	/// Writes the specified Line to this BinaryWriter.
	/// </summary>
	public static void Write(this BinaryWriter writer, Line l)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(l.Point1);
		writer.Write(l.Point2);
	}

	/// <summary>
	/// Writes the specified Ray to this BinaryWriter.
	/// </summary>
	public static void Write(this BinaryWriter writer, Ray r)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(r.Point1);
		writer.Write(r.Point2);
	}

	/// <summary>
	/// Writes the specified Segment to this BinaryWriter.
	/// </summary>
	public static void Write(this BinaryWriter writer, Segment s)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(s.Point1);
		writer.Write(s.Point2);
	}

	/// <summary>
	/// Writes the specified Matrix to this BinaryWriter.
	/// </summary>
	public static void Write(this BinaryWriter writer, Matrix m)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		for (int i = 0; i < 4; i++)
		{
			for (int j = 0; j < 4; j++)
			{
				writer.Write(m[i, j]);
			}
		}
	}

	/// <summary>
	/// Reads a Vector2 from this BinaryReader.
	/// </summary>
	public static Vector2 ReadVector2(this BinaryReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		return new Vector2(reader.ReadSingle(), reader.ReadSingle());
	}

	/// <summary>
	/// Reads a Vector3 from this BinaryReader.
	/// </summary>
	public static Vector3 ReadVector3(this BinaryReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		return new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
	}

	/// <summary>
	/// Reads a Vector4 from this BinaryReader.
	/// </summary>
	public static Vector4 ReadVector4(this BinaryReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		return new Vector4(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
	}

	/// <summary>
	/// Reads a IntVector2 from this BinaryReader.
	/// </summary>
	public static IntVector2 ReadIntVector2(this BinaryReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		return new IntVector2(reader.ReadInt32(), reader.ReadInt32());
	}

	/// <summary>
	/// Reads a IntVector3 from this BinaryReader.
	/// </summary>
	public static IntVector3 ReadIntVector3(this BinaryReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		return new IntVector3(reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
	}

	/// <summary>
	/// Reads a IntVector4 from this BinaryReader.
	/// </summary>
	public static IntVector4 ReadIntVector4(this BinaryReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		return new IntVector4(reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
	}

	/// <summary>
	/// Reads an Angle from this BinaryReader.
	/// </summary>
	public static Angle ReadAngle(this BinaryReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		return reader.ReadSingle();
	}

	/// <summary>
	/// Reads a Direction from this BinaryReader.
	/// </summary>
	public static Direction ReadDirection(this BinaryReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		return (Direction)reader.ReadSingle();
	}

	/// <summary>
	/// Reads a Circle from this BinaryReader.
	/// </summary>
	public static Circle ReadCircle(this BinaryReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		Circle c = default;
		c.Center = reader.ReadVector2();
		c.Radius = reader.ReadSingle();
		return c;
	}

	/// <summary>
	/// Reads an Arc from this BinaryReader.
	/// </summary>
	public static Arc ReadArc(this BinaryReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		Arc a = default;
		a.NearEdge = reader.ReadDirection();
		a.Width = reader.ReadAngle();
		return a;
	}

	/// <summary>
	/// Reads a Sector from this BinaryReader.
	/// </summary>
	public static Sector ReadSector(this BinaryReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		Sector s = default;
		s.Circle = reader.ReadCircle();
		s.Arc = reader.ReadArc();
		return s;
	}

	/// <summary>
	/// Reads a Rect from this BinaryReader.
	/// </summary>
	public static Rect ReadRect(this BinaryReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		Rect r = default;
		r.X = reader.ReadSingle();
		r.Y = reader.ReadSingle();
		r.Width = reader.ReadSingle();
		r.Height = reader.ReadSingle();
		return r;
	}

	/// <summary>
	/// Reads an IntRect from this BinaryReader.
	/// </summary>
	public static IntRect ReadIntRect(this BinaryReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		IntRect ir = default;
		ir.X = reader.ReadInt32();
		ir.Y = reader.ReadInt32();
		ir.Width = reader.ReadInt32();
		ir.Height = reader.ReadInt32();
		return ir;
	}

	/// <summary>
	/// Reads a Line from this BinaryReader.
	/// </summary>
	public static Line ReadLine(this BinaryReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		Line l = default;
		l.Point1 = reader.ReadVector2();
		l.Point2 = reader.ReadVector2();
		return l;
	}

	/// <summary>
	/// Reads a Ray from this BinaryReader.
	/// </summary>
	public static Ray ReadRay(this BinaryReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		Ray r = default;
		r.Point1 = reader.ReadVector2();
		r.Point2 = reader.ReadVector2();
		return r;
	}

	/// <summary>
	/// Reads a Segment from this BinaryReader.
	/// </summary>
	public static Segment ReadSegment(this BinaryReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		Segment s = default;
		s.Point1 = reader.ReadVector2();
		s.Point2 = reader.ReadVector2();
		return s;
	}

	/// <summary>
	/// Reads a Matrix from this BinaryReader.
	/// </summary>
	public static Matrix ReadMatrix(this BinaryReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		Matrix m = default;
		for (int i = 0; i < 4; i++)
		{
			for (int j = 0; j < 4; j++)
			{
				m[i, j] = reader.ReadSingle();
			}
		}
		return m;
	}

	/// <summary>
	/// Returns the result of rotating this HHexDirection the specified number of 60-degree clockwise rotations.
	/// </summary>
	public static HHexDirection Rotate(this HHexDirection dir, int rotations)
	{
		byte b = (byte)dir;
		return (HHexDirection)Mathx.BitShiftWrapped(b, rotations, 6);
	}

	/// <summary>
	/// Returns the result of rotating this VHexDirection the specified number of 60-degree clockwise rotations.
	/// </summary>
	public static VHexDirection Rotate(this VHexDirection dir, int rotations)
	{
		byte b = (byte)dir;
		return (VHexDirection)Mathx.BitShiftWrapped(b, rotations, 6);
	}
}
