using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Parts;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Generators.Ships.Stages;

/// <summary>
/// Enlarges existing ship parts into larger parts.
/// </summary>
internal class EnlargeTilesStage : GeneratorStage
{
	/// <summary>
	/// The list of part types that may be replaced by this stage.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public ID<PartRules>[] ReplaceableParts;

	/// <summary>
	/// The type of parts to place.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public ID<PartRules>[] LargerParts;

	/// <summary>
	/// Whether the parts should be replaced in random order.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public bool RandomizeReplaceOrder;

	/// <summary>
	/// Creates a new EnlargeTilesStage.
	/// </summary>
	public EnlargeTilesStage()
	{
		ReplaceableParts = new ID<PartRules>[1] { Generator.ShipRules.Parts[0].ID };
		LargerParts = Array.Empty<ID<PartRules>>();
	}

	/// <summary>
	/// Reads a new EnlargeTilesStage from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected EnlargeTilesStage(GenericSerialReader reader)
		: base(reader)
	{
		if (ReplaceableParts == null)
		{
			ReplaceableParts = new ID<PartRules>[1] { Generator.ShipRules.Parts[0].ID };
		}
		if (LargerParts == null)
		{
			LargerParts = Array.Empty<ID<PartRules>>();
		}
	}

	/// <summary>
	/// Given the specified current ship, returns a list of commands to execute on the ship.
	/// </summary>
	public override IEnumerable<GeneratorCommand> Generate(Ship currentShip, Rand rand)
	{
		List<BlueprintPart> existingParts = new List<BlueprintPart>(currentShip.BlueprintParts.Where((BlueprintPart p) => GeneratorStage.MatchesAnyID(p, ReplaceableParts)));
		if (RandomizeReplaceOrder)
		{
			rand.RandomizeOrder(existingParts);
		}
		for (int i = 0; i < existingParts.Count; i++)
		{
			BlueprintPart part = existingParts[i];
			if (part.Ship != currentShip)
			{
				continue;
			}
			foreach (PartRules largerRules in LargerParts.Select((ID<PartRules> id) => currentShip.Rules.PartsByID[id]))
			{
				int rot = (largerRules.IsRotateable ? rand.Int32(0, 3) : 0);
				bool flipX = largerRules.IsFlippable && rand.Boolean();
				if (_CanReplace(new IntRect(part.Location, largerRules.GetSize(rot))))
				{
					yield return AddPart(largerRules, part.Location, rot, flipX, noError: false, replaceExisting: true);
				}
			}
		}
		bool _CanReplace(IntRect r)
		{
			for (int y = r.Top; y < r.Bottom; y++)
			{
				for (int x = r.Left; x < r.Right; x++)
				{
					BlueprintPart existing = currentShip.BlueprintParts[x, y];
					if (existing == null || !GeneratorStage.MatchesAnyID(existing, ReplaceableParts))
					{
						return false;
					}
				}
			}
			return true;
		}
	}
}
