namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Contains part-related extension methods.
/// </summary>
internal static class Extensions
{
	/// <summary>
	/// Rotates this AdjacencyFlags by the specified 90-degree intervals.
	/// </summary>
	public static AdjacencyFlags RotateFlip(this AdjacencyFlags flags, int rot, bool flipX)
	{
		byte bFlags = (byte)flags;
		if (flipX)
		{
			bFlags = (byte)(((bFlags & 1) << 2) | ((bFlags & 4) >> 2) | ((bFlags & 0x80) >> 4) | ((bFlags & 8) << 4) | ((bFlags & 0x40) >> 2) | ((bFlags & 0x10) << 2) | (bFlags & 0x22));
		}
		int shift = rot * 2;
		return (AdjacencyFlags)((bFlags << shift) | (bFlags >> 8 - shift));
	}

	/// <summary>
	/// Rotates this AdjacencyFlags by the specified 45-degree intervals.
	/// </summary>
	public static AdjacencyFlags RotateFlipHalf(this AdjacencyFlags flags, int rot, bool flipX)
	{
		byte bFlags = (byte)flags;
		if (flipX)
		{
			bFlags = (byte)(((bFlags & 1) << 2) | ((bFlags & 4) >> 2) | ((bFlags & 0x80) >> 4) | ((bFlags & 8) << 4) | ((bFlags & 0x40) >> 2) | ((bFlags & 0x10) << 2) | (bFlags & 0x22));
		}
		return (AdjacencyFlags)((bFlags << rot) | (bFlags >> 8 - rot));
	}
}
