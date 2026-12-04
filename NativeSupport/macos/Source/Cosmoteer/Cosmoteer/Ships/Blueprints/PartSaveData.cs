using System;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;
using Halfling.Geometry;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Blueprints;

/// <summary>
/// Stores the data necessary to save a single part in a ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal record struct PartSaveData
{
	[Serialize(AlternateAliases = new string[] { "RulesID", "IDString" })]
	public ID<PartRules> ID;

	[Serialize]
	public IntVector2 Location;

	[Serialize(Optional = true)]
	public int Rotation;

	[Serialize(Optional = true)]
	public bool FlipX;

	/// <summary>
	/// Creates a new PartSaveData.
	/// </summary>
	public PartSaveData(ID<PartRules> id, IntVector2 loc, int rot, bool flipX)
	{
		ID = id;
		Location = loc;
		Rotation = rot;
		FlipX = flipX;
	}

	/// <summary>
	/// Creates a new PartSaveData for the specified part.
	/// </summary>
	public PartSaveData(CommonBasePart part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		ID = part.Rules.ID;
		Location = part.Location + part.Rules.GetSaveLocationOffset(part.Rotation, part.FlipX);
		Rotation = part.Rotation;
		FlipX = part.FlipX;
	}

	/// <summary>
	/// Creates a new PartSaveData from the specified PartInfo.
	/// </summary>
	public PartSaveData(PartInfo pi)
	{
		ID = pi.Rules.ID;
		Location = pi.Location + pi.Rules.GetSaveLocationOffset(pi.Rotation, pi.FlipX);
		Rotation = pi.Rotation;
		FlipX = pi.FlipX;
	}

	/// <summary>
	/// Returns the center of the specified parts.
	/// </summary>
	public static IntVector2 GetCenter(ShipRules shipRules, PartSaveData[] parts)
	{
		return GetBounds(shipRules, parts).IntCenter;
	}

	/// <summary>
	/// Returns the bounding rect around the specified parts.
	/// </summary>
	public static IntRect GetBounds(ShipRules shipRules, PartSaveData[] parts)
	{
		if (parts == null)
		{
			throw new ArgumentNullException("parts");
		}
		IntRect? bounds = null;
		foreach (PartSaveData psd in parts)
		{
			IntRect partRect = GetPartRect(shipRules, psd);
			bounds = (bounds.HasValue ? new IntRect?(IntRect.BoundRects(bounds.Value, in partRect)) : new IntRect?(partRect));
		}
		return bounds ?? IntRect.Zero;
	}

	/// <summary>
	/// Returns the real location of the specified part.
	/// </summary>
	public static IntVector2 GetPartLocation(ShipRules shipRules, PartSaveData psd)
	{
		PartRules rules = shipRules.PartsByID[psd.ID];
		return psd.Location - rules.GetSaveLocationOffset(psd.Rotation, psd.FlipX);
	}

	/// <summary>
	/// Returns the rect for the specified part.
	/// </summary>
	public static IntRect GetPartRect(ShipRules shipRules, PartSaveData psd)
	{
		PartRules rules = shipRules.PartsByID[psd.ID];
		return new IntRect(psd.Location - rules.GetSaveLocationOffset(psd.Rotation, psd.FlipX), rules.GetSize(psd.Rotation));
	}
}
