using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Generators.Ships.Stages;

/// <summary>
/// Fills deposits of parts within an asteroid.
/// </summary>
internal class AsteroidDepositsStage : GeneratorStage
{
	/// <summary>
	/// The type of parts to place.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public ID<PartRules>[] Parts;

	/// <summary>
	/// The list of part types that may be replaced by this stage.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public ID<PartRules>[] ReplaceableParts;

	/// <summary>
	/// The minimum number of parts to add.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public float MinPartsFraction = 0.5f;

	/// <summary>
	/// The maximum number of parts to add.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public float MaxPartsFraction = 0.5f;

	/// <summary>
	/// The minimum number of parts to add per deposit area.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public int MinPartsPerDeposit = 10;

	/// <summary>
	/// The maximum number of parts to add per deposit area.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public int MaxPartsPerDeposit = 10;

	/// <summary>
	/// Creates a new AsteroidDepositsStage.
	/// </summary>
	public AsteroidDepositsStage()
	{
		Parts = new ID<PartRules>[1] { Generator.ShipRules.Parts[0].ID };
		ReplaceableParts = new ID<PartRules>[1] { Generator.ShipRules.Parts[0].ID };
	}

	/// <summary>
	/// Reads a new AsteroidDepositsStage from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected AsteroidDepositsStage(GenericSerialReader reader)
		: base(reader)
	{
		if (Parts == null)
		{
			Parts = new ID<PartRules>[1] { Generator.ShipRules.Parts[0].ID };
		}
		if (ReplaceableParts == null)
		{
			ReplaceableParts = new ID<PartRules>[1] { Generator.ShipRules.Parts[0].ID };
		}
	}

	/// <summary>
	/// Given the specified current ship, returns a list of commands to execute on the ship.
	/// </summary>
	public override IEnumerable<GeneratorCommand> Generate(Ship currentShip, Rand rand)
	{
		foreach (PartRules partRules in Parts.Select((ID<PartRules> id) => currentShip.Rules.PartsByID[id]))
		{
			if (partRules.Size != IntVector2.One)
			{
				throw new InvalidOperationException($"Asteroid part type '{partRules.ID}' must be size 1x1.");
			}
		}
		foreach (PartRules partRules2 in ReplaceableParts.Select((ID<PartRules> id) => currentShip.Rules.PartsByID[id]))
		{
			if (partRules2.Size != IntVector2.One)
			{
				throw new InvalidOperationException($"Asteroid replaceable part type '{partRules2.ID}' must be size 1x1.");
			}
		}
		float fraction = rand.Single(MinPartsFraction, MaxPartsFraction);
		int numParts = (int)Mathx.Ceiling((float)currentShip.BlueprintParts.Count * fraction);
		while (numParts > 0)
		{
			List<GeneratorCommand> commands = new List<GeneratorCommand>();
			int added = GenerateDeposit(currentShip, rand, numParts, commands);
			if (added == 0)
			{
				break;
			}
			numParts -= added;
			foreach (GeneratorCommand item in commands)
			{
				yield return item;
			}
		}
	}

	/// <summary>
	/// Generates a single deposit of parts.
	/// </summary>
	/// <returns>The number of parts in the generated deposit.</returns>
	private int GenerateDeposit(Ship currentShip, Rand rand, int max, List<GeneratorCommand> commands)
	{
		BlueprintPart firstToReplace;
		do
		{
			firstToReplace = currentShip.BlueprintParts[rand.Int32(0, currentShip.BlueprintParts.Count - 1)];
		}
		while (!ReplaceableParts.Contains(firstToReplace.Rules.ID));
		int numParts = rand.Int32(Mathx.Min(MinPartsPerDeposit, max), Mathx.Min(MaxPartsPerDeposit, max));
		List<IntVector2> availableCells = new List<IntVector2>();
		HashSet<IntVector2> addedCells = new HashSet<IntVector2>();
		availableCells.Add(firstToReplace.Location);
		while (addedCells.Count < numParts && availableCells.Count > 0)
		{
			int index = rand.Int32(0, availableCells.Count - 1);
			IntVector2 cell = availableCells[index];
			_RemoveCell(index);
			PartRules partRules = currentShip.Rules.PartsByID[rand.SelectElement(Parts)];
			int rot = (partRules.IsRotateable ? rand.Int32(0, 3) : 0);
			bool flipX = partRules.IsFlippable && rand.Boolean();
			commands.Add(AddPart(partRules, cell, rot, flipX, noError: false, replaceExisting: true, autoDoors: false));
			addedCells.Add(cell);
			_AddAdjacentCell(cell.X - 1, cell.Y);
			_AddAdjacentCell(cell.X + 1, cell.Y);
			_AddAdjacentCell(cell.X, cell.Y - 1);
			_AddAdjacentCell(cell.X, cell.Y + 1);
		}
		return addedCells.Count;
		void _AddAdjacentCell(int x, int y)
		{
			IntVector2 adjCell = new IntVector2(x, y);
			if (!addedCells.Contains(adjCell))
			{
				BlueprintPart existing = currentShip.BlueprintParts[x, y];
				if (existing != null && ReplaceableParts.Contains(existing.Rules.ID))
				{
					int insertIndex = availableCells.BinarySearch(adjCell);
					if (insertIndex < 0)
					{
						insertIndex = ~insertIndex;
					}
					availableCells.Insert(insertIndex, adjCell);
				}
			}
		}
		void _RemoveCell(int num)
		{
			IntVector2 cell2 = availableCells[num];
			int low = num;
			while (low > 0 && availableCells[low - 1] == cell2)
			{
				low--;
			}
			int high;
			for (high = num; high < availableCells.Count - 1 && availableCells[high + 1] == cell2; high++)
			{
			}
			availableCells.RemoveRange(low, high - low + 1);
		}
	}
}
