using System;
using System.IO;
using Halfling.Geometry;

namespace Halfling.Graphics;

/// <summary>
/// Contains graphics-related extension methods.
/// </summary>
public static class Extensions
{
	/// <summary>
	/// Returns the .Net type that corresponds to this ShaderConstantType.
	/// </summary>
	public static Type ToSystemType(this ShaderConstantType sct)
	{
		return sct switch
		{
			ShaderConstantType.Bool => typeof(bool), 
			ShaderConstantType.Int => typeof(int), 
			ShaderConstantType.Float => typeof(float), 
			ShaderConstantType.Vector2 => typeof(Vector2), 
			ShaderConstantType.Vector3 => typeof(Vector3), 
			ShaderConstantType.Vector4 => typeof(Vector4), 
			ShaderConstantType.Color => typeof(Color), 
			ShaderConstantType.Matrix => typeof(Matrix), 
			ShaderConstantType.Texture => typeof(Texture), 
			_ => throw new NotSupportedException($"Unknown ShaderConstantType '{sct}'."), 
		};
	}

	/// <summary>
	/// Writes the specified Color to this BinaryWriter.
	/// </summary>
	public static void Write(this BinaryWriter writer, Color c)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(c.R);
		writer.Write(c.G);
		writer.Write(c.B);
		writer.Write(c.A);
	}

	/// <summary>
	/// Writes the specified IntColor to this BinaryWriter.
	/// </summary>
	public static void Write(this BinaryWriter writer, IntColor c)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(c.R);
		writer.Write(c.G);
		writer.Write(c.B);
		writer.Write(c.A);
	}

	/// <summary>
	/// Reads a Color from this BinaryReader.
	/// </summary>
	public static Color ReadColor(this BinaryReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		return new Color(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
	}

	/// <summary>
	/// Reads an IntColor from this BinaryReader.
	/// </summary>
	public static IntColor ReadIntColor(this BinaryReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		return new IntColor(reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), reader.ReadByte());
	}
}
