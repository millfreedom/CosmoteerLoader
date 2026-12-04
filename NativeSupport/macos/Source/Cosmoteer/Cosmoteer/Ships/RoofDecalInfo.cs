using System;
using Halfling;
using Halfling.Geometry;
using Halfling.PortableHashing;

namespace Cosmoteer.Ships;

/// <summary>
/// Stores information needed to render a roof decal.
/// </summary>
[ReflectivePortableHashing(Explicit = true)]
internal struct RoofDecalInfo
{
	public Rect UVRect;

	[PortableHash]
	public IntVector2 DefaultSize;

	[PortableHash]
	public IntVector2 Rot0MaxSize;

	public readonly int SubLayerIndex;

	/// <summary>
	/// Gets the default brush size for this decal.
	/// </summary>
	public readonly IntVector2 DefaultBrushSize
	{
		get
		{
			IntVector2 defaultSize = Rot0MaxSize;
			if (defaultSize.X % defaultSize.Y == 0)
			{
				defaultSize.X /= defaultSize.Y;
				defaultSize.Y = 1;
			}
			else if (defaultSize.Y % defaultSize.X == 0)
			{
				defaultSize.Y /= defaultSize.X;
				defaultSize.X = 1;
			}
			return defaultSize;
		}
	}

	/// <summary>
	/// Initializes a new RoofDecalInfo.
	/// </summary>
	public RoofDecalInfo(Rect uvRect, IntVector2 defaultSize, IntVector2 rot0MaxSize, int subLayerIndex)
	{
		UVRect = uvRect;
		DefaultSize = defaultSize;
		Rot0MaxSize = rot0MaxSize;
		SubLayerIndex = subLayerIndex;
	}

	/// <summary>
	/// Returns the size of the decal given the specified rotation.
	/// </summary>
	public readonly IntVector2 GetSize(IntVector2 rot0Size, int rot)
	{
		if (rot < 0 || rot >= 4)
		{
			throw new ArgumentOutOfRangeException("rot");
		}
		rot0Size.X = ((rot0Size.X > 0) ? Mathx.Min(rot0Size.X, Rot0MaxSize.X) : DefaultSize.X);
		rot0Size.Y = ((rot0Size.Y > 0) ? Mathx.Min(rot0Size.Y, Rot0MaxSize.Y) : DefaultSize.Y);
		return Mathx.Abs(rot % 2) switch
		{
			0 => rot0Size, 
			1 => new IntVector2(rot0Size.Y, rot0Size.X), 
			_ => throw new Exception("Internal error."), 
		};
	}

	/// <summary>
	/// Returns the maximum size of the decal given the specified rotation.
	/// </summary>
	public readonly IntVector2 GetMaxSize(int rot)
	{
		if (rot < 0 || rot >= 4)
		{
			throw new ArgumentOutOfRangeException("rot");
		}
		return Mathx.Abs(rot % 2) switch
		{
			0 => Rot0MaxSize, 
			1 => new IntVector2(Rot0MaxSize.Y, Rot0MaxSize.X), 
			_ => throw new Exception("Internal error."), 
		};
	}
}
