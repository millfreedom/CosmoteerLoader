using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Generators.Ships.Stages;

/// <summary>
/// Places wedge parts on the exterior of an asteroid to make it look more natural.
/// </summary>
internal class AsteroidWedgesStage : GeneratorStage
{
	/// <summary>
	/// The type of parts to place.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public ID<PartRules>[] WedgeParts;

	/// <summary>
	/// The list of part types that may be replaced by this stage.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public ID<PartRules>[] ReplaceableParts;

	/// <summary>
	/// Creates a new AsteroidWedgesStage.
	/// </summary>
	public AsteroidWedgesStage()
	{
		WedgeParts = new ID<PartRules>[1] { Generator.ShipRules.Parts[0].ID };
		ReplaceableParts = new ID<PartRules>[1] { Generator.ShipRules.Parts[0].ID };
	}

	/// <summary>
	/// Reads a new AsteroidWedgesStage from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected AsteroidWedgesStage(GenericSerialReader reader)
		: base(reader)
	{
		if (WedgeParts == null)
		{
			WedgeParts = new ID<PartRules>[1] { Generator.ShipRules.Parts[0].ID };
		}
		ReplaceableParts = new ID<PartRules>[1] { Generator.ShipRules.Parts[0].ID };
	}

	/// <summary>
	/// Given the specified current ship, returns a list of commands to execute on the ship.
	/// </summary>
	public override IEnumerable<GeneratorCommand> Generate(Ship currentShip, Rand rand)
	{
		using TempList<IntVector2> perimeterCells = TempList<IntVector2>.Alloc();
		GetPerimeterCells(currentShip, perimeterCells);
		rand.RandomizeOrder(perimeterCells);
		foreach (IntVector2 cell in perimeterCells)
		{
			if (TryAddWedge(currentShip, cell, out GeneratorCommand cmd))
			{
				yield return cmd;
			}
		}
	}

	/// <summary>
	/// Fills the specified list with all of the open cells along the perimeter of the ship.
	/// </summary>
	private static void GetPerimeterCells(Ship ship, List<IntVector2> cells)
	{
		foreach (IntVector2 cell in ship.BlueprintParts.BoundingRect.Value)
		{
			if (ship.BlueprintParts.HasPartAt(cell) && ship.BlueprintParts.CountPartsAdjacentTo(cell) < 4)
			{
				cells.Add(cell);
			}
		}
	}

	/// <summary>
	/// Attempts to add a wedge to the specified cell.
	/// </summary>
	private bool TryAddWedge(Ship ship, IntVector2 cell, [MaybeNullWhen(false)] out GeneratorCommand cmd)
	{
		foreach (PartRules part in WedgeParts.Select((ID<PartRules> id) => ship.Rules.PartsByID[id]))
		{
			if (part.IsRotateable)
			{
				for (int rot = 0; rot < 4; rot++)
				{
					if (TryAddWedge(ship, part, cell, rot, flipX: false, out cmd))
					{
						return true;
					}
					if (part.IsFlippable && TryAddWedge(ship, part, cell, rot, flipX: true, out cmd))
					{
						return true;
					}
				}
			}
			else
			{
				if (TryAddWedge(ship, part, cell, 0, flipX: false, out cmd))
				{
					return true;
				}
				if (part.IsFlippable && TryAddWedge(ship, part, cell, 0, flipX: true, out cmd))
				{
					return true;
				}
			}
		}
		cmd = null;
		return false;
	}

	/// <summary>
	/// Attempts to add the specified wedge part at the specified location and rotation.
	/// </summary>
	private bool TryAddWedge(Ship ship, PartRules part, IntVector2 loc, int rot, bool flipX, [MaybeNullWhen(false)] out GeneratorCommand cmd)
	{
		cmd = null;
		IntRect rect = part.GetRect(loc, rot);
		foreach (IntVector2 cell in rect)
		{
			BlueprintPart p = ship.BlueprintParts[cell];
			if (p == null || !GeneratorStage.MatchesAnyID(p, ReplaceableParts))
			{
				return false;
			}
		}
		AdjacencyFlags contiguity = part.GetAllowedContiguity(rot, flipX);
		foreach (var (adjCell, adjacency) in rect.GetAdjacentCellsWithAdjacency(contiguity))
		{
			if (!_HasContiguousPart(adjCell, adjacency))
			{
				return false;
			}
		}
		AdjacencyFlags invContiguity = (AdjacencyFlags)((byte)(~(int)contiguity) & 0xAA);
		foreach (var (adjCell2, adjacency2) in rect.GetAdjacentCellsWithAdjacency(invContiguity))
		{
			if (_HasContiguousPart(adjCell2, adjacency2))
			{
				return false;
			}
		}
		cmd = AddPart(part, loc, rot, flipX, noError: false, replaceExisting: true);
		return true;
		bool _HasContiguousPart(IntVector2 cell2, AdjacencyFlags contiguousWith)
		{
			BlueprintPart p2 = ship.BlueprintParts[cell2];
			if (p2 != null)
			{
				return (p2.Rules.GetAllowedContiguity(Mathx.Wrap(p2.Rotation + 2, 4), p2.FlipX) & contiguousWith) != 0;
			}
			return false;
		}
	}
}
