using System;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Halfling.Windows;

/// <summary>
/// Stores information about a particular display mode that is available for a monitor.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
public struct ScreenMode : IEquatable<ScreenMode>, IComparable<ScreenMode>
{
	/// <summary>
	/// Indicates that the default screen mode should be used.
	/// </summary>
	public static readonly ScreenMode Default;

	/// <summary>
	/// The width of the resolution in pixels.
	/// </summary>
	[Serialize]
	[PortableHash]
	public int Width;

	/// <summary>
	/// The height of the resolution in pixels.
	/// </summary>
	[Serialize]
	[PortableHash]
	public int Height;

	/// <summary>
	/// The refresh rate in frames-per-second.
	/// </summary>
	[Serialize]
	[PortableHash]
	public int RefreshRate;

	/// <summary>
	/// Gets or sets the width and height of this ScreenMode as an IntVector2.
	/// </summary>
	public IntVector2 Resolution
	{
		readonly get
		{
			return new IntVector2(Width, Height);
		}
		set
		{
			Width = value.X;
			Height = value.Y;
		}
	}

	/// <summary>
	/// Initializes a new ScreenMode.
	/// </summary>
	public ScreenMode(int width, int height, int refreshRate)
	{
		Width = width;
		Height = height;
		RefreshRate = refreshRate;
	}

	/// <summary>
	/// Initializes a new ScreenMode.
	/// </summary>
	public ScreenMode(IntVector2 resolution, int refreshRate)
	{
		Width = resolution.X;
		Height = resolution.Y;
		RefreshRate = refreshRate;
	}

	/// <summary>
	/// Returns whether this ScreenMode is equal to the specified ScreenMode.
	/// </summary>
	public readonly bool Equals(ScreenMode other)
	{
		if (Width == other.Width && Height == other.Height)
		{
			return RefreshRate == other.RefreshRate;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this ScreenMode is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is ScreenMode sm)
		{
			return Equals(sm);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this ScreenMode.
	/// </summary>
	public override readonly int GetHashCode()
	{
		int hashCode = Width;
		hashCode = (hashCode * 397) ^ Height;
		return (hashCode * 397) ^ RefreshRate;
	}

	/// <summary>
	/// Compares this ScreenMode to the specified ScreenMode.
	/// </summary>
	public readonly int CompareTo(ScreenMode other)
	{
		int ret = Width.CompareTo(other.Width);
		if (ret != 0)
		{
			return ret;
		}
		ret = Height.CompareTo(other.Height);
		if (ret != 0)
		{
			return ret;
		}
		return RefreshRate.CompareTo(other.RefreshRate);
	}

	/// <summary>
	/// Returns the string representation of this ScreenMode.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{Width} x {Height} @ {RefreshRate}hz";
	}

	/// <summary>
	/// Returns whether the specified ScreenMode objects are equal.
	/// </summary>
	public static bool operator ==(ScreenMode left, ScreenMode right)
	{
		return left.Equals(right);
	}

	/// <summary>
	/// Returns whether the specified ScreenMode objects are not equal.
	/// </summary>
	public static bool operator !=(ScreenMode left, ScreenMode right)
	{
		return !left.Equals(right);
	}
}
