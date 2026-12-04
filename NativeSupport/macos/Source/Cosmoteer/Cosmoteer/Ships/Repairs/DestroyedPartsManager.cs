using System;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Parts;
using Halfling.Geometry;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Repairs;

/// <summary>
/// Tracks all of the destroyed parts for a single ship.
/// </summary>
internal class DestroyedPartsManager : CommonBasePartsManager<DestroyedPart>
{
	/// <summary>
	/// Creates the DestroyedPartsManager for the specified ship.
	/// </summary>
	public DestroyedPartsManager(Ship ship)
		: base(ship)
	{
	}

	/// <summary>
	/// Loads the specified PartSaveData array as new destroyed parts.
	/// </summary>
	public void LoadSaveData(PartSaveData[] saveData, IntVector2 offset = default(IntVector2))
	{
		if (saveData == null)
		{
			throw new ArgumentNullException("saveData");
		}
		for (int i = 0; i < saveData.Length; i++)
		{
			PartSaveData psd = saveData[i];
			if (Ship.Rules.PartsByID.TryGetValue(psd.ID, out PartRules rules))
			{
				int rot = (rules.IsRotateable ? psd.Rotation : 0);
				bool flipX = rules.IsFlippable && (psd.FlipX || (rules.FlipWhenLoadingIDs?.Contains(psd.ID) ?? false));
				IntVector2 loc = psd.Location + offset - rules.GetSaveLocationOffset(rot, flipX);
				IntRect rect = rules.GetRect(loc, rot);
				if (!HasPartAt(rect))
				{
					CreateDestroyedPart(rules, loc, rot, flipX);
				}
			}
		}
	}

	/// <summary>
	/// Writes the current state of the ship's destroyed parts to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.WriteToPath("DestroyedParts", GetSaveData());
	}

	/// <summary>
	/// Reads the current state of the ship's destroyed parts from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		PartSaveData[] parts = reader.ReadFromPath<PartSaveData[]>("DestroyedParts");
		LoadSaveData(parts);
	}

	/// <summary>
	/// Creates and adds a new blueprint part at the specified location and rotation.
	/// </summary>
	public DestroyedPart CreateDestroyedPart(PartRules rules, IntVector2 loc, int rot, bool flipX)
	{
		DestroyedPart part = new DestroyedPart(rules, loc, rot, flipX);
		AddDestroyedPart(part);
		return part;
	}

	/// <summary>
	/// Adds the specified destroyed part to the ship at the specified location and rotation.
	/// </summary>
	public void AddDestroyedPart(DestroyedPart part)
	{
		AddPart(part);
	}

	/// <summary>
	/// Removes the specified destroyed part from the ship.
	/// </summary>
	public void RemoveDestroyedPart(DestroyedPart part)
	{
		RemovePart(part, (PartReplacementInfo?)null);
		foreach (IntVector2 cell in part.PhysicalRect)
		{
			Part underlying = Ship.Parts[cell, PartRectType.Physical];
			if (underlying != null && underlying.IsUnderlyingOf(part))
			{
				Ship.Parts.ClearSpawnedFromDestroyed(underlying);
			}
		}
	}

	/// <summary>
	/// Removes all destroyed parts from the ship.
	/// </summary>
	public void Clear()
	{
		while (Count > 0)
		{
			RemoveDestroyedPart(base[0]);
		}
	}
}
