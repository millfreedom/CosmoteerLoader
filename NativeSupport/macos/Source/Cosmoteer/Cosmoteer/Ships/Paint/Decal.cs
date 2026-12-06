using System;
using System.IO;
using Cosmoteer.Data;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Serialization;
using Halfling.Serialization.Binary;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Paint;

/// <summary>
/// Stores information about a single decal on a ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal record struct Decal
{
	[Serialize]
	public ID<Decal> ID;

	[Serialize(Optional = true)]
	public IntVector2 Location;

	[Serialize(Optional = true)]
	public IntVector2 Rot0Size;

	[Serialize(Optional = true)]
	public int Rotation;

	[Serialize(Optional = true)]
	public bool FlipX;

	[Serialize(Optional = true)]
	public bool Invert;

	/// <summary>
	/// Initializes a new Decal.
	/// </summary>
	public Decal(ID<Decal> id, IntVector2 loc, IntVector2 rot0Size, int rot, bool flipX, bool invert)
	{
		ID = id;
		Location = loc;
		Rot0Size = rot0Size;
		Rotation = rot;
		FlipX = flipX;
		Invert = invert;
	}

	/// <summary>
	/// Reads a Decal from the specified reader.
	/// </summary>
	[GenericConstructor]
	private Decal(GenericSerialReader reader)
	{
		ID = reader.ReadFromPath<ID<Decal>>("ID");
		Location = reader.ReadOptionalFromPath("Location", IntVector2.Zero);
		Rot0Size = reader.ReadOptionalFromPath("Rot0Size", IntVector2.Zero);
		Rotation = reader.ReadOptionalFromPath("Rotation", 0);
		FlipX = reader.ReadOptionalFromPath("FlipX", defaultValue: false);
		Invert = reader.ReadOptionalFromPath("Invert", defaultValue: false);
		if (reader.ReadOptionalFromPath("FlipY", defaultValue: false))
		{
			FlipX = !FlipX;
			Rotation = (Rotation + 2) % 4;
		}
	}

	/// <summary>
	/// Reads a Decal from the specified reader.
	/// </summary>
	[BinaryConstructor]
	private Decal(BinarySerializer s, BinaryReader reader)
	{
		ID = s.Read<ID<Decal>>(reader);
		Location = s.Read<IntVector2>(reader);
		Rot0Size = s.Read<IntVector2>(reader);
		Rotation = s.Read<int>(reader);
		FlipX = s.Read<bool>(reader);
		Invert = s.Read<bool>(reader);
	}

	/// <summary>
	/// Returns this decal's rect.
	/// </summary>
	public readonly IntRect GetRect(ShipRules shipRules)
	{
		if (shipRules == null)
		{
			throw new ArgumentNullException("shipRules");
		}
		return new IntRect(in Location, GetSize(shipRules));
	}

	/// <summary>
	/// Returns this decal's size.
	/// </summary>
	/// <param name="shipRules"></param>
	/// <returns></returns>
	/// <exception cref="T:System.ArgumentNullException"></exception>
	public readonly IntVector2 GetSize(ShipRules shipRules)
	{
		if (shipRules == null)
		{
			throw new ArgumentNullException("shipRules");
		}
		return shipRules.Roofs.RoofDecals[ID].GetSize(Rot0Size, Rotation);
	}

	/// <summary>
	/// Returns the result of mirroring this decal across the vertical centerline of the ship.
	/// </summary>
	/// <param name="shipBounds">The boundaries of the ship which will determine the vertical centerline.</param>
	public readonly Decal MirrorX(ShipRules shipRules, Range<int> shipBounds)
	{
		if (shipRules == null)
		{
			throw new ArgumentNullException("shipRules");
		}
		Decal ret = this;
		ret.Location.X = shipBounds.Min + (shipBounds.Max - Location.X) - GetSize(shipRules).X;
		ret.FlipX = !FlipX;
		switch (Rotation)
		{
		case 1:
			ret.Rotation = 3;
			break;
		case 3:
			ret.Rotation = 1;
			break;
		}
		return ret;
	}

	/// <summary>
	/// Returns the result of mirroring this decal across the horizontal centerline of the ship.
	/// </summary>
	/// <param name="shipBounds">The boundaries of the ship which will determine the horizontal centerline.</param>
	public readonly Decal MirrorY(ShipRules shipRules, Range<int> shipBounds)
	{
		if (shipRules == null)
		{
			throw new ArgumentNullException("shipRules");
		}
		Decal ret = this;
		ret.Location.Y = shipBounds.Min + (shipBounds.Max - Location.Y) - GetSize(shipRules).Y;
		ret.FlipX = !FlipX;
		switch (Rotation)
		{
		case 0:
			ret.Rotation = 2;
			break;
		case 2:
			ret.Rotation = 0;
			break;
		}
		return ret;
	}

	/// <summary>
	/// Returns the result of mirroring this decal across the diagonal NE/SW centerline of the ship.
	/// </summary>
	/// <param name="shipBounds">The boundaries of the ship which will determine the diagonal NE/SW centerline.</param>
	public readonly Decal MirrorNESW(ShipRules shipRules, Range<int> shipBounds)
	{
		if (shipRules == null)
		{
			throw new ArgumentNullException("shipRules");
		}
		Decal ret = default;
		ret.ID = ID;
		ret.Invert = Invert;
		IntVector2 size = GetSize(shipRules);
		ret.Location.X = shipBounds.Min + (shipBounds.Max - Location.Y) - size.Y;
		ret.Location.Y = shipBounds.Min + (shipBounds.Max - Location.X) - size.X;
		IntVector2 rot0Size;
		switch (Rotation)
		{
		case 0:
		case 2:
			rot0Size = size;
			break;
		case 1:
		case 3:
			rot0Size = size.YX;
			break;
		default:
			throw new InvalidOperationException("Rotation must be in the range [0, 3].");
		}
		ret.Rot0Size = rot0Size;
		ret.FlipX = !FlipX;
		ret.Rotation = Rotation switch
		{
			0 => 1, 
			1 => 0, 
			2 => 3, 
			3 => 2, 
			_ => throw new InvalidOperationException("Rotation must be in the range [0, 3]."), 
		};
		return ret;
	}

	/// <summary>
	/// Returns the result of mirroring this decal across the diagonal NW/SE centerline of the ship.
	/// </summary>
	/// <param name="shipBounds">The boundaries of the ship which will determine the diagonal NW/SE centerline.</param>
	public readonly Decal MirrorNWSE(ShipRules shipRules, Range<int> shipBounds)
	{
		if (shipRules == null)
		{
			throw new ArgumentNullException("shipRules");
		}
		Decal ret = default;
		ret.ID = ID;
		ret.Invert = Invert;
		ret.Location.X = Location.Y - shipBounds.Min - shipBounds.Max;
		ret.Location.Y = shipBounds.Max + Location.X + shipBounds.Min;
		ret.Rot0Size = Rot0Size;
		ret.FlipX = !FlipX;
		ret.Rotation = Rotation switch
		{
			0 => 3, 
			1 => 2, 
			2 => 1, 
			3 => 0, 
			_ => throw new InvalidOperationException("Rotation must be in the range [0, 3]."), 
		};
		return ret;
	}

	/// <summary>
	/// Modifies the specified quad according to this decal's rotation, flip, and invert.
	/// </summary>
	public readonly void ModifyQuad(ref Quad quad)
	{
		ModifyQuad(ref quad, Rotation, FlipX, Invert);
	}

	/// <summary>
	/// Uses the information stored in this Decal to "upgrade" an old obsolete decal to this one.
	/// </summary>
	public readonly void UpgradeObsoleteDecal(ref Decal oldDecal)
	{
		oldDecal.ID = ID;
		oldDecal.Location += Location;
		oldDecal.Rot0Size = IntVector2.Max(in oldDecal.Rot0Size, in IntVector2.One) * Rot0Size;
		oldDecal.Rotation = Mathx.Wrap(oldDecal.Rotation + (oldDecal.FlipX ? (-Rotation) : Rotation), 0, 3);
		oldDecal.FlipX ^= FlipX;
		oldDecal.Invert ^= Invert;
	}

	/// <summary>
	/// Modifies the specified quad according to the specified rotation, flip, and invert.
	/// </summary>
	public static void ModifyQuad(ref Quad quad, int rot, bool flipX, bool invert)
	{
		if (flipX)
		{
			Util.Swap(ref quad.V1.TextureUV, ref quad.V2.TextureUV);
			Util.Swap(ref quad.V3.TextureUV, ref quad.V4.TextureUV);
		}
		switch (rot)
		{
		case 1:
		{
			Vector2 temp = quad.V3.TextureUV;
			quad.V3.TextureUV = quad.V4.TextureUV;
			quad.V4.TextureUV = quad.V2.TextureUV;
			quad.V2.TextureUV = quad.V1.TextureUV;
			quad.V1.TextureUV = temp;
			break;
		}
		case 2:
			Util.Swap(ref quad.V1.TextureUV, ref quad.V4.TextureUV);
			Util.Swap(ref quad.V2.TextureUV, ref quad.V3.TextureUV);
			break;
		case 3:
		{
			Vector2 temp = quad.V1.TextureUV;
			quad.V1.TextureUV = quad.V2.TextureUV;
			quad.V2.TextureUV = quad.V4.TextureUV;
			quad.V4.TextureUV = quad.V3.TextureUV;
			quad.V3.TextureUV = temp;
			break;
		}
		default:
			throw new InvalidOperationException("Invalid decal rotation.");
		case 0:
			break;
		}
		if (invert)
		{
			quad.V1.Color.A = 1f - quad.V1.Color.A;
			quad.V2.Color.A = 1f - quad.V2.Color.A;
			quad.V3.Color.A = 1f - quad.V3.Color.A;
			quad.V4.Color.A = 1f - quad.V4.Color.A;
		}
	}
}
