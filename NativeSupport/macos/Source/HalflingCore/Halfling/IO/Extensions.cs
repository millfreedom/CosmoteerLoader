using System;
using System.IO;

namespace Halfling.IO;

/// <summary>
/// Contains IO-related extension methods
/// </summary>
public static class Extensions
{
	/// <summary>
	/// Reads a variable-length unsigned 32-bit integer from this BinaryReader.
	/// If the value is less than 128, one byte will be used.
	/// If the value is greater than 127 but less than 16384, two bytes will be used.
	/// If the value is greater than 16383 but less than 2097152, three bytes will be used.
	/// If the value is greater than 2097152, up to a maximum of 536870912, four bytes will be used.
	/// </summary>
	public static uint ReadVariableLengthUInt32(this BinaryReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		uint val = reader.ReadByte();
		int bytes = 1;
		if ((val & 1) != 0)
		{
			bytes++;
			if ((val & 2) != 0)
			{
				bytes++;
				if ((val & 4) != 0)
				{
					bytes++;
				}
			}
		}
		for (int i = 1; i < bytes; i++)
		{
			val |= (uint)(reader.ReadByte() << i * 8);
		}
		return val >> Mathx.Min(bytes, 3);
	}

	/// <summary>
	/// Writes a variable-length unsigned 32-bit integer to this BinaryWriter.
	/// If the value is less than 128, one byte will be used.
	/// If the value is greater than 127 but less than 16384, two bytes will be used.
	/// If the value is greater than 16383 but less than 2097152, three bytes will be used.
	/// If the value is greater than 2097152, up to a maximum of 536870911, four bytes will be used.
	/// </summary>
	public static void WriteVariableLength(this BinaryWriter writer, uint val)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		if (val > 536870911)
		{
			throw new ArgumentException("The specified value cannot be greater than 536870911.", "val");
		}
		int bytes = ((val < 128) ? 1 : ((val < 16384) ? 2 : ((val >= 2097152) ? 4 : 3)));
		val <<= Mathx.Min(bytes, 3);
		switch (bytes)
		{
		case 2:
			val |= 1;
			break;
		case 3:
			val |= 3;
			break;
		case 4:
			val |= 7;
			break;
		}
		for (int i = 0; i < bytes; i++)
		{
			writer.Write((byte)(val >> i * 8));
		}
	}

	/// <summary>
	/// Returns the number of bytes that will be written for this unsigned 32-bit integer when using WriteVariableLength.
	/// </summary>
	public static int GetVariableLengthBytes(this uint val)
	{
		if (val > 536870911)
		{
			throw new ArgumentException("The specified value cannot be greater than 536870911.", "val");
		}
		if (val < 128)
		{
			return 1;
		}
		if (val < 16384)
		{
			return 2;
		}
		if (val < 2097152)
		{
			return 3;
		}
		return 4;
	}
}
